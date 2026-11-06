#region Purpose
// Nested fluent builder for one State: `.State(id).Entry(..).Exit(..).On<T>().GoTo(..).Done().Done()`,
// or `.State(id, s => s.Initial(..).State(..).History(..))` for a composite state (060-006), and
// (060-007) `.Defer<T>()`, `.Invariant(ctx => .., name)`, `.OnViolation()` and `.OnCompletion()`,
// and (060-008) `.Do(...)` and `.OnFault<TException>()`, and (060-009) `.Submachine<T>(id, s => ...)`,
// `.ViaEntry(...)` and `.ViaExit(...)` for submachine states.
#endregion
#region Design
// Implements TimeWarp.Builder INestedBuilder<StateMachineBuilder<TState, TContext>>. Done() builds a
// StateDeclaration, adds it to the parent (which rejects a duplicate id) and returns the parent.
// Entry and exit are each 0..1 on a State (Figure 14.1); a second call throws instead of silently
// replacing the first. Behaviors are Action<TContext>: synchronous and void. Only `.Do(...)` is
// async (060-008, below).
//
// Composite states (060-006). A State owns one implicit Region here; 060-010 adds named regions with
// `.Region(name, r => ...)` (RegionBuilder Design), so a state with two or more is orthogonal.
// The region is declared on the state's own builder, with the same verbs the machine builder uses
// for the top region: Initial, State, Final, and History for the region's history pseudostate.
// A state with at least one substate is composite (14.2.3.4.1); Initial, History and substates on a
// state with none are ill formed and Build throws.
//
// Nesting form (decision, the task's requirement and the parent draft's metamodel table):
// `.State(S.X, s => ...)` takes a configure lambda, on the machine builder and on a state builder.
// The lambda's builder is completed when the lambda returns, so it needs no `.Done()`; calling Done
// inside it throws (it would add the state to the machine a second time, at the wrong level). A
// transition started in the lambda must still end with `.Done()`, because its builder holds the
// target and guard until then; a lambda that returns with one unfinished throws instead of silently
// dropping it. Rejected: nested `.State(id)...Done()` builders inside a state builder. Done would
// have to return the parent state builder, so StateBuilder would need its parent as a type
// parameter, and every TransitionBuilder too; the lambda keeps one StateBuilder type at every depth.
// The phase-1 form `.State(id)...Done()` stays on the machine builder, unchanged.
//
// History (14.2.3.7, 14.5.7): `.History(HistoryKind.Shallow|Deep, @default: state)`. @default is the
// target of the history pseudostate's single outgoing transition (14.5.6.7 history_vertices), taken
// on the first history entry or when the remembered substate is a FinalState (14.2.3.4.5); it must be
// a state inside this composite. Without @default those cases fall back to default entry, which is
// legal UML, so the generator only warns (SM008). History on a state with no substates is SM007
// (14.2.3.7: "can only be defined for composite States"). Ramani allows one history pseudostate per
// region, of either kind. UML allows a deep and a shallow one in the same region (14.5.8.6
// deep_history_vertex, shallow_history_vertex); rejected because `.GoToHistory(state)` would then
// need a kind argument and the machine two slots per composite, for a combination no example uses.
//
// Phase 4 (060-007): deferral, state invariants and completion transitions. Each decision names its
// UML 2.5.1 sub-clause and the rejected options; the task's Results repeat them.
//
// Deferral, `.Defer<TSignal>()` (14.2.3.4.4 "Deferred Events", 14.5.9 deferrableTrigger,
// 14.2.3.9.1). A state lists signal types it keeps instead of discarding. A signal of a listed type,
// or of a compatible subtype (14.2.3.9.2), is deferred when it enables no transition.
// - Which transitions override a deferral. The spec keeps a deferred event out of dispatch "as long
//   as that State remains active", with one override: a transition on that trigger "whose source is
//   the deferring State". Ramani applies the firing priorities of 14.2.3.9.4 to make that precise:
//   dispatch walks the active states innermost first, and at each state an enabled transition fires
//   before that state's deferral is consulted. So the deferring state's own transition overrides the
//   deferral (the spec's override option), a transition of a substate overrides a composite's
//   deferral (higher priority), and a container's transition never fires while an inner state defers
//   the signal. Rejected: "an enabled transition anywhere wins" (lets a container's transition take a
//   signal its substate holds, against the "not dispatched" wording) and "any active deferral wins"
//   (blocks the override option and higher-priority substates).
// - SM014 matches the override rule: a state that defers a type and also has an unguarded transition
//   (or an Else) on it, or on a supertype of it, never defers it; the deferral is dead. With only
//   guarded transitions the deferral is the fallback when every guard is false, which is legal.
// - Release. After every step that changes the active configuration, every deferred signal goes
//   back to the front of the event pool, in its original order (the pool is a deque), and is
//   dispatched again before any queued signal. One that is still deferred returns to the deferred
//   queue without a new step report. Re-dispatching all of them, instead of releasing only types no
//   active state defers, keeps fresh and held signals consistent: a held signal is never overtaken
//   by a newer one of the same type that a new substate takes.
// - Bound: MachineLimits.DeferredQueueCapacity; see machine-limits.cs.
// - Persistence: the deferred queue is part of the execution state, like history, so a restored
//   machine keeps every request it accepted. It travels beside the configuration (MachineStep and
//   MachineSnapshot Deferred), not inside MachineConfiguration, because it holds signal objects that
//   need the host's payload contract to store and rebuild; the journal adapter stores it in full.
//   The parent draft placed it inside MachineConfiguration; that record stays strings only.
//
// State invariants, `.Invariant(condition, name)` (14.2.3.4 "a situation ... during which some
// invariant condition holds", 14.5.9 stateInvariant). Several per state, checked in declaration
// order; UML has one Constraint per state, and Ramani's list is its conjunction with a name per part
// so a violation says which part failed. The condition is Func<TContext, bool>, pure (SM020, the
// SM013 rule). A three-valued fact is mapped by the condition: unknown returns false, so unknown
// never passes (example.md, ganda MergedOrAbandoned).
// - When checked (decision). (1) As a state is entered, before its entry behavior and before any
//   substate: the example's central requirement, because an entry behavior can be irreversible
//   (ReleaseClaim). The machine is not yet "in" the state, so the state's entry and exit behaviors
//   never run and the rest of the compound transition is not entered. (2) At the start of each step,
//   before the signal is dispatched, for every active state: facts a host reads can drift between
//   steps (a worktree removed under a parked state, ganda 423 and 441), and the next step must not
//   act on them. (3) At the end of each step for every active state, outermost first: the violation
//   found on entry is handled first, then the completion events the step queued (each followed by
//   this check), then the check once no completion is pending, so an entry that breaks a container's
//   invariant does not lose its own completion event (060-007 review M5). Rejected: only after entry
//   (too late, the claim is gone), only at step end (misses (1) and (2)).
// - Violation (decision): the machine raises the typed event InvariantViolated(state, invariant)
//   against the violated state, and `.OnViolation()` transitions handle it, guarded with When/Else
//   when the target depends on data (example B4). On entry only the state's own handlers apply;
//   while active, the state's handlers and then its containers' (14.2.3.9.4 priority). A handler
//   must leave the state (GoTo or GoToHistory). No handler enabled: MachineInvariantViolatedException,
//   typed, nothing rolled back. The step's violations are reported with the step (MachineStep
//   Violations) and journaled. Rejected: throw and roll back (claim release and branch delete
//   cannot be undone), report only (a violation would be silent; the example's report-only case, a
//   write after Collected, is an outside event the host raises as a signal), a free-standing
//   InvariantViolated signal sent through the pool (it would wait behind queued signals that then
//   run in a state whose invariant is false).
// - Worktree drift (decision, draft open point): the invariant owns it. A `worktree-on-disk`
//   invariant with a declared violation transition catches drift at the start of the next step,
//   before any behavior acts on the missing tree. An `Observed` reconcile signal remains the tool for
//   facts that change the state without breaking an invariant. Rejected: an `Observed` transition in
//   every state (the draft's `Any(...)`), which duplicates the invariant and is skipped by any step
//   that arrives before the host sends Observed.
//
// Completion transitions, `.OnCompletion()` (14.2.3.8.3, 14.2.3.6). A simple state with no
// doActivity completes on entry, after its entry behavior; a composite completes when its region
// enters a FinalState. Completion events are dispatched before any pending signal, released deferred
// signals included, and fire only completion transitions; with none enabled the event is discarded,
// never deferred. doActivity completion is 060-008. The parent draft's SM016 also flagged "a simple
// state with no Do"; the spec says such a state completes on entry, so SM016 flags only a composite
// whose region has no FinalState.
//
// Phase 4 (060-008): the doActivity and the event pump. Decisions with their sub-clauses; the task's
// Results repeat them.
//
// Which behaviors may be async (decision): only the doActivity. Entry, exit and effect behaviors,
// guards and invariants stay synchronous. 14.2.3.4.3 runs entry and exit to completion as part of
// the step, and 14.2.3.9.1 completes a step only when every behavior of its compound transition has
// completed; an awaited entry would hold the pump for as long as it awaits, so a stop or a liveness
// signal would wait behind it, which is the case the doActivity exists for ("executes concurrently
// with the State", 14.2.3.4.3). Long work belongs in `.Do`, which the pump never waits for. Rejected:
// Task-returning entry, exit and effect behaviors (each step would be awaited, Send would become
// async for every machine, and a slow entry would stall the pump), and a choice per behavior (two
// run-to-completion rules in one machine).
//
// `.Do(activity)` and `.Do<TResult>(activity, result)` (14.2.3.4.3, Figure 14.1 doActivity 0..1).
// - Start: after the entry behavior, in Enter_X, on the thread pool, with a CancellationToken from a
//   CancellationTokenSource linked to the machine's HostCancellation. Each start allocates a new
//   activation id. In a composite the activity starts before the substates are entered.
// - Abort: Exit_X cancels the token and clears the activation id before the exit behavior runs
//   (14.2.3.4.6 "aborted before the exit Behavior"); the pump does not wait for the activity to
//   unwind. Cancellation callbacks run off the pump (CancelAsync), so an abort that takes seconds
//   does not hold a step. An internal transition does not exit, so the activity keeps running; an
//   external self-transition exits and enters again, so it aborts and restarts with a new id.
// - Completion: the activity's end is posted to the pump (MachineMailbox), never handled on its own
//   thread. On the pump, an end whose activation id is not current is dropped and counted
//   (DroppedActivityEnds). Otherwise the result behavior applies the result to the context (it runs
//   on the pump, so the activity itself never writes the context), then the state's completion event
//   is generated (14.2.3.8.3): a simple state with a doActivity completes when the activity
//   completes, not on entry; a composite completes once its region is in a FinalState and its
//   activity has completed. Completion transitions keep their context-only guard: UML's completion
//   event carries no data, and the result is in the context before any guard reads it. Rejected:
//   completion guards that take the result (`(ctx, o) => o is Done` in example.md's sketch), which
//   would give completion transitions a typed trigger (SM015) and a second guard shape.
// - The activity receives the context so it can read its inputs; it must not write the context,
//   because it runs beside the pump. Its result reaches the context through the result behavior.
// - Restore: a restored state with a doActivity starts it again with a new activation id. The
//   activity is execution, not configuration; a restored state whose activity never runs would never
//   complete. No entry behavior runs (14.2.3.4.5).
//
// Fault policy, `.OnFault<TException>()` and `.OnFault()` (decision; UML 2.5.1 says nothing about a
// doActivity that raises, so the 060-007 violation policy decides it). A Do that throws posts
// DoActivityFaulted; the pump dispatches it against the owning state, then its containers
// (14.2.3.9.4 priority). Among one state's rows the most specific exception type that matches is
// tried first; a false guard falls through to the next less specific type, like `catch when`. With
// no row enabled the step throws the typed MachineDoActivityFaultedException and nothing rolls back;
// the pump stops and the host sees it on the machine's Completion task. `.Else()` is refused on a
// fault row (the fallback is a less specific type). Cancellation is not a fault: an
// OperationCanceledException thrown after the activation's own token was cancelled (by exit or by
// the host token) posts nothing, so a stop is never reported as a failure (example.md, the ganda
// wrapper bug). Rejected: fail the machine on any throw (no recovery path such as "max turns ->
// Failed"), swallow the exception (silent), and a completion with the exception as its result (a
// completion transition could fire on a failed activity).
//
// Phase 5 (060-009): submachine states with entry and exit points. Decisions with their sub-clauses;
// the task's Results repeat them.
//
// Instances (decision; parent Decision map "shared definition or class per use"). A submachine is its
// own generated class, one class per machine definition, and the containing machine holds one instance
// per submachine state, as a field created with the containing machine. 14.2.3.4.7 lets one
// StateMachine be the submachine of several submachine States, each an insertion of its own; separate
// instances keep their configurations apart, and the instance's state (configuration, history) is
// exactly what one submachine state holds. Rejected: inlining the submachine's states into the
// containing class per use (the macro expansion of 14.2.3.4.7 done by the generator): the two machines
// have different state enums, the containing class's State property could not name an inner state, and
// two uses would collide in the journal's state names. Rejected: one shared instance with per-use state
// tables: that is what separate instances of one class already are, written by hand.
//
// Context (decision). The submachine shares the containing machine's context object, so its context
// type is the same (Build throws, SM023 at compile time). UML has no separate context for a submachine:
// it runs within the same execution (14.2.3.1). Rejected: a projection `ctx => ctx.Child` (a second
// context whose lifetime and journaling are the host's to explain; example.md's two context types fold
// into one).
//
// Entry (14.2.3.4.7, 14.2.3.5, 14.2.3.7 entryPoint). `.ViaEntry(name)` and `.ViaEntry(name, when)` are
// the submachine state's entry ConnectionPointReferences. When the state is entered, the reference whose
// guard holds is taken (guards exclusive, fail fast, the 060-004 rule), else the unguarded one, else the
// submachine's default entry (its initial pseudostate). The submachine state's entry behavior runs first,
// then the entry point's transition into the submachine. UML puts the choice on the incoming transition,
// which targets one ConnectionPointReference; Ramani's guards are equivalent to a choice pseudostate in
// front of the references, evaluated after the incoming effect (example.md: the entry is chosen by the
// journal state, not by the sender). Rejected: `.GoTo(state).Via(name)` per incoming transition (every
// transition into the state would repeat the journal test; a later child may add it), and choosing by
// the sender of a signal.
//
// Dispatch (14.2.3.4.7 with 14.2.3.9.4). The submachine's states are nested in the submachine state, so
// a signal reaches the submachine first: its dispatch answers Handled, NotHandled, Completed or
// ExitedVia_<point>. NotHandled falls through to the submachine state's own transitions, then its
// containers'. While a machine runs as a submachine it has no event pool: a signal a behavior sends
// goes to the containing machine (through the shared context), which queues it (14.2.3.9.1); the
// submachine's own Send throws.
//
// Exit (14.2.3.7 exitPoint, 14.2.3.5, 14.2.3.4.6). `.ExitVia(name)` on a transition of the submachine
// exits every active state of the submachine, innermost first, runs the effect, and reports the exit
// point. The containing machine then exits the submachine state (its exit behavior) and takes the
// transition bound by `.ViaExit(name, x => ...)`: context-only guard and effect, mutually exclusive
// guards with an Else for the fallback. No enabled binding, or no binding at all (SM018), throws: the
// compound transition has nowhere to go. A transition of the containing machine that leaves the
// submachine state exits the submachine's states first. A machine started on its own (Start) that
// reaches an exit point throws before anything is exited: an exit point is a way out of a submachine.
//
// Completion (14.2.3.4.7, 14.2.3.8.3). A submachine state completes when its submachine enters a
// final state of its top region, like a composite whose regions are final; its `.OnCompletion()` rows
// then fire. It does not complete on entry (it is not a simple state, 14.2.3.4.1).
//
// Configuration and journal (14.2.3.1, 060-005). The containing machine's Configuration carries one
// MachineSubmachineSlot per active submachine state with the submachine's configuration, and
// Restore(snapshot) rebuilds the submachine from it without running a behavior. The containing machine's
// definition hash covers the submachine's. Restore(state, context) refuses a submachine state.
//
// Depth (example.md "Recursion depth"). No run-time depth limit: the submachine instances are fields
// fixed by the types, and SM021 rejects a machine that is (directly or not) its own submachine, so the
// nesting depth is a constant of the compilation. Taratibu's RoutineHost depth budget is for nested
// routine walks, which are created at run time.
//
// Scope (SM025, and Build throws on the submachine state itself). Not supported yet: deferral,
// invariants or a doActivity inside a machine used as a submachine, deferral or a doActivity in a
// machine with a submachine state, and deferral, invariants, a doActivity or fault and violation rows
// on the submachine state. Each needs its pump to see through the submachine (a deferred signal
// released by a configuration change inside it, an activity end posted to the right instance); a later
// child lifts them. Deep history of a composite that can remember a submachine state is SM025 too: the
// history slot stores the containing machine's leaf only, so restoring it would enter the submachine
// again instead of restoring its configuration (14.2.3.4.5, 14.2.3.4.7); shallow history is allowed.
// A region on a submachine state is UML-ill-formed (14.5.9.8 submachine_or_regions).
//
// Phase 5 (060-010): orthogonal regions. `.Region(name, r => ...)` declares a named region (RegionBuilder
// Design for the surface). The run-to-completion decisions (one transition per region in one step, the
// conflict and priority rule, firing order, deferral beside a region that takes the event, completion
// when every region is final, invariants over the whole configuration) are in the orthogonal emitter's
// Design (TimeWarp.Ramani.Generators, machine-emitter.orthogonal.cs), where they are implemented.
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// Declares one state of a machine. <see cref="Done"/> returns to the machine builder; a state
/// declared with a configure lambda is completed when the lambda returns.
/// </summary>
/// <typeparam name="TState">The enum whose members are the state ids.</typeparam>
/// <typeparam name="TContext">The type passed to the machine's behaviors.</typeparam>
public sealed class StateBuilder<TState, TContext> : INestedBuilder<StateMachineBuilder<TState, TContext>>
  where TState : struct, Enum
{
  private readonly StateMachineBuilder<TState, TContext> Parent;
  private readonly TState Id;
  private readonly bool IsConfiguredByLambda;
  private readonly List<TransitionDeclaration<TState>> Transitions = [];
  private readonly List<StateDeclaration<TState, TContext>> Substates = [];
  private Action<TContext>? EntryBehavior;
  private Action<TContext>? ExitBehavior;
  private TState? InitialTarget;
  private HistoryKind? HistoryPseudostate;
  private TState? HistoryDefault;
  private readonly List<Type> DeferredTypes = [];
  private readonly List<InvariantDeclaration<TContext>> InvariantDeclarations = [];
  private DoActivityDeclaration? DoActivityDeclaration;
  private readonly Type? SubmachineType;
  private readonly List<EntryReferenceDeclaration<TContext>> EntryReferences = [];
  private readonly List<RegionDeclaration<TState, TContext>> RegionDeclarations = [];
  private int OpenTransitions;

  internal StateBuilder(StateMachineBuilder<TState, TContext> parent, TState id, bool isConfiguredByLambda = false, Type? submachine = null)
  {
    Parent = parent;
    Id = id;
    IsConfiguredByLambda = isConfiguredByLambda;
    SubmachineType = submachine;
  }

  /// <summary>
  /// Sets the behavior that runs when the state is entered.
  /// </summary>
  /// <param name="behavior">The entry behavior.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when an entry behavior is already set.</exception>
  public StateBuilder<TState, TContext> Entry(Action<TContext> behavior)
  {
    ArgumentNullException.ThrowIfNull(behavior);
    if (EntryBehavior is not null)
    {
      throw new InvalidOperationException
      (
        $"State '{Id}' already has an entry behavior. A State has at most one (UML 2.5.1 14.2.2, Figure 14.1 entry 0..1)."
      );
    }

    EntryBehavior = behavior;
    return this;
  }

  /// <summary>
  /// Sets the behavior that runs when the state is exited.
  /// </summary>
  /// <param name="behavior">The exit behavior.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when an exit behavior is already set.</exception>
  public StateBuilder<TState, TContext> Exit(Action<TContext> behavior)
  {
    ArgumentNullException.ThrowIfNull(behavior);
    if (ExitBehavior is not null)
    {
      throw new InvalidOperationException
      (
        $"State '{Id}' already has an exit behavior. A State has at most one (UML 2.5.1 14.2.2, Figure 14.1 exit 0..1)."
      );
    }

    ExitBehavior = behavior;
    return this;
  }

  /// <summary>
  /// Sets the doActivity: work that starts after the entry behavior, runs concurrently with the state on
  /// the thread pool, and is cancelled before the exit behavior (UML 2.5.1 14.2.3.4.3). When it completes,
  /// the state's completion event is generated; when it throws, <see cref="OnFault{TException}"/> rows handle it.
  /// </summary>
  /// <param name="activity">The activity. It may read the context but must not write it.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when a doActivity is already set.</exception>
  public StateBuilder<TState, TContext> Do(Func<TContext, CancellationToken, Task> activity)
  {
    ArgumentNullException.ThrowIfNull(activity);
    ThrowIfSubmachineScope("a doActivity");
    SetDoActivity(new DoActivityDeclaration(activity, ResultType: null, Result: null));
    return this;
  }

  /// <summary>
  /// Sets a doActivity that returns a result. On completion <paramref name="result"/> applies the result
  /// to the context, on the machine's pump, before the state's completion event is dispatched.
  /// </summary>
  /// <typeparam name="TResult">The activity's result type.</typeparam>
  /// <param name="activity">The activity. It may read the context but must not write it.</param>
  /// <param name="result">Applies the result to the context; completion guards then read it from there.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when a doActivity is already set.</exception>
  public StateBuilder<TState, TContext> Do<TResult>(Func<TContext, CancellationToken, Task<TResult>> activity, Action<TContext, TResult> result)
  {
    ArgumentNullException.ThrowIfNull(activity);
    ArgumentNullException.ThrowIfNull(result);
    ThrowIfSubmachineScope("a doActivity");
    SetDoActivity(new DoActivityDeclaration(activity, typeof(TResult), result));
    return this;
  }

  /// <summary>
  /// Starts declaring a transition taken when this state's doActivity (or, for a composite, a doActivity
  /// of a state inside it) throws <typeparamref name="TException"/>. Of one state's fault rows the most
  /// specific matching type is tried first.
  /// </summary>
  /// <typeparam name="TException">The exception type handled.</typeparam>
  /// <returns>The nested transition builder; its guard and effect read the <see cref="DoActivityFaulted"/> event.</returns>
  public TransitionBuilder<TState, TContext, DoActivityFaulted> OnFault<TException>()
    where TException : Exception
  {
    ThrowIfSubmachineScope("a fault transition");
    OpenTransitions++;
    return new(this, typeof(TException));
  }

  /// <summary>
  /// Starts declaring a transition taken when a doActivity throws any exception: <c>OnFault&lt;Exception&gt;()</c>.
  /// </summary>
  /// <returns>The nested transition builder.</returns>
  public TransitionBuilder<TState, TContext, DoActivityFaulted> OnFault() => OnFault<Exception>();

  /// <summary>
  /// Declares the initial pseudostate of this state's region and the substate it enters on default
  /// entry (UML 2.5.1 14.2.3.4.5). Makes sense only on a composite state.
  /// </summary>
  /// <param name="target">The direct substate entered on default entry.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the region already has an initial pseudostate.</exception>
  public StateBuilder<TState, TContext> Initial(TState target)
  {
    ThrowIfSubmachine("an initial pseudostate");
    if (InitialTarget is not null)
    {
      throw new InvalidOperationException
      (
        $"State '{Id}': the region already has an initial pseudostate targeting '{InitialTarget}'. " +
        "A Region can have at most one initial Vertex (UML 2.5.1 14.5.8.6 initial_vertex)."
      );
    }

    InitialTarget = target;
    return this;
  }

  /// <summary>
  /// Declares a substate of this state's region, configured by <paramref name="configure"/>. The
  /// substate is complete when the lambda returns; do not call <see cref="Done"/> inside it.
  /// </summary>
  /// <param name="id">The substate id, unique in the machine.</param>
  /// <param name="configure">Configures the substate: behaviors, transitions, and its own region.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the id is already a substate here, or a transition in the lambda is not completed.</exception>
  public StateBuilder<TState, TContext> State(TState id, Action<StateBuilder<TState, TContext>> configure)
  {
    ArgumentNullException.ThrowIfNull(configure);
    ThrowIfSubmachine("a substate");
    StateBuilder<TState, TContext> substate = new(Parent, id, isConfiguredByLambda: true);
    configure(substate);
    AddSubstate(substate.Complete());
    return this;
  }

  /// <summary>
  /// Declares a named region of this state (UML 2.5.1 14.2.3.2, 060-010). A state with two or more
  /// regions is an orthogonal state: while it is active, one state of every region is active, and each
  /// signal is offered to every region (14.2.3.4.1, 14.2.3.9.4). The region is complete when the lambda
  /// returns. A state declares either named regions or its implicit region (Initial, State, Final), not both.
  /// </summary>
  /// <param name="name">The region name, unique among this state's regions.</param>
  /// <param name="configure">Declares the region's initial pseudostate, states and final states.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the name is already a region of this state, or the state is a submachine state.</exception>
  public StateBuilder<TState, TContext> Region(string name, Action<RegionBuilder<TState, TContext>> configure)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    ArgumentNullException.ThrowIfNull(configure);
    ThrowIfSubmachine("a region");
    foreach (RegionDeclaration<TState, TContext> existing in RegionDeclarations)
    {
      if (existing.Name == name)
      {
        throw new InvalidOperationException
        (
          $"State '{Id}': region '{name}' is declared twice. " +
          "All the members of a Namespace are distinguishable (UML 2.5.1 7.8.10 members_distinguishable)."
        );
      }
    }

    RegionBuilder<TState, TContext> region = new(Parent, Id, name);
    configure(region);
    RegionDeclarations.Add(region.Complete());
    return this;
  }

  /// <summary>
  /// Declares a final substate, which completes this state's region when entered (UML 2.5.1 14.2.3.6).
  /// </summary>
  /// <param name="id">The final state id, unique in the machine.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the id is already a substate here.</exception>
  public StateBuilder<TState, TContext> Final(TState id)
  {
    ThrowIfSubmachine("a final substate");
    AddSubstate(new StateDeclaration<TState, TContext>(id, Entry: null, Exit: null, IsFinal: true, Transitions: []));
    return this;
  }

  /// <summary>
  /// Declares the history pseudostate of this state's region (UML 2.5.1 14.2.3.7). A transition
  /// enters it with <see cref="TransitionBuilder{TState, TContext, TSignal}.GoToHistory"/>.
  /// </summary>
  /// <param name="kind">Shallow restores the last active direct substate; deep the last active configuration.</param>
  /// <param name="default">The state, inside this one, entered when there is nothing to restore; null for default entry.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the region already has a history pseudostate.</exception>
  public StateBuilder<TState, TContext> History(HistoryKind kind, TState? @default = null)
  {
    ThrowIfSubmachine("a history pseudostate");
    if (HistoryPseudostate is not null)
    {
      throw new InvalidOperationException
      (
        $"State '{Id}': the region already has a {HistoryPseudostate} history pseudostate. Ramani allows one history " +
        "pseudostate per Region (UML 2.5.1 14.5.8.6 allows at most one of each kind)."
      );
    }

    HistoryPseudostate = kind;
    HistoryDefault = @default;
    return this;
  }

  /// <summary>
  /// Starts declaring a transition triggered by <typeparamref name="TSignal"/>.
  /// </summary>
  /// <typeparam name="TSignal">The signal type that triggers the transition.</typeparam>
  /// <returns>The nested transition builder.</returns>
  public TransitionBuilder<TState, TContext, TSignal> On<TSignal>()
    where TSignal : ISignal
  {
    OpenTransitions++;
    return new(this);
  }

  /// <summary>
  /// Starts declaring a completion transition: a transition with no trigger, enabled when this state
  /// completes (UML 2.5.1 14.2.3.8.3). A simple state completes on entry, after its entry behavior; a
  /// composite state completes when its region enters a final state.
  /// </summary>
  /// <returns>The nested completion transition builder.</returns>
  public CompletionTransitionBuilder<TState, TContext> OnCompletion()
  {
    OpenTransitions++;
    return new(this);
  }

  /// <summary>
  /// Starts declaring a transition taken when an invariant of this state (or, while it is active, of
  /// a state inside it) does not hold. It must leave the state with <c>GoTo</c> or <c>GoToHistory</c>.
  /// </summary>
  /// <returns>The nested transition builder; its guard and effect read the <see cref="InvariantViolated"/> event.</returns>
  public TransitionBuilder<TState, TContext, InvariantViolated> OnViolation()
  {
    ThrowIfSubmachineScope("a violation transition");
    OpenTransitions++;
    return new(this);
  }

  /// <summary>
  /// Defers <typeparamref name="TSignal"/> in this state: a signal of that type (or a subtype) that
  /// enables no transition is kept, not discarded, and dispatched again once the active configuration
  /// changes (UML 2.5.1 14.2.3.4.4 Deferred Events). A composite's deferral holds while it is active.
  /// </summary>
  /// <typeparam name="TSignal">The signal type to defer.</typeparam>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the type is already deferred here.</exception>
  public StateBuilder<TState, TContext> Defer<TSignal>()
    where TSignal : ISignal
  {
    ThrowIfSubmachineScope("a deferrable trigger");
    if (DeferredTypes.Contains(typeof(TSignal)))
    {
      throw new InvalidOperationException
      (
        $"State '{Id}' already defers {typeof(TSignal).Name}. A State lists each deferrable trigger once (UML 2.5.1 14.5.9 deferrableTrigger)."
      );
    }

    DeferredTypes.Add(typeof(TSignal));
    return this;
  }

  /// <summary>
  /// Declares a state invariant: a condition that must hold while this state is active (UML 2.5.1
  /// 14.5.9 stateInvariant). It is checked as the state is entered (before its entry behavior), at the
  /// start of each step and at the end of each step. A violation raises <see cref="InvariantViolated"/>,
  /// handled by <see cref="OnViolation"/>; unhandled, it throws <see cref="MachineInvariantViolatedException"/>.
  /// </summary>
  /// <param name="condition">The condition. It must be pure; map an unknown fact to false.</param>
  /// <param name="name">The invariant's name, unique in this state.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the name is already used by an invariant of this state.</exception>
  public StateBuilder<TState, TContext> Invariant(Func<TContext, bool> condition, string name)
  {
    ArgumentNullException.ThrowIfNull(condition);
    ArgumentException.ThrowIfNullOrEmpty(name);
    ThrowIfSubmachineScope("a state invariant");
    foreach (InvariantDeclaration<TContext> existing in InvariantDeclarations)
    {
      if (existing.Name == name)
      {
        throw new InvalidOperationException
        (
          $"State '{Id}' already has an invariant named '{name}'. Invariant names are unique in a state, so a violation names one."
        );
      }
    }

    InvariantDeclarations.Add(new InvariantDeclaration<TContext>(name, condition));
    return this;
  }

  /// <summary>
  /// Declares a submachine state inside this state's region (UML 2.5.1 14.2.3.4.7, 060-009). Its
  /// behavior is <typeparamref name="TMachine"/>, a generated Ramani machine that shares this machine's
  /// context type. <paramref name="configure"/> declares its entry and exit behaviors, its own
  /// transitions, and its connection point references (<see cref="ViaEntry(string)"/>, <see cref="ViaExit"/>).
  /// </summary>
  /// <typeparam name="TMachine">The generated machine class used as the submachine.</typeparam>
  /// <param name="id">The submachine state id, unique in the machine.</param>
  /// <param name="configure">Configures the submachine state.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the id is already a substate here, or a transition in the lambda is not completed.</exception>
  public StateBuilder<TState, TContext> Submachine<TMachine>(TState id, Action<StateBuilder<TState, TContext>> configure)
    where TMachine : class
  {
    ArgumentNullException.ThrowIfNull(configure);
    ThrowIfSubmachine("a substate");
    StateBuilder<TState, TContext> substate = new(Parent, id, isConfiguredByLambda: true, typeof(TMachine));
    configure(substate);
    AddSubstate(substate.Complete());
    return this;
  }

  /// <summary>
  /// Enters the submachine through its entry point <paramref name="entryPoint"/> when no guarded entry
  /// reference is enabled (UML 2.5.1 14.2.3.5 ConnectionPointReference). Without any entry reference the
  /// submachine is entered by its default entry (its initial pseudostate).
  /// </summary>
  /// <param name="entryPoint">The name of an entry point declared by the submachine.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the state is not a submachine state, the entry point is referenced twice, or a second unguarded entry reference is declared.</exception>
  public StateBuilder<TState, TContext> ViaEntry(string entryPoint)
  {
    AddEntryReference(entryPoint, guard: null);
    return this;
  }

  /// <summary>
  /// Enters the submachine through its entry point <paramref name="entryPoint"/> when <paramref name="when"/>
  /// holds as the submachine state is entered. The guards of a state's entry references must be mutually
  /// exclusive; an unguarded entry reference is the fallback (060-009, StateBuilder Design).
  /// </summary>
  /// <param name="entryPoint">The name of an entry point declared by the submachine.</param>
  /// <param name="when">The guard. It reads the context only.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the state is not a submachine state or the entry point is referenced twice.</exception>
  public StateBuilder<TState, TContext> ViaEntry(string entryPoint, Func<TContext, bool> when)
  {
    ArgumentNullException.ThrowIfNull(when);
    AddEntryReference(entryPoint, when);
    return this;
  }

  /// <summary>
  /// Binds the transition taken when the submachine leaves through its exit point <paramref name="exitPoint"/>
  /// (UML 2.5.1 14.2.3.5, 14.2.3.7 exitPoint). Declare one binding per target, with mutually exclusive
  /// guards and an <c>.Else()</c> for the fallback.
  /// </summary>
  /// <param name="exitPoint">The name of an exit point declared by the submachine.</param>
  /// <param name="bind">Configures the transition: target, guard and effect. It is complete when the lambda returns.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the state is not a submachine state, or the binding has no target.</exception>
  public StateBuilder<TState, TContext> ViaExit(string exitPoint, Action<ExitTransitionBuilder<TState, TContext>> bind)
  {
    ArgumentException.ThrowIfNullOrEmpty(exitPoint);
    ArgumentNullException.ThrowIfNull(bind);
    ThrowIfNotSubmachine();
    ExitTransitionBuilder<TState, TContext> transition = new(exitPoint);
    bind(transition);
    Transitions.Add(transition.Complete());
    return this;
  }

  /// <summary>
  /// Completes the state and returns to the machine builder.
  /// </summary>
  /// <returns>The machine builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the state id is already declared, or the state is configured by a lambda.</exception>
  public StateMachineBuilder<TState, TContext> Done()
  {
    if (IsConfiguredByLambda)
    {
      throw new InvalidOperationException
      (
        $"State '{Id}' is configured by a lambda and is completed when the lambda returns. Remove .Done()."
      );
    }

    Parent.AddState(Complete());
    return Parent;
  }

  internal void AddTransition(TransitionDeclaration<TState> transition)
  {
    OpenTransitions--;
    Transitions.Add(transition);
  }

  internal StateDeclaration<TState, TContext> Complete()
  {
    if (OpenTransitions > 0)
    {
      throw new InvalidOperationException
      (
        $"State '{Id}' has a transition that is not completed. End every .On<TSignal>() with .Done(); " +
        "a transition without it is not part of the machine."
      );
    }

    return new StateDeclaration<TState, TContext>(Id, EntryBehavior, ExitBehavior, IsFinal: false, Transitions.ToArray())
    {
      Substates = Substates.ToArray(),
      Initial = InitialTarget,
      History = HistoryPseudostate,
      HistoryDefault = HistoryDefault,
      Deferred = DeferredTypes.ToArray(),
      Invariants = InvariantDeclarations.ToArray(),
      DoActivity = DoActivityDeclaration,
      Submachine = SubmachineType,
      Entries = EntryReferences.ToArray(),
      Regions = RegionDeclarations.ToArray(),
    };
  }

  private void AddEntryReference(string entryPoint, Func<TContext, bool>? guard)
  {
    ArgumentException.ThrowIfNullOrEmpty(entryPoint);
    ThrowIfNotSubmachine();
    foreach (EntryReferenceDeclaration<TContext> existing in EntryReferences)
    {
      if (existing.Name == entryPoint)
      {
        throw new InvalidOperationException
        (
          $"Submachine state '{Id}' already references entry point '{entryPoint}'. " +
          "All the members of a Namespace are distinguishable (UML 2.5.1 7.8.10 members_distinguishable)."
        );
      }

      if (guard is null && existing.Guard is null)
      {
        throw new InvalidOperationException
        (
          $"Submachine state '{Id}' already has the unguarded entry reference '{existing.Name}'; '{entryPoint}' would overlap it. " +
          "Guard one of them: Ramani fails fast instead of choosing arbitrarily (UML 2.5.1 14.2.3.9.4)."
        );
      }
    }

    EntryReferences.Add(new EntryReferenceDeclaration<TContext>(entryPoint, guard));
  }

  private void ThrowIfNotSubmachine()
  {
    if (SubmachineType is null)
    {
      throw new InvalidOperationException
      (
        $"State '{Id}' is not a submachine state. Only submachine States can have connection point references " +
        "(UML 2.5.1 14.5.9.8 submachine_states). Declare it with .Submachine<TMachine>(id, ...)."
      );
    }
  }

  private void ThrowIfSubmachine(string what)
  {
    if (SubmachineType is not null)
    {
      throw new InvalidOperationException
      (
        $"Submachine state '{Id}' cannot declare {what}: a State is not allowed to have both a submachine and Regions " +
        "(UML 2.5.1 14.5.9.8 submachine_or_regions)."
      );
    }
  }

  // 060-009 scope: a submachine state's own deferral, invariants and doActivity are not supported yet.
  private void ThrowIfSubmachineScope(string what)
  {
    if (SubmachineType is not null)
    {
      throw new InvalidOperationException
      (
        $"Submachine state '{Id}' cannot declare {what}: Ramani does not support deferral, invariants or a doActivity " +
        "on a submachine state yet (060-009 scope)."
      );
    }
  }

  private void SetDoActivity(DoActivityDeclaration declaration)
  {
    if (DoActivityDeclaration is not null)
    {
      throw new InvalidOperationException
      (
        $"State '{Id}' already has a doActivity. A State has at most one (UML 2.5.1 14.2.2, Figure 14.1 doActivity 0..1)."
      );
    }

    DoActivityDeclaration = declaration;
  }

  private void AddSubstate(StateDeclaration<TState, TContext> declaration)
  {
    foreach (StateDeclaration<TState, TContext> existing in Substates)
    {
      if (EqualityComparer<TState>.Default.Equals(existing.Id, declaration.Id))
      {
        throw new InvalidOperationException
        (
          $"State '{Id}': substate '{declaration.Id}' is declared twice. " +
          "All the members of a Namespace are distinguishable (UML 2.5.1 7.8.10 members_distinguishable)."
        );
      }
    }

    Substates.Add(declaration);
  }
}
