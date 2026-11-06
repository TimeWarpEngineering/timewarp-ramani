#region Purpose
// The state builder verbs of 060-009 for submachine states: `.Submachine<TMachine>(id, s => ...)`,
// `.ViaEntry(...)` and `.ViaExit(...)`, and the guards that keep submachine-only and
// non-submachine verbs apart.
#endregion
#region Design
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
#endregion

namespace TimeWarp.Ramani;

public sealed partial class StateBuilder<TState, TContext>
  where TState : struct, Enum
{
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
}
