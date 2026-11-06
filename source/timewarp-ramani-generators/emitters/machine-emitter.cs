#region Purpose
// Emits the generated half of the author's partial machine class: active state, event pool, dense
// signal ids, the (state, signal) dispatch switch, Enter_X/Exit_X sequences, Start/Restore/Send and
// the OnUnhandled hook.
#endregion
#region Design
// Emitted surface (one machine instance = one execution of the StateMachine, UML 2.5.1 14.2.3.1):
//   MachineName           const, the Machine.Named string (kept from 060-001).
//   Mermaid               const, the machine as a Mermaid stateDiagram-v2 (063-001, MermaidEmitter).
//   State                 the active state (phase 1: one top region, so one state).
//   IsStarted/IsCompleted IsCompleted is true once a FinalState of the top region is active
//                         (14.2.3.6: the region, and so the machine, has completed).
//   Start(context)        binds the context object and runs the initial compound transition
//                         (14.2.3.9.1 "Upon creation, a StateMachine will perform its initialization
//                         during which it executes an initial compound transition").
//   Restore(state, ctx)   binds the context and sets the active state without running behaviors, for a
//                         configuration observed or journaled elsewhere (example traces 5-7; 060-005).
//   Send(signal)          puts the signal in the event pool and, unless a step is already running,
//                         dispatches the pool one signal at a time (14.2.3.9.1 run-to-completion).
//   SignalsHandledIn(s)   the trigger types with a transition from s, so an OnUnhandled hook can
//                         build a "legal here" refusal like ganda's (example.md, discard vs refuse).
//   OnUnhandled           partial void hook, called when a dispatched signal enables no transition.
//                         The signal is discarded (14.2.3.9.1); the hook may log or throw to refuse.
//
// Restorable surface (060-005): the machine type implements IRestorableMachine<TContext>.
//   DefinitionHash        const, MachineDefinitionHash over the model (see machine-definition-hash.cs).
//   Configuration         the active configuration by state name (14.2.3.1); Empty before Start.
//   StepObserver          told after every completed step: Start reports Started after the initial
//                         entry; each dispatched signal reports Taken or Discarded. Dispatch returns
//                         whether a transition fired. A step that throws reports nothing.
//   Restore(snapshot, ctx) refuses a different DefinitionHash, a configuration that is not exactly one
//                         known state name, then sets State and binds the context. No behavior runs
//                         (14.2.3.4.5) and no step is reported. StateNameOf/TryStateOf map names with
//                         switches, so there is still no Enum.Parse or ToString reflection.
//
// Context: the context object is bound once (Start/Restore) and passed to every behavior, matching
// UML's context Classifier object that owns the execution (14.2.3.1). Rejected: a context parameter
// on Send (each call could pass a different object, so one execution would not have one context).
// 060-004 revisits context ownership (snapshot record or mutable) for guards.
//
// Run-to-completion: a signal sent while a step runs (from an entry, exit or effect behavior) is
// queued and dispatched after the current step completes, never re-entrantly. A behavior that throws
// ends the step: the pool is cleared (its signals were sent from an aborted step), the exception
// propagates, and State is the last state entered (14.2.3.4.5: the machine is "in" a state before its
// entry behavior runs; 14.2.3.4.6: it "left" a state only after its exit behavior completes).
// Not thread-safe without a doActivity; a machine with one sends every signal through its event
// pump (060-008, below).
//
// Step (14.2.3.9.6, flat case where the least common ancestor is the top region):
//   Exit_<source>()  ->  effect(context, signal)  ->  Enter_<target>()
// Enter_X sets State first, then runs the entry behavior. External self-transitions exit and
// re-enter (14.2.3.8.1 kind = external). FinalStates get Enter_X only: no exit, no behaviors and no
// outgoing rows (14.5.2.5). A signal dispatched in a FinalState finds no row and is discarded.
//
// Signals: dense ids (0..n-1) as private consts. SignalIdOf maps an instance to the id of its most
// specific listed type. If the active state has no row for it, NextSignalIdOf(signal, id) gives the
// next listed type in specificity order that the same signal also matches (a listed supertype, or
// a second interface it implements), and the loop retries. Every matching listed type is tried,
// most specific first, so a compatible signal matches whichever trigger the state lists
// (14.2.3.9.2), whatever the declaration order (review 060-002 M1). With no related signal types,
// NextSignalIdOf is `=> -1` and the loop runs once. No reflection: type patterns, typeof and switch
// only (no Activator, MethodInfo, Enum.Parse).
//
// Guards, internal transitions, choice and junction (060-004). The transitions of one state on one
// signal type form a group, one `case` of the dispatch switch:
// - a group of one unguarded transition that is not into a junction is emitted inline; for an
//   external transition to a state that is the phase-1 code, so a phase-1 machine emits the same code;
// - any other group calls `Fire<Source>On<Signal>(signal)`, which evaluates every guard of the
//   group first (guards are pure, 14.2.3.8), throws when more than one transition is enabled
//   (Ramani's fail-fast for 14.2.3.9.4, before any exit runs, so the state is unchanged), fires
//   the enabled one, falls back to the Else transition, and returns false when none is enabled.
//   On false the dispatch loop tries the signal's next compatible listed type, then OnUnhandled
//   (the signal is discarded, 14.2.3.9.1).
// - internal transition: only the effect runs; no Exit_ or Enter_ call (14.2.3.8.1).
// - junction (static, 14.2.3.7): `Select<Junction>(signal, out target)` evaluates the branch guards
//   while the group's guards are evaluated, before Exit_<source>; the transition is enabled only
//   when a branch is (or the junction has Else). Then exit, effect, enter target.
// - choice (dynamic, 14.2.3.7): exit and effect run first, then `Select<Choice>(signal)` evaluates
//   the branch guards against the context the effect may have changed and returns the target. No
//   true guard and no Else is ill formed: it throws (SM006 rejects that at compile time unless a
//   branch guard is the literal `true`). Several true guards throw, like a group (SM003 rejects a
//   literal-`true` branch beside another non-else branch, which would always throw when both hold).
// - `EnterTarget(state)` enters a target chosen at run time; emitted only when the machine has a
//   choice or junction.
// Guard and effect methods are `<Source>On<Signal>Guard`/`Effect`, with the transition's index in
// its group appended when the group has more than one; branch guards are
// `<Pseudostate>Branch<i>Guard`.
//
// Composite states (060-006), emitted only when the model is hierarchical (some state has a parent);
// a flat machine's code is unchanged apart from Restore refusing history slots. See
// machine-hierarchy.cs for the LCA rules.
// - State is the innermost active state. The active configuration is State and its ancestors,
//   read through the parent table `ParentOf` (a switch, so enum values need not be dense);
//   Configuration lists it outermost first (ActiveStatesOf) with the history slots.
// - Dispatch walks from State outward: for each active state, innermost first, it tries every
//   matching signal id; the first state with an enabled transition fires it. So a substate's
//   transition overrides a conflicting one of its container (14.2.3.9.4 firing priorities), and
//   signal-type specificity only orders transitions of one state.
// - Fire: `leaf = State` is captured, the active states below a composite source are exited at run
//   time (ExitBelow, innermost first), then the precomputed ExitPath (Exit_<s>(), Exit_<parent>() ...
//   up to the LCA), then the effect, then the precomputed EntryPath (Enter_<a>() ... Enter_<target>())
//   and the target's default entry (EnterInitial_<target>() when composite) or history entry
//   (EnterHistory_<c>()). Exits run before the effect: a side effect that commits progress belongs
//   in the effect, so that a failed exit leaves it undone (example.md ordering hazard).
// - Exit_X of a nested state sets State to its parent after the exit behavior, so a behavior that
//   throws leaves State at the innermost state not yet left (14.2.3.4.6).
// - History (14.2.3.7, 14.2.3.4.5): one `<C>History` field per composite with a history
//   pseudostate, written by Exit_<C>(leaf) after its exit behavior: the leaf (deep) or the direct
//   substate on the leaf's chain (shallow). EnterHistory_<C>() switches on it with a precomputed
//   entry path per remembered state; a remembered FinalState, or no value yet, takes the default
//   history transition, else default entry. A deep value whose leaf is a FinalState below a nested
//   composite P enters down to P and gives P default entry (the rule applied at that level).
// - Choice and junction targets are entered from the top region (EnterTarget).
// Phase 4 pump (060-007), emitted only for a machine that defers, has invariants or has completion
// transitions (MachineModel.HasRunToCompletionPump); any other machine keeps the code above. Decisions
// are in StateBuilder Design (TimeWarp.Ramani); the mechanics:
// - Step(signal): when the deferred queue is full and the current configuration would defer the
//   signal (WouldDefer: guards only, no behavior), it throws before anything runs. Then SettleStepStart
//   (invariants of the active states, at the start of the step), Dispatch, SettleStepEnd (the violation
//   found on entry, completion events with the invariants after each, the invariants again once no
//   completion is pending), then the step is reported with its accepted requests (DeferredSnapshot:
//   the deferred queue plus released signals not yet dispatched) and violations, then, when the
//   configuration changed, the deferred signals are released. One reported step per dispatched
//   signal; completions never surface alone. Start uses SettleStepEnd for the initial transition, and
//   clears IsStarted again when it fails with no state entered (HasEnteredState).
// - Deferral: EventPool is a deque (LinkedList). Dispatch checks Defers(level, signal) at each level
//   after that level's rows, innermost first. ReleaseDeferred moves the whole deferred queue to the
//   front of the pool in order and counts them (ReleasedCount); a released signal deferred again
//   with nothing changed is not reported. AbortStep returns undispatched released signals to the
//   deferred queue, the one in flight first. ReleasedInFlight is cleared when the signal is committed
//   (review M9): Defer has queued it, a signal row is about to exit or run its effect, or OnUnhandled is
//   about to run. A throw before that (start-of-step check, guard or junction conflict, a full deferred
//   queue) parks it; a throw after it does not, so no behavior runs twice. Restore refuses deferred signals the machine cannot defer (IsDeferrable).
// - Completion: Enter_<s> queues s on CompletionPool after its entry behavior when s is simple with
//   completion rows, and queues the parent when s is a final substate of a composite with completion
//   rows. RunCompletions dispatches them first-in first-out to Fire<s>Completion, skipping a state no
//   longer active, bounded by MachineLimits.CompletionStepLimit.
// - Invariants: Enter_<s> returns at once while a violation is pending, and a state with invariants
//   checks them (FirstViolatedInvariantOf, declaration order) before State is set, recording the
//   violation as on entry. ResolveViolations handles the pending one, or the first one of an active
//   state, outermost first (ViolationAtOrAbove), through DispatchViolationOnEntry (the state's own
//   rows, Fire<s>OnInvariantViolatedOnEntry: no exit of the never-entered state) or DispatchViolation
//   (the state's rows, then its containers', as normal fire rows). Unhandled: a typed exception. A
//   chain longer than the state count throws instead of looping. With invariants, deep history records
//   only a simple or final leaf, since a leaf left by an entry violation can be a composite.
// - Completion rows are Fire<s>Completion with guards `<s>CompletionGuard<i>`(context) and effects
//   `<s>CompletionEffect<i>`(context); violation rows are never inline and are not in the dispatch
//   switch, SignalsHandledIn or the HandledSignals arrays.
// doActivity and event pump (060-008), emitted only for a machine with a `.Do(...)`
// (MachineModel.HasDoActivities); any other machine keeps the code above. Decisions are in StateBuilder
// Design and MachineMailbox Design (TimeWarp.Ramani); the mechanics are at EmitActivityPump:
// - Start and Restore run as the pump's consumer (MachineMailbox.RunExclusive). Send posts to the
//   mailbox and returns; SendAsync returns the step's task; from a behavior both put the signal in the
//   run-to-completion pool. Completion, WhenIdleAsync, HostCancellation and DroppedActivityEnds are
//   the host's view of the pump. IsInStep is not emitted: the mailbox knows whether a step runs.
// - Enter_X starts the activity after the entry behavior and does not queue X's completion event (a
//   state with a doActivity completes when the activity completes); Exit_X aborts it before the exit
//   behavior. A final substate queues its composite's completion only when the composite's activity
//   is done (<X>IsDoDone).
// - Fault rows (`.OnFault<T>()`) are never inline: Fire<s>OnDoActivityFaulted tests the exception type
//   before the guard, and a row is enabled only when no row with a deeper (more specific) exception
//   type is. They are kept out of the signal switch, SignalsHandledIn and the HandledSignals arrays.
// Submachines (060-009), emitted only for a machine with connection points or used as a submachine
// (HasSubmachineProtocol) and for a machine with a submachine state (HasSubmachineStates); any other
// machine keeps the code above. Decisions are in StateBuilder Design; the mechanics:
// - Submachine side (EmitSubmachineProtocol): a nested `SubmachineResult` enum (NotHandled, Handled,
//   Completed, ExitedVia_<point>), IsSubmachine, EnterDefault and EnterVia_<point> (bind the context,
//   enter the path to the target, settle completion events), DispatchAsSubmachine (SettleStepStart,
//   Dispatch, SettleStepEnd unless an exit point was reached), ExitAsSubmachine (ExitConfiguration:
//   innermost first) and RestoreAsSubmachine (Restore(snapshot) under its own hash). A transition to an
//   exit point checks ThrowIfNotSubmachine before any exit, exits up to the top region, runs its effect,
//   and ReachExitPoint records the result and clears the completion pool (nothing is active). As a
//   submachine, Send throws and an unhandled signal does not call OnUnhandled (it falls through).
// - Containing side (EmitSubmachineStates): a `<S>Submachine` field per submachine state. Enter_<S>
//   runs the entry behavior, then EnterSubmachine_<S> (entry reference guards, fail fast on two, else the
//   unguarded reference, else EnterDefault); Exit_<S> calls ExitAsSubmachine before the exit behavior.
//   Dispatch asks DispatchSubmachine(level) at each level before that level's rows. A Completed or
//   ExitedVia_ result is stored and the state is queued on the completion pool, so a machine with a
//   submachine state always has the run-to-completion pump (HasCompletions); DispatchCompletion calls
//   Fire<S>Submachine, which fires Fire<S>ExitVia_<point> (the ViaExit group, a completion-style Fire
//   method with `<S>ExitVia_<point>Guard/Effect` members) or Fire<S>Completion, and throws for an exit
//   point with no enabled or no binding. The bound transition therefore fires in the same step, after
//   the step's own transition and before the step is reported. Configuration adds SubmachineSlots();
//   Restore(snapshot) checks the slots with the rest and calls RestoreAsSubmachine before anything of
//   this machine changes.
// Orthogonal states (060-010): a machine with a state of two or more regions is emitted by
// machine-emitter.orthogonal.cs instead (one slot per region, per-region dispatch in one step); its
// Design holds the decisions. Every other machine keeps the code above, byte for byte.
// Naming follows tw-csharp in emitted code: PascalCase members, no underscore prefixes. Enter_X and
// Exit_X keep the underscore between verb and state because the task names them that way and it
// keeps them apart from author members named EnterX. The same holds for 060-009's EnterVia_<point>, ExitedVia_<point>,
// EnterSubmachine_<S> and Fire<S>ExitVia_<point>: the task names the result ExitedVia_<name>, and the
// point name is kept as written so it reads like the DSL. Every name is fully qualified with global::,
// except lambda bodies, which bind through the copied using directives.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private const string SignalType = "global::TimeWarp.Ramani.ISignal";
  private const string RestorableType = "global::TimeWarp.Ramani.IRestorableMachine";
  private const string ConfigurationType = "global::TimeWarp.Ramani.MachineConfiguration";
  private const string OutcomeType = "global::TimeWarp.Ramani.MachineStepOutcome";
  private const string TaskType = "global::System.Threading.Tasks.Task";
  private const string CancellationTokenType = "global::System.Threading.CancellationToken";
  private const string MailboxType = "global::TimeWarp.Ramani.MachineMailbox";
  private const string NoNextSignalId = $"private static int NextSignalIdOf({SignalType} signal, int signalId) => -1;";

  public static string Emit(MachineModel model)
  {
    Writer writer = new();
    writer.Line("// <auto-generated/>");
    writer.Line
    (
      model.HasOrthogonalStates ? "// TimeWarp.Ramani.Generators: orthogonal machine dispatch."
      : model.IsHierarchical ? "// TimeWarp.Ramani.Generators: hierarchical machine dispatch."
      : "// TimeWarp.Ramani.Generators: flat machine dispatch."
    );
    writer.Line($"// Machine: {model.MachineName}; TState: {model.StateTypeName}; TContext: {model.ContextTypeName}");
    writer.Line("#nullable enable");
    writer.Blank();

    if (model.CompilationUnitUsings.Length > 0)
    {
      foreach (string directive in model.CompilationUnitUsings)
      {
        writer.Line(directive);
      }

      writer.Blank();
    }

    if (model.Namespace is not null)
    {
      writer.Line($"namespace {model.Namespace};");
      writer.Blank();
    }

    if (model.NamespaceUsings.Length > 0)
    {
      foreach (string directive in model.NamespaceUsings)
      {
        writer.Line(directive);
      }

      writer.Blank();
    }

    string[] headers = model.TypeHeaders.ToArray();
    for (int i = 0; i < headers.Length; i++)
    {
      // The machine type (the innermost header) implements IRestorableMachine (060-005).
      writer.Line(i == headers.Length - 1 ? $"{headers[i]} : {RestorableType}<{model.ContextTypeName}>" : headers[i]);
      writer.Open();
    }

    if (model.HasOrthogonalStates)
    {
      EmitOrthogonalBody(writer, model);
    }
    else
    {
      EmitBody(writer, model);
    }

    for (int i = 0; i < model.TypeHeaders.Length; i++)
    {
      writer.Close();
    }

    return writer.ToString();
  }

  private static void EmitBody(Writer writer, MachineModel model)
  {
    StateModel[] states = model.States.ToArray();
    TriggerModel[] triggers = model.Triggers.ToArray();
    TransitionModel[] transitions = model.Transitions.ToArray();
    string state = model.StateTypeName;
    string context = model.ContextTypeName;
    string nameText = InLiteral(model.MachineName);
    EmitConstants(writer, model, states, triggers, transitions);

    MachineHierarchy? hierarchy = model.IsHierarchical ? new MachineHierarchy(model) : null;
    StateModel[] histories = states.Where(static s => s.History is not null).ToArray();
    writer.Line(model.HasDeferrals
      ? $"private readonly global::System.Collections.Generic.LinkedList<{SignalType}> EventPool = new();"
      : $"private readonly global::System.Collections.Generic.Queue<{SignalType}> EventPool = new();");
    writer.Line($"private {context} MachineContext = default!;");
    if (!model.HasDoActivities)
    {
      // 060-008: a machine with a doActivity knows a step runs from its pump (MachineMailbox) instead.
      writer.Line("private bool IsInStep;");
    }

    EmitPumpFields(writer, model, state);
    foreach (StateModel composite in histories)
    {
      writer.Line($"private {state}? {composite.Name}History;");
    }

    EmitSubmachineFields(writer, model);

    writer.Blank();

    writer.Line(hierarchy is null ? "/// <summary>Gets the active state.</summary>" : "/// <summary>Gets the innermost active state; its ancestors are active too (UML 2.5.1 14.2.3.4.4).</summary>");
    writer.Line($"public {state} State {{ get; private set; }}");
    writer.Blank();
    writer.Line("/// <summary>Gets a value indicating whether Start or Restore has run.</summary>");
    writer.Line("public bool IsStarted { get; private set; }");
    writer.Blank();
    string[] finals = states.Where(static s => s.IsFinal && s.Parent is null).Select(s => $"{state}.{s.Name}").ToArray();
    writer.Line("/// <summary>Gets a value indicating whether a final state of the top region is active, so the machine has completed (UML 2.5.1 14.2.3.6).</summary>");
    writer.Line(finals.Length == 0
      ? "public bool IsCompleted => false;"
      : $"public bool IsCompleted => IsStarted && State is {string.Join(" or ", finals)};");
    writer.Blank();
    if (model.HasDeferrals)
    {
      writer.Line("/// <summary>Gets the deferred signals, oldest first (UML 2.5.1 14.2.3.4.4 Deferred Events).</summary>");
      writer.Line($"public global::System.Collections.Generic.IReadOnlyList<{SignalType}> Deferred => DeferredSnapshot();");
      writer.Blank();
    }

    EmitRestorableSurface(writer, context, hierarchy, histories.Length > 0, model.HasSubmachineStates);
    EmitStart(writer, model, context, hierarchy);
    EmitRestore(writer, model, states, state, context, nameText);
    EmitRestoreSnapshot(writer, model, states, state, context, nameText, hierarchy, histories);
    if (hierarchy is not null)
    {
      EmitHierarchyTables(writer, hierarchy, histories, state);
    }

    if (model.HasRunToCompletionPump)
    {
      EmitPumpSend(writer, model, state, nameText);
      EmitPump(writer, model, state, nameText, hierarchy);
    }
    else
    {
      EmitSend(writer, model, nameText);
    }

    if (model.HasSubmachineProtocol)
    {
      EmitSubmachineProtocol(writer, model, state, context, nameText, hierarchy);
    }

    EmitSignalsHandledIn(writer, states, transitions, state);

    writer.Line("/// <summary>");
    writer.Line("/// Called when a dispatched signal enables no transition in the active state. The signal is");
    writer.Line("/// discarded (UML 2.5.1 14.2.3.9.1). Implement it to log the signal, or throw to refuse it.");
    writer.Line("/// </summary>");
    writer.Line("/// <param name=\"signal\">The discarded signal.</param>");
    writer.Line("/// <param name=\"state\">The active state.</param>");
    writer.Line($"partial void OnUnhandled({SignalType} signal, {state} state);");
    writer.Blank();

    EmitDispatch(writer, model, transitions, triggers, state, hierarchy);
    EmitSignalIds(writer, triggers);
    EmitFireMethods(writer, model, transitions, triggers, state, nameText, hierarchy);
    EmitPseudostates(writer, model, states, state, nameText, hierarchy);
    EmitSubmachineStates(writer, model, state, nameText);

    foreach (StateModel s in states)
    {
      EmitEnter(writer, model, s, state);
      if (!s.IsFinal || s.Parent is not null)
      {
        EmitExit(writer, model, s, state, hierarchy);
      }
    }

    if (hierarchy is not null)
    {
      EmitHierarchyEntries(writer, hierarchy, transitions, state, nameText);
    }

    EmitBehaviorMethods(writer, model, states, transitions, triggers, context);
  }

  // The private static methods that hold the author's lambda bodies, in a fixed order: state behaviors,
  // transition guards and effects, invariants, branch guards, entry reference guards.
  private static void EmitBehaviorMethods(Writer writer, MachineModel model, StateModel[] states, TransitionModel[] transitions, TriggerModel[] triggers, string context)
  {
    foreach (StateModel s in states)
    {
      EmitBehaviorMethod(writer, s.Entry, $"{s.Name}EntryBehavior", [context]);
      EmitBehaviorMethod(writer, s.Exit, $"{s.Name}ExitBehavior", [context]);
      if (s.DoActivity is DoActivityModel doActivity)
      {
        string task = doActivity.ResultTypeName is string resultType ? $"{TaskType}<{resultType}>" : TaskType;
        EmitBehaviorMethod(writer, doActivity.Activity, $"{s.Name}DoActivity", [context, CancellationTokenType], task);
        if (doActivity.ResultTypeName is string result)
        {
          EmitBehaviorMethod(writer, doActivity.Result, $"{s.Name}DoResult", [context, result]);
        }
      }
    }

    foreach (IGrouping<(string Source, int TriggerId), TransitionModel> group in Groups(transitions))
    {
      TransitionModel[] rows = group.ToArray();
      if (group.Key.TriggerId < 0)
      {
        for (int i = 0; i < rows.Length; i++)
        {
          EmitBehaviorMethod(writer, rows[i].Guard, CompletionMemberName(rows, i, "Guard"), [context], "bool");
          EmitBehaviorMethod(writer, rows[i].Effect, CompletionMemberName(rows, i, "Effect"), [context]);
        }

        continue;
      }

      TriggerModel trigger = triggers[group.Key.TriggerId];
      for (int i = 0; i < rows.Length; i++)
      {
        EmitBehaviorMethod(writer, rows[i].Guard, MemberName(rows, i, trigger, "Guard"), [context, trigger.SignalTypeName], "bool");
        EmitBehaviorMethod(writer, rows[i].Effect, MemberName(rows, i, trigger, "Effect"), [context, trigger.SignalTypeName]);
      }
    }

    foreach (StateModel s in states)
    {
      InvariantModel[] invariants = s.Invariants.ToArray();
      for (int i = 0; i < invariants.Length; i++)
      {
        EmitBehaviorMethod(writer, invariants[i].Condition, InvariantMemberName(s, i), [context], "bool");
      }
    }

    foreach (PseudostateModel pseudostate in model.Pseudostates)
    {
      BranchModel[] branches = pseudostate.Branches.ToArray();
      for (int i = 0; i < branches.Length; i++)
      {
        EmitBehaviorMethod(writer, branches[i].Guard, BranchGuardName(pseudostate, i), [context, SignalType], "bool");
      }
    }

    foreach (StateModel s in states.Where(static s => s.IsSubmachineState))
    {
      EntryReferenceModel[] references = s.Submachine!.Entries.ToArray();
      for (int i = 0; i < references.Length; i++)
      {
        EmitBehaviorMethod(writer, references[i].Guard, EntryGuardName(s, i), [context], "bool");
      }
    }

    writer.TrimTrailingBlank();
  }

  // MachineName, DefinitionHash, the dense signal ids and the per-state handled-signal arrays.
  private static void EmitConstants(Writer writer, MachineModel model, StateModel[] states, TriggerModel[] triggers, TransitionModel[] transitions)
  {
    string name = SymbolDisplay.FormatLiteral(model.MachineName, quote: true);
    writer.Line("/// <summary>The name given to Machine.Named for this machine.</summary>");
    writer.Line($"public const string MachineName = {name};");
    writer.Blank();
    writer.Line("/// <summary>The lowercase hex SHA-256 of this machine's canonical definition (060-005). Restore refuses a snapshot taken under another.</summary>");
    writer.Line($"public const string DefinitionHash = \"{MachineDefinitionHash.Compute(model)}\";");
    writer.Blank();
    writer.Line("/// <summary>This machine as a Mermaid stateDiagram-v2, built from the same model as this code (063-001; mapping in mermaid-emitter.cs).</summary>");
    writer.Line($"public const string Mermaid = {MermaidEmitter.Literal(model)};");
    writer.Blank();

    foreach (TriggerModel trigger in triggers)
    {
      writer.Line($"private const int {trigger.ConstName} = {trigger.Id};");
    }

    if (triggers.Length > 0)
    {
      writer.Blank();
    }

    foreach (StateModel handled in states)
    {
      TriggerModel[] handledTriggers = transitions
        .Where(transition => transition.Source == handled.Name && transition.IsSignalRow)
        .Select(transition => triggers[transition.TriggerId])
        .Distinct()
        .ToArray();
      if (handledTriggers.Length > 0)
      {
        string types = string.Join(", ", handledTriggers.Select(static trigger => $"typeof({trigger.SignalTypeName})"));
        writer.Line($"private static readonly global::System.Type[] {handled.Name}HandledSignals = new global::System.Type[] {{ {types} }};");
      }
    }

    if (states.Any(s => transitions.Any(transition => transition.Source == s.Name && transition.IsSignalRow)))
    {
      writer.Blank();
    }
  }

  private static void EmitStart(Writer writer, MachineModel model, string context, MachineHierarchy? hierarchy)
  {
    // Emission requires an initial state: SM004 is an error, and a machine with errors is not emitted.
    writer.Line("/// <summary>");
    writer.Line("/// Binds the context object and runs the initial transition: the initial state is entered and");
    writer.Line("/// its entry behavior runs (UML 2.5.1 14.2.3.9.1). Signals sent meanwhile are dispatched after.");
    writer.Line("/// </summary>");
    writer.Line("/// <param name=\"context\">The context object passed to every behavior.</param>");
    if (model.HasDoActivities)
    {
      // 060-008: Start runs as the pump's consumer, so an activity that ends at once waits for it.
      writer.Line($"public void Start({context} context)");
      writer.Open();
      writer.Line("ThrowIfStarted();");
      writer.Line("PumpMailbox.ObserveHostCancellation(HostCancellation);");
      writer.Line("PumpMailbox.RunExclusive(() => StartStep(context));");
      writer.Line("if (IsCompleted)");
      writer.Open();
      writer.Line("PumpMailbox.Complete();");
      writer.Close();
      writer.Close();
      writer.Blank();
      writer.Line($"private void StartStep({context} context)");
    }
    else
    {
      writer.Line($"public void Start({context} context)");
    }

    writer.Open();
    writer.Line("ThrowIfStarted();");
    writer.Line("MachineContext = context;");
    writer.Line("IsStarted = true;");
    if (!model.HasDoActivities)
    {
      writer.Line("IsInStep = true;");
    }

    writer.Line("try");
    writer.Open();
    if (model.HasInvariants)
    {
      writer.Line("StepViolations.Clear();");
    }

    writer.Line($"Enter_{model.InitialState}();");
    if (hierarchy is not null && hierarchy[model.InitialState!].IsComposite)
    {
      writer.Line($"EnterInitial_{model.InitialState}();");
    }

    if (model.HasRunToCompletionPump)
    {
      writer.Line("SettleStepEnd();");
    }

    writer.Line($"NotifyStep(null, {OutcomeType}.Started);");
    writer.Line("DispatchEventPool();");
    writer.Close();
    if (model.HasRunToCompletionPump)
    {
      // 060-007 review M4: an initial state refused by its invariant, with no handler that enters
      // another state, leaves nothing entered. Start did not happen, so it can be called again.
      EmitAbortFinally(writer, model.HasInvariants ? "if (!HasEnteredState)" : null, hasStepFlag: !model.HasDoActivities);
    }
    else
    {
      EmitCatchClearFinally(writer);
    }
    writer.Close();
    writer.Blank();
  }

  private static void EmitRestorableSurface(Writer writer, string context, MachineHierarchy? hierarchy, bool hasHistory, bool hasSubmachines)
  {
    writer.Line("/// <summary>Gets or sets the observer told about each completed run-to-completion step (060-005).</summary>");
    writer.Line("public global::TimeWarp.Ramani.IMachineStepObserver? StepObserver { get; set; }");
    writer.Blank();
    writer.Line("/// <summary>Gets the active state configuration; empty before Start or Restore (UML 2.5.1 14.2.3.1).</summary>");
    string activeStates = hierarchy is null ? "new string[] { StateNameOf(State) }" : "ActiveStatesOf(State)";
    string history = hasHistory ? ", HistorySlots()" : string.Empty;
    if (hasSubmachines)
    {
      // 060-009: the active submachines' configurations are part of this one (MachineSubmachineSlot).
      history += ", submachines: SubmachineSlots()";
    }

    writer.Line($"public {ConfigurationType} Configuration => IsStarted ? new {ConfigurationType}({activeStates}{history}) : {ConfigurationType}.Empty;");
    writer.Blank();
    writer.Line($"string {RestorableType}<{context}>.Name => MachineName;");
    writer.Blank();
    writer.Line($"string {RestorableType}<{context}>.DefinitionHash => DefinitionHash;");
    writer.Blank();
  }

  // 060-005: the snapshot overload. Checks run before anything changes, and no behavior runs.
  private static void EmitRestoreSnapshot
  (
    Writer writer,
    MachineModel model,
    StateModel[] states,
    string state,
    string context,
    string nameText,
    MachineHierarchy? hierarchy,
    StateModel[] histories
  )
  {
    writer.Line("/// <summary>");
    writer.Line("/// Binds the context object and restores a stored configuration without running any entry, exit or");
    writer.Line("/// effect behavior: the restored state was already active, it is not entered again (UML 2.5.1 14.2.3.4.5).");
    writer.Line("/// </summary>");
    writer.Line("/// <param name=\"snapshot\">The stored definition hash and configuration.</param>");
    writer.Line("/// <param name=\"context\">The context object passed to every behavior.</param>");
    writer.Line("/// <exception cref=\"global::TimeWarp.Ramani.MachineDefinitionChangedException\">The snapshot was taken under another definition.</exception>");
    writer.Line("/// <exception cref=\"global::TimeWarp.Ramani.MachineConfigurationNotValidException\">The configuration is not valid for this definition.</exception>");
    writer.Line($"public void Restore(global::TimeWarp.Ramani.MachineSnapshot snapshot, {context} context)");
    writer.Open();
    writer.Line("global::System.ArgumentNullException.ThrowIfNull(snapshot);");
    writer.Line("ThrowIfStarted();");
    writer.Line("if (!string.Equals(snapshot.DefinitionHash, DefinitionHash, global::System.StringComparison.Ordinal))");
    writer.Open();
    writer.Line("throw new global::TimeWarp.Ramani.MachineDefinitionChangedException(MachineName, snapshot.DefinitionHash, DefinitionHash);");
    writer.Close();
    writer.Blank();
    EmitRestoreDeferredChecks(writer, model, nameText);
    if (hierarchy is null)
    {
      writer.Line("if (snapshot.Configuration.ActiveStates.Count != 1)");
      writer.Open();
      writer.Line("throw new global::TimeWarp.Ramani.MachineConfigurationNotValidException(MachineName, snapshot.Configuration, \"a flat machine has exactly one active state\");");
      writer.Close();
      writer.Blank();
      writer.Line("if (!TryStateOf(snapshot.Configuration.ActiveStates[0], out " + state + " state))");
      writer.Open();
      writer.Line($"throw new global::TimeWarp.Ramani.MachineConfigurationNotValidException(MachineName, snapshot.Configuration, \"'\" + snapshot.Configuration.ActiveStates[0] + \"' is not a state of machine '{nameText}'\");");
      writer.Close();
      writer.Blank();
      writer.Line("if (snapshot.Configuration.History.Count != 0)");
      writer.Open();
      writer.Line("throw new global::TimeWarp.Ramani.MachineConfigurationNotValidException(MachineName, snapshot.Configuration, \"the machine has no history pseudostate\");");
      writer.Close();
      writer.Blank();
      EmitRestoreSubmachines(writer, model, "snapshot.Configuration", "state", "context");
      writer.Line("MachineContext = context;");
      writer.Line("State = state;");
      EmitRestoreDeferred(writer, model);
      EmitRestoreTail(writer, model);
      writer.Close();
      writer.Blank();
    }
    else
    {
      EmitRestoreHierarchy(writer, model, state, nameText, histories);
    }

    EmitStateNames(writer, states, state, nameText);
  }

  // StateNameOf and TryStateOf: state names by switch, so there is no Enum.Parse or ToString reflection.
  private static void EmitStateNames(Writer writer, StateModel[] states, string state, string nameText)
  {
    writer.Line($"private static string StateNameOf({state} state) => state switch");
    writer.Open();
    foreach (StateModel s in states)
    {
      writer.Line($"{state}.{s.Name} => \"{s.Name}\",");
    }

    writer.Line($"_ => throw new global::System.ArgumentOutOfRangeException(nameof(state), state, \"Not a state of machine '{nameText}'.\"),");
    writer.Close(";");
    writer.Blank();

    writer.Line($"private static bool TryStateOf(string name, out {state} state)");
    writer.Open();
    writer.Line("switch (name)");
    writer.Open();
    foreach (StateModel s in states)
    {
      writer.Line($"case \"{s.Name}\":");
      writer.Indent();
      writer.Line($"state = {state}.{s.Name};");
      writer.Line("return true;");
      writer.Outdent();
    }

    writer.Line("default:");
    writer.Indent();
    writer.Line("state = default;");
    writer.Line("return false;");
    writer.Outdent();
    writer.Close();
    writer.Close();
    writer.Blank();
  }

  // 060-006: the configuration is a chain from a top-level state down to a simple or final state,
  // each the child of the one before (14.2.3.4.4: one active substate per active composite's
  // region), and each history slot names a composite with a history pseudostate and a remembered
  // path below it. Every check runs before anything changes.
  private static void EmitRestoreHierarchy(Writer writer, MachineModel model, string state, string nameText, StateModel[] histories)
  {
    const string NotValid = "global::TimeWarp.Ramani.MachineConfigurationNotValidException";
    writer.Line("global::TimeWarp.Ramani.MachineConfiguration configuration = snapshot.Configuration;");
    writer.Line("if (configuration.ActiveStates.Count == 0)");
    writer.Open();
    writer.Line($"throw new {NotValid}(MachineName, configuration, \"a started machine has at least one active state\");");
    writer.Close();
    writer.Blank();
    writer.Line($"{state}? parent = null;");
    writer.Line($"{state} leaf = default;");
    writer.Line("foreach (string name in configuration.ActiveStates)");
    writer.Open();
    writer.Line($"if (!TryStateOf(name, out {state} active) || ParentOf(active) != parent)");
    writer.Open();
    writer.Line("string expected = parent is " + state + " outer ? \"a substate of '\" + StateNameOf(outer) + \"'\" : \"a state of the top region\";");
    writer.Line($"throw new {NotValid}(MachineName, configuration, \"'\" + name + \"' is not \" + expected + \" of machine '{nameText}'\");");
    writer.Close();
    writer.Blank();
    writer.Line("parent = active;");
    writer.Line("leaf = active;");
    writer.Close();
    writer.Blank();
    writer.Line("if (IsComposite(leaf))");
    writer.Open();
    writer.Line($"throw new {NotValid}(MachineName, configuration, \"composite state '\" + StateNameOf(leaf) + \"' has no active substate\");");
    writer.Close();
    writer.Blank();
    foreach (StateModel composite in histories)
    {
      writer.Line($"{state}? {Camel(composite.Name)}History = null;");
    }

    writer.Line("foreach (global::TimeWarp.Ramani.MachineHistorySlot slot in configuration.History)");
    writer.Open();
    writer.Line("switch (slot.State)");
    writer.Open();
    foreach (StateModel composite in histories)
    {
      string local = $"{Camel(composite.Name)}History";
      writer.Line($"case \"{composite.Name}\" when {local} is null:");
      writer.Indent();
      writer.Line($"{local} = RememberedOf({state}.{composite.Name}, slot, isDeep: {(composite.History!.IsDeep ? "true" : "false")}, configuration);");
      writer.Line("break;");
      writer.Outdent();
    }

    writer.Line("default:");
    writer.Indent();
    writer.Line($"throw new {NotValid}(MachineName, configuration, \"'\" + slot.State + \"' is not a composite state with a history pseudostate, or has two history slots\");");
    writer.Outdent();
    writer.Close();
    writer.Close();
    writer.Blank();
    EmitRestoreSubmachines(writer, model, "configuration", "leaf", "context");
    writer.Line("MachineContext = context;");
    writer.Line("State = leaf;");
    foreach (StateModel composite in histories)
    {
      writer.Line($"{composite.Name}History = {Camel(composite.Name)}History;");
    }

    EmitRestoreDeferred(writer, model);
    EmitRestoreTail(writer, model);
    writer.Close();
    writer.Blank();

    if (histories.Length == 0)
    {
      return;
    }

    // A shallow slot is one direct substate; a deep slot is a chain down to a simple or final state.
    writer.Line($"private static {state} RememberedOf({state} composite, global::TimeWarp.Ramani.MachineHistorySlot slot, bool isDeep, global::TimeWarp.Ramani.MachineConfiguration configuration)");
    writer.Open();
    writer.Line("if (slot.Configuration.Count == 0 || !isDeep && slot.Configuration.Count != 1)");
    writer.Open();
    writer.Line($"throw new {NotValid}(MachineName, configuration, \"the history slot of '\" + slot.State + \"' must remember \" + (isDeep ? \"a path of states\" : \"exactly one direct substate\"));");
    writer.Close();
    writer.Blank();
    writer.Line($"{state} parent = composite;");
    writer.Line("foreach (string name in slot.Configuration)");
    writer.Open();
    writer.Line($"if (!TryStateOf(name, out {state} remembered) || ParentOf(remembered) != parent)");
    writer.Open();
    writer.Line($"throw new {NotValid}(MachineName, configuration, \"the history slot of '\" + slot.State + \"' remembers '\" + name + \"', which is not a substate of '\" + StateNameOf(parent) + \"'\");");
    writer.Close();
    writer.Blank();
    writer.Line("parent = remembered;");
    writer.Close();
    writer.Blank();
    writer.Line("if (isDeep && IsComposite(parent))");
    writer.Open();
    writer.Line($"throw new {NotValid}(MachineName, configuration, \"the deep history slot of '\" + slot.State + \"' ends in composite state '\" + StateNameOf(parent) + \"'\");");
    writer.Close();
    writer.Blank();
    writer.Line("return parent;");
    writer.Close();
    writer.Blank();
  }

  // 060-006: the parent table and the configuration readers built on it.
  private static void EmitHierarchyTables(Writer writer, MachineHierarchy hierarchy, StateModel[] histories, string state)
  {
    writer.Line("// Parent table: the composite state whose region owns each state; null in the top region.");
    writer.Line($"private static {state}? ParentOf({state} state) => state switch");
    writer.Open();
    foreach (IGrouping<string?, StateModel> group in hierarchy.States.Where(static s => s.Parent is not null).GroupBy(static s => s.Parent))
    {
      writer.Line($"{string.Join(" or ", group.Select(s => $"{state}.{s.Name}"))} => {state}.{group.Key},");
    }

    writer.Line("_ => null,");
    writer.Close(";");
    writer.Blank();

    StateModel[] composites = hierarchy.States.Where(static s => s.IsComposite).ToArray();
    writer.Line($"private static bool IsComposite({state} state) => state is {string.Join(" or ", composites.Select(s => $"{state}.{s.Name}"))};");
    writer.Blank();

    writer.Line("// The active configuration, outermost first (UML 2.5.1 14.2.3.4.4).");
    writer.Line($"private static string[] ActiveStatesOf({state} leaf)");
    writer.Open();
    writer.Line("global::System.Collections.Generic.List<string> path = new();");
    writer.Line($"for ({state}? level = leaf; level is {state} current; level = ParentOf(current))");
    writer.Open();
    writer.Line("path.Add(StateNameOf(current));");
    writer.Close();
    writer.Blank();
    writer.Line("path.Reverse();");
    writer.Line("return path.ToArray();");
    writer.Close();
    writer.Blank();

    if (histories.Length == 0)
    {
      return;
    }

    writer.Line("// The states below composite on the chain of a remembered state, outermost first.");
    writer.Line($"private static string[] PathBelow({state} composite, {state} remembered)");
    writer.Open();
    writer.Line("global::System.Collections.Generic.List<string> path = new();");
    writer.Line($"for ({state}? level = remembered; level is {state} current && current != composite; level = ParentOf(current))");
    writer.Open();
    writer.Line("path.Add(StateNameOf(current));");
    writer.Close();
    writer.Blank();
    writer.Line("path.Reverse();");
    writer.Line("return path.ToArray();");
    writer.Close();
    writer.Blank();

    writer.Line("private global::TimeWarp.Ramani.MachineHistorySlot[] HistorySlots()");
    writer.Open();
    writer.Line("global::System.Collections.Generic.List<global::TimeWarp.Ramani.MachineHistorySlot> slots = new();");
    foreach (StateModel composite in histories)
    {
      string local = $"remembered{composite.Name}";
      writer.Line($"if ({composite.Name}History is {state} {local})");
      writer.Open();
      writer.Line($"slots.Add(new global::TimeWarp.Ramani.MachineHistorySlot(\"{composite.Name}\", PathBelow({state}.{composite.Name}, {local})));");
      writer.Close();
      writer.Blank();
    }

    writer.Line("return slots.ToArray();");
    writer.Close();
    writer.Blank();
  }

  // 060-006: ExitBelow/ExitState (run-time exit of the active states below a composite source),
  // EnterInitial_<C> (default entry) and EnterHistory_<C> (history entry).
  private static void EmitHierarchyEntries(Writer writer, MachineHierarchy hierarchy, TransitionModel[] transitions, string state, string nameText)
  {
    StateModel[] nested = hierarchy.States.Where(static s => s.Parent is not null).ToArray();
    bool hasCompositeSource = transitions.Any(row => !row.IsInternal && hierarchy[row.Source].IsComposite);
    if (hasCompositeSource)
    {
      writer.Line("// Exits the active states below source, innermost first (UML 2.5.1 14.2.3.4.6).");
      writer.Line($"private void ExitBelow({state} source, {state} leaf)");
      writer.Open();
      writer.Line("while (State != source)");
      writer.Open();
      writer.Line("ExitState(State, leaf);");
      writer.Close();
      writer.Close();
      writer.Blank();
      writer.Line($"private void ExitState({state} state, {state} leaf)");
      writer.Open();
      writer.Line("switch (state)");
      writer.Open();
      foreach (StateModel s in nested)
      {
        writer.Line($"case {state}.{s.Name}:");
        writer.Indent();
        writer.Line($"Exit_{s.Name}({(s.History is null ? string.Empty : "leaf")});");
        writer.Line("return;");
        writer.Outdent();
      }

      writer.Line("default:");
      writer.Indent();
      writer.Line($"throw new global::System.ArgumentOutOfRangeException(nameof(state), state, \"Not a substate of machine '{nameText}'.\");");
      writer.Outdent();
      writer.Close();
      writer.Close();
      writer.Blank();
    }

    foreach (StateModel composite in hierarchy.States.Where(static s => s.IsComposite))
    {
      string initial = composite.InitialSubstate!;
      writer.Line($"// Default entry of {composite.Name}: its region's initial transition (UML 2.5.1 14.2.3.4.5).");
      writer.Line($"private void EnterInitial_{composite.Name}()");
      writer.Open();
      EmitEnterPath(writer, hierarchy, composite.Name, initial);
      writer.Close();
      writer.Blank();

      if (composite.History is not HistoryModel history)
      {
        continue;
      }

      string kind = history.IsDeep ? "deep" : "shallow";
      writer.Line($"// History entry of {composite.Name} ({kind}): restore the remembered {(history.IsDeep ? "configuration" : "direct substate")}; on first");
      writer.Line("// entry, or when it was a FinalState, take the default history transition (UML 2.5.1 14.2.3.4.5).");
      writer.Line($"private void EnterHistory_{composite.Name}()");
      writer.Open();
      writer.Line($"switch ({composite.Name}History)");
      writer.Open();
      IEnumerable<StateModel> remembered = history.IsDeep
        ? hierarchy.DescendantsOf(composite.Name).Where(static s => !s.IsComposite)
        : hierarchy.ChildrenOf(composite.Name);
      foreach (StateModel s in remembered)
      {
        if (s.IsFinal && s.Parent == composite.Name)
        {
          continue;
        }

        writer.Line($"case {state}.{s.Name}:");
        writer.Indent();
        if (s.IsFinal)
        {
          // Deep: a FinalState below a nested composite P; P gets default entry.
          EmitEnterPath(writer, hierarchy, composite.Name, s.Parent!);
        }
        else
        {
          EmitEnterPath(writer, hierarchy, composite.Name, s.Name);
        }

        writer.Line("return;");
        writer.Outdent();
      }

      writer.Line("default:");
      writer.Indent();
      if (history.Default is string @default)
      {
        EmitEnterPath(writer, hierarchy, composite.Name, @default);
      }
      else
      {
        writer.Line($"EnterInitial_{composite.Name}();");
      }

      writer.Line("return;");
      writer.Outdent();
      writer.Close();
      writer.Close();
      writer.Blank();
    }
  }

  // Enter_ for each state from below `from` down to target, outermost first, then the target's
  // default entry when it is composite. `from` null means the top region.
  private static void EmitEnterPath(Writer writer, MachineHierarchy hierarchy, string? from, string target)
  {
    foreach (string level in hierarchy.EntryPath(from, target))
    {
      writer.Line($"Enter_{level}();");
    }

    if (hierarchy[target].IsComposite)
    {
      writer.Line($"EnterInitial_{target}();");
    }
  }

  private static string Camel(string name) => char.ToLowerInvariant(name[0]) + name.Substring(1);

  private static void EmitRestore(Writer writer, MachineModel model, StateModel[] states, string state, string context, string nameText)
  {
    writer.Line("/// <summary>");
    writer.Line("/// Binds the context object and makes <paramref name=\"state\"/> the active state without running");
    writer.Line("/// any behavior, for a configuration observed or journaled elsewhere.");
    writer.Line("/// </summary>");
    writer.Line("/// <param name=\"state\">The state to make active. It must be a state of this machine.</param>");
    writer.Line("/// <param name=\"context\">The context object passed to every behavior.</param>");
    writer.Line($"public void Restore({state} state, {context} context)");
    writer.Open();
    writer.Line("ThrowIfStarted();");
    writer.Line("switch (state)");
    writer.Open();
    // 060-006: a composite state is active only with a substate, so the innermost state is restored.
    // 060-009: a submachine state needs its submachine's configuration, so only Restore(snapshot) restores it.
    StateModel[] restorable = states.Where(static s => !s.IsComposite && !s.IsSubmachineState).ToArray();
    foreach (StateModel s in restorable)
    {
      writer.Line($"case {state}.{s.Name}:");
    }

    if (restorable.Length > 0)
    {
      writer.Indent();
      writer.Line("break;");
      writer.Outdent();
    }

    writer.Line("default:");
    writer.Indent();
    string notRestorable = restorable.Length == states.Length
      ? "Not a state"
      : model.HasSubmachineStates ? "Not a simple or final state (restore a submachine state with Restore(snapshot, context))" : "Not a simple or final state";
    writer.Line($"throw new global::System.ArgumentOutOfRangeException(nameof(state), state, \"{notRestorable} of machine '{nameText}'.\");");
    writer.Outdent();
    writer.Close();
    writer.Blank();
    writer.Line("MachineContext = context;");
    writer.Line("State = state;");
    EmitRestoreTail(writer, model);
    writer.Close();
    writer.Blank();
  }

  // The last statement of every Restore. 060-008: a restored state with a doActivity starts it again.
  private static void EmitRestoreTail(Writer writer, MachineModel model)
  {
    writer.Line("IsStarted = true;");
    if (model.HasDoActivities)
    {
      writer.Line("PumpMailbox.ObserveHostCancellation(HostCancellation);");
      writer.Line("ResumeActivities();");
    }
  }

  private static void EmitSend(Writer writer, MachineModel model, string nameText)
  {
    writer.Line("/// <summary>");
    writer.Line("/// Sends a signal. It is dispatched now, or after the current step when sent from a behavior");
    writer.Line("/// (UML 2.5.1 14.2.3.9.1 run-to-completion). A signal that enables no transition is discarded");
    writer.Line("/// and reported to OnUnhandled.");
    writer.Line("/// </summary>");
    writer.Line("/// <param name=\"signal\">The signal.</param>");
    writer.Line($"public void Send({SignalType} signal)");
    writer.Open();
    writer.Line("global::System.ArgumentNullException.ThrowIfNull(signal);");
    writer.Line("if (!IsStarted)");
    writer.Open();
    writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}' is not started. Call Start or Restore first.\");");
    writer.Close();
    writer.Blank();
    EmitSubmachineSendCheck(writer, model, nameText);
    writer.Line("EventPool.Enqueue(signal);");
    writer.Line("if (IsInStep)");
    writer.Open();
    writer.Line("return;");
    writer.Close();
    writer.Blank();
    writer.Line("IsInStep = true;");
    writer.Line("try");
    writer.Open();
    writer.Line("DispatchEventPool();");
    writer.Close();
    EmitCatchClearFinally(writer);
    writer.Close();
    writer.Blank();

    writer.Line("private void ThrowIfStarted()");
    writer.Open();
    writer.Line("if (IsStarted)");
    writer.Open();
    writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}' is already started.\");");
    writer.Close();
    writer.Close();
    writer.Blank();

    writer.Line("private void DispatchEventPool()");
    writer.Open();
    writer.Line("while (EventPool.Count > 0)");
    writer.Open();
    writer.Line($"{SignalType} signal = EventPool.Dequeue();");
    writer.Line($"NotifyStep(signal, Dispatch(signal) ? {OutcomeType}.Taken : {OutcomeType}.Discarded);");
    writer.Close();
    writer.Close();
    writer.Blank();

    writer.Line($"private void NotifyStep({SignalType}? signal, {OutcomeType} outcome)");
    writer.Open();
    writer.Line("StepObserver?.OnStep(new global::TimeWarp.Ramani.MachineStep(signal, outcome, Configuration));");
    writer.Close();
    writer.Blank();
  }

  // 060-007: the phase-4 pump's state, emitted only for the features the machine uses.
  private static void EmitPumpFields(Writer writer, MachineModel model, string state)
  {
    if (model.HasDeferrals)
    {
      writer.Line($"private readonly global::System.Collections.Generic.LinkedList<{SignalType}> DeferredPool = new();");
      writer.Line("private int ReleasedCount;");
      writer.Line($"private {SignalType}? ReleasedInFlight;");
      writer.Line("private bool IsReleasePending;");
    }

    if (model.HasCompletions)
    {
      writer.Line($"private readonly global::System.Collections.Generic.Queue<{state}> CompletionPool = new();");
    }

    if (model.HasDoActivities)
    {
      writer.Line($"private {MailboxType}? Mailbox;");
      writer.Line("private long LastActivation;");
      writer.Line("private long DroppedActivityEndCount;");
      foreach (StateModel s in model.States.Where(static s => s.DoActivity is not null))
      {
        writer.Line($"private long {s.Name}Activation;");
        writer.Line($"private global::System.Threading.CancellationTokenSource? {s.Name}Cancellation;");
        writer.Line($"private {TaskType}? {s.Name}Activity;");
        if (s.IsComposite)
        {
          writer.Line($"private bool {s.Name}IsDoDone;");
        }
      }
    }

    if (model.HasInvariants)
    {
      writer.Line("private readonly global::System.Collections.Generic.List<global::TimeWarp.Ramani.InvariantViolated> StepViolations = new();");
      writer.Line("private global::TimeWarp.Ramani.InvariantViolated? PendingViolation;");
      writer.Line($"private {state} ViolatedState;");
      writer.Line("private bool IsViolationOnEntry;");
      writer.Line("private bool HasEnteredState;");
    }
  }

  // 060-007: a snapshot's deferred queue is checked with the rest, before anything changes.
  private static void EmitRestoreDeferredChecks(Writer writer, MachineModel model, string nameText)
  {
    const string NotValid = "global::TimeWarp.Ramani.MachineConfigurationNotValidException";
    if (!model.HasDeferrals)
    {
      writer.Line("if (snapshot.Deferred.Count != 0)");
      writer.Open();
      writer.Line($"throw new {NotValid}(MachineName, snapshot.Configuration, \"the machine defers no signal, but the snapshot holds deferred signals\");");
      writer.Close();
      writer.Blank();
      return;
    }

    writer.Line("if (snapshot.Deferred.Count > global::TimeWarp.Ramani.MachineLimits.DeferredQueueCapacity)");
    writer.Open();
    writer.Line($"throw new {NotValid}(MachineName, snapshot.Configuration, \"the snapshot holds more deferred signals than the deferred queue capacity\");");
    writer.Close();
    writer.Blank();
    writer.Line($"foreach ({SignalType} deferred in snapshot.Deferred)");
    writer.Open();
    writer.Line("if (deferred is null || !IsDeferrable(deferred))");
    writer.Open();
    writer.Line($"throw new {NotValid}(MachineName, snapshot.Configuration, \"a deferred signal of type '\" + deferred?.GetType().Name + \"' is not deferred by any state of machine '{nameText}'\");");
    writer.Close();
    writer.Close();
    writer.Blank();
  }

  private static void EmitRestoreDeferred(Writer writer, MachineModel model)
  {
    if (!model.HasDeferrals)
    {
      return;
    }

    writer.Line($"foreach ({SignalType} deferred in snapshot.Deferred)");
    writer.Open();
    writer.Line("DeferredPool.AddLast(deferred);");
    writer.Close();
    writer.Blank();
    writer.Line("IsReleasePending = DeferredPool.Count > 0;");
  }

  private static void EmitAbortFinally(Writer writer, string? notStartedCondition = null, bool hasStepFlag = true)
  {
    writer.Line("catch");
    writer.Open();
    writer.Line("AbortStep();");
    if (notStartedCondition is not null)
    {
      writer.Line(notStartedCondition);
      writer.Open();
      writer.Line("IsStarted = false;");
      writer.Close();
      writer.Blank();
    }

    writer.Line("throw;");
    writer.Close();
    if (hasStepFlag)
    {
      writer.Line("finally");
      writer.Open();
      writer.Line("IsInStep = false;");
      writer.Close();
    }
  }

  // 060-007: Send, ThrowIfStarted, DispatchEventPool, Step, NotifyStep and AbortStep of the phase-4
  // pump. The pool is a deque when the machine defers: released signals go back to its front.
  private static void EmitPumpSend(Writer writer, MachineModel model, string state, string nameText)
  {
    if (model.HasDoActivities)
    {
      EmitActivitySend(writer, model, nameText);
    }
    else
    {
      EmitStepSend(writer, model, nameText);
    }

    writer.Line("private void ThrowIfStarted()");
    writer.Open();
    writer.Line("if (IsStarted)");
    writer.Open();
    writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}' is already started.\");");
    writer.Close();
    writer.Close();
    writer.Blank();

    EmitPumpSteps(writer, model, state);
  }

  private static void EmitStepSend(Writer writer, MachineModel model, string nameText)
  {
    writer.Line("/// <summary>");
    writer.Line("/// Sends a signal. It is dispatched now, or after the current step when sent from a behavior");
    writer.Line("/// (UML 2.5.1 14.2.3.9.1 run-to-completion). A signal that enables no transition is deferred when an");
    writer.Line("/// active state defers it, otherwise discarded and reported to OnUnhandled.");
    writer.Line("/// </summary>");
    writer.Line("/// <param name=\"signal\">The signal.</param>");
    writer.Line($"public void Send({SignalType} signal)");
    writer.Open();
    writer.Line("global::System.ArgumentNullException.ThrowIfNull(signal);");
    writer.Line("if (!IsStarted)");
    writer.Open();
    writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}' is not started. Call Start or Restore first.\");");
    writer.Close();
    writer.Blank();
    EmitSubmachineSendCheck(writer, model, nameText);
    writer.Line(model.HasDeferrals ? "EventPool.AddLast(signal);" : "EventPool.Enqueue(signal);");
    writer.Line("if (IsInStep)");
    writer.Open();
    writer.Line("return;");
    writer.Close();
    writer.Blank();
    writer.Line("IsInStep = true;");
    writer.Line("try");
    writer.Open();
    writer.Line("DispatchEventPool();");
    writer.Close();
    EmitAbortFinally(writer);
    writer.Close();
    writer.Blank();
  }

  private static void EmitPumpSteps(Writer writer, MachineModel model, string state)
  {
    writer.Line("private void DispatchEventPool()");
    writer.Open();
    if (model.HasDeferrals)
    {
      writer.Line("while (true)");
      writer.Open();
      writer.Line("if (IsReleasePending)");
      writer.Open();
      writer.Line("IsReleasePending = false;");
      writer.Line("ReleaseDeferred();");
      writer.Close();
      writer.Blank();
      writer.Line("if (EventPool.Count == 0)");
      writer.Open();
      writer.Line("return;");
      writer.Close();
      writer.Blank();
      writer.Line($"{SignalType} signal = EventPool.First!.Value;");
      writer.Line("EventPool.RemoveFirst();");
      writer.Line("bool isReleased = ReleasedCount > 0;");
      writer.Line("if (isReleased)");
      writer.Open();
      writer.Line("ReleasedCount--;");
      writer.Line("ReleasedInFlight = signal;");
      writer.Close();
      writer.Blank();
      writer.Line("Step(signal, isReleased);");
      writer.Close();
    }
    else
    {
      writer.Line("while (EventPool.Count > 0)");
      writer.Open();
      writer.Line("Step(EventPool.Dequeue());");
      writer.Close();
    }

    writer.Close();
    writer.Blank();

    writer.Line("// One run-to-completion step: invariants checked before dispatch (facts can drift between steps), the");
    writer.Line("// signal dispatched, then completion events and invariants settled before the step is reported.");
    writer.Line(model.HasDeferrals ? $"private void Step({SignalType} signal, bool isReleased)" : $"private void Step({SignalType} signal)");
    writer.Open();
    if (model.HasDeferrals)
    {
      writer.Line("// A full deferred queue refuses the signal before any behavior runs (MachineLimits).");
      writer.Line($"if (DeferredPool.Count >= global::TimeWarp.Ramani.MachineLimits.DeferredQueueCapacity && WouldDefer(signal, out {state} deferring))");
      writer.Open();
      writer.Line("throw DeferredQueueFull(signal, deferring);");
      writer.Close();
      writer.Blank();
      writer.Line($"{state} before = State;");
    }

    if (model.HasInvariants)
    {
      writer.Line("StepViolations.Clear();");
    }

    writer.Line("SettleStepStart();");
    writer.Line($"{OutcomeType} outcome = Dispatch(signal);");
    if (model.HasDeferrals)
    {
      writer.Line("ReleasedInFlight = null;");
    }

    writer.Line("SettleStepEnd();");
    if (model.HasDeferrals)
    {
      writer.Line("bool isChanged = State != before;");
    }

    if (model.HasDeferrals)
    {
      string noViolations = model.HasInvariants ? " && StepViolations.Count == 0" : string.Empty;
      writer.Line($"if (isReleased && outcome == {OutcomeType}.Deferred && !isChanged{noViolations})");
      writer.Open();
      writer.Line("// A released signal deferred again: nothing changed, so no new step is reported.");
      writer.Line("return;");
      writer.Close();
      writer.Blank();
    }

    writer.Line("NotifyStep(signal, outcome);");
    if (model.HasDeferrals)
    {
      writer.Line("if (isChanged && DeferredPool.Count > 0)");
      writer.Open();
      writer.Line("// The active configuration changed: deferred signals go back to the front of the pool (14.2.3.4.4).");
      writer.Line("IsReleasePending = true;");
      writer.Close();
    }

    writer.Close();
    writer.Blank();

    writer.Line($"private void NotifyStep({SignalType}? signal, {OutcomeType} outcome)");
    writer.Open();
    writer.Line("if (StepObserver is null)");
    writer.Open();
    writer.Line("return;");
    writer.Close();
    writer.Blank();
    List<string> members = [];
    if (model.HasDeferrals)
    {
      members.Add("Deferred = DeferredSnapshot()");
    }

    if (model.HasInvariants)
    {
      members.Add("Violations = StepViolations.ToArray()");
    }

    string initializer = members.Count == 0 ? string.Empty : " { " + string.Join(", ", members) + " }";
    writer.Line($"StepObserver.OnStep(new global::TimeWarp.Ramani.MachineStep(signal, outcome, Configuration){initializer});");
    writer.Close();
    writer.Blank();

    writer.Line("// A failed step: queued signals were sent from an aborted step and are dropped. Released deferred");
    writer.Line("// signals not yet dispatched were accepted earlier, so they go back to the deferred queue, the one");
    writer.Line("// in flight first (still set only when the step failed before the signal was committed), in order.");
    writer.Line("private void AbortStep()");
    writer.Open();
    if (model.HasDeferrals)
    {
      writer.Line($"if (ReleasedInFlight is {SignalType} inFlight)");
      writer.Open();
      writer.Line("DeferredPool.AddLast(inFlight);");
      writer.Line("ReleasedInFlight = null;");
      writer.Close();
      writer.Blank();
      writer.Line("for (; ReleasedCount > 0; ReleasedCount--)");
      writer.Open();
      writer.Line("DeferredPool.AddLast(EventPool.First!.Value);");
      writer.Line("EventPool.RemoveFirst();");
      writer.Close();
      writer.Blank();
      writer.Line("IsReleasePending = DeferredPool.Count > 0;");
    }

    writer.Line("EventPool.Clear();");
    if (model.HasCompletions)
    {
      writer.Line("CompletionPool.Clear();");
    }

    if (model.HasInvariants)
    {
      writer.Line("PendingViolation = null;");
      writer.Line("IsViolationOnEntry = false;");
    }

    writer.Close();
    writer.Blank();
  }

  private static void EmitPump(Writer writer, MachineModel model, string state, string nameText, MachineHierarchy? hierarchy)
  {
    StateModel[] states = model.States.ToArray();
    TransitionModel[] transitions = model.Transitions.ToArray();
    TriggerModel[] triggers = model.Triggers.ToArray();

    writer.Line("// Start of a step: every active state's invariants (facts drift between steps), then any completion");
    writer.Line("// events a violation transition queued.");
    writer.Line("private void SettleStepStart()");
    writer.Open();
    if (model.HasInvariants)
    {
      writer.Line("ResolveViolations(isPendingOnly: false);");
    }

    if (model.HasCompletions)
    {
      writer.Line("RunCompletions();");
    }

    writer.Close();
    writer.Blank();
    writer.Line("// End of a step: the violation found on entry, then completion events (dispatch priority, 14.2.3.8.3)");
    writer.Line("// with every active state's invariants after each, then those invariants once no completion is pending.");
    writer.Line("private void SettleStepEnd()");
    writer.Open();
    if (model.HasInvariants)
    {
      writer.Line("ResolveViolations(isPendingOnly: true);");
    }

    if (model.HasCompletions)
    {
      writer.Line("RunCompletions();");
    }

    if (model.HasInvariants)
    {
      writer.Line("ResolveViolations(isPendingOnly: false);");
      if (model.HasCompletions)
      {
        writer.Line("RunCompletions();");
      }
    }

    writer.Close();
    writer.Blank();

    if (model.HasCompletions)
    {
      writer.Line("// Completion events fire only completion transitions; with none enabled the event is discarded.");
      writer.Line("private void RunCompletions()");
      writer.Open();
      writer.Line("int fired = 0;");
      writer.Line("while (CompletionPool.Count > 0)");
      writer.Open();
      writer.Line($"{state} completed = CompletionPool.Dequeue();");
      writer.Line("if (!IsActive(completed))");
      writer.Open();
      writer.Line("continue;");
      writer.Close();
      writer.Blank();
      writer.Line("if (++fired > global::TimeWarp.Ramani.MachineLimits.CompletionStepLimit)");
      writer.Open();
      writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}': completion transitions keep firing without reaching a stable configuration (UML 2.5.1 14.2.3.9.1).\");");
      writer.Close();
      writer.Blank();
      writer.Line("DispatchCompletion(completed);");
      if (model.HasInvariants)
      {
        writer.Line("ResolveViolations(isPendingOnly: false);");
      }

      writer.Close();
      writer.Close();
      writer.Blank();

      writer.Line($"private void DispatchCompletion({state} state)");
      writer.Open();
      writer.Line("switch (state)");
      writer.Open();
      HashSet<string> submachineStates = new(states.Where(static s => s.IsSubmachineState).Select(static s => s.Name), StringComparer.Ordinal);
      foreach (string source in transitions.Where(static t => t.IsCompletion).Select(static t => t.Source).Distinct().Where(source => !submachineStates.Contains(source)))
      {
        writer.Line($"case {state}.{source}:");
        writer.Indent();
        writer.Line($"Fire{source}Completion();");
        writer.Line("return;");
        writer.Outdent();
      }

      foreach (StateModel submachineState in states.Where(static s => s.IsSubmachineState))
      {
        // 060-009: the submachine of this state left through an exit point or completed.
        writer.Line($"case {state}.{submachineState.Name}:");
        writer.Indent();
        writer.Line($"Fire{submachineState.Name}Submachine();");
        writer.Line("return;");
        writer.Outdent();
      }

      writer.Close();
      writer.Close();
      writer.Blank();
    }

    if (model.HasCompletions || model.HasDoActivities)
    {
      writer.Line($"private bool IsActive({state} state)");
      writer.Open();
      if (hierarchy is null)
      {
        writer.Line("return State == state;");
      }
      else
      {
        writer.Line($"for ({state}? level = State; level is {state} active; level = ParentOf(active))");
        writer.Open();
        writer.Line("if (active == state)");
        writer.Open();
        writer.Line("return true;");
        writer.Close();
        writer.Close();
        writer.Blank();
        writer.Line("return false;");
      }

      writer.Close();
      writer.Blank();
    }

    if (model.HasInvariants)
    {
      EmitInvariantPump(writer, model, states, transitions, triggers, state, nameText, hierarchy);
    }

    if (model.HasDeferrals)
    {
      EmitDeferralPump(writer, model, states, transitions, triggers, state, nameText, hierarchy);
    }

    if (model.HasDoActivities)
    {
      EmitActivityPump(writer, model, states, transitions, state, nameText, hierarchy);
    }
  }

  private static void EmitInvariantPump
  (
    Writer writer,
    MachineModel model,
    StateModel[] states,
    TransitionModel[] transitions,
    TriggerModel[] triggers,
    string state,
    string nameText,
    MachineHierarchy? hierarchy
  )
  {
    const string Violated = "global::TimeWarp.Ramani.InvariantViolated";
    writer.Line("// Handles invariant violations until every active state's invariants hold: one found on entry (the state");
    writer.Line("// was not entered) or one of an active state, outermost first. Unhandled, it throws; nothing rolls back.");
    writer.Line("// isPendingOnly: only the violation found on entry, and any its handler finds on entry in turn.");
    writer.Line("private void ResolveViolations(bool isPendingOnly)");
    writer.Open();
    writer.Line("for (int handled = 0; ; handled++)");
    writer.Open();
    writer.Line($"{Violated}? violation = PendingViolation;");
    writer.Line($"{state} violated = ViolatedState;");
    writer.Line("bool isOnEntry = IsViolationOnEntry;");
    writer.Line("PendingViolation = null;");
    writer.Line("IsViolationOnEntry = false;");
    writer.Line("if (violation is null)");
    writer.Open();
    writer.Line("if (isPendingOnly)");
    writer.Open();
    writer.Line("return;");
    writer.Close();
    writer.Blank();
    writer.Line("violation = FindActiveViolation(out violated);");
    writer.Line("if (violation is null)");
    writer.Open();
    writer.Line("return;");
    writer.Close();
    writer.Close();
    writer.Blank();
    writer.Line($"if (handled > {states.Length})");
    writer.Open();
    writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}': violation transitions keep entering states whose invariants do not hold; the configuration does not settle.\");");
    writer.Close();
    writer.Blank();
    writer.Line("StepViolations.Add(violation);");
    writer.Line("if (!(isOnEntry ? DispatchViolationOnEntry(violated, violation) : DispatchViolation(violated, violation)))");
    writer.Open();
    writer.Line("throw new global::TimeWarp.Ramani.MachineInvariantViolatedException(MachineName, violation.State, violation.Invariant, isOnEntry);");
    writer.Close();
    writer.Close();
    writer.Close();
    writer.Blank();

    StateModel[] withInvariants = states.Where(static s => s.Invariants.Length > 0).ToArray();
    writer.Line("// The first invariant of the state that does not hold, in declaration order; null when all hold.");
    writer.Line($"private string? FirstViolatedInvariantOf({state} state)");
    writer.Open();
    writer.Line("switch (state)");
    writer.Open();
    foreach (StateModel s in withInvariants)
    {
      writer.Line($"case {state}.{s.Name}:");
      writer.Indent();
      InvariantModel[] invariants = s.Invariants.ToArray();
      for (int i = 0; i < invariants.Length; i++)
      {
        string literal = SymbolDisplay.FormatLiteral(invariants[i].Name, quote: true);
        writer.Line($"if (!{CallTarget(invariants[i].Condition, InvariantMemberName(s, i))}(MachineContext))");
        writer.Open();
        writer.Line($"return {literal};");
        writer.Close();
        writer.Blank();
      }

      writer.Line("return null;");
      writer.Outdent();
    }

    writer.Line("default:");
    writer.Indent();
    writer.Line("return null;");
    writer.Outdent();
    writer.Close();
    writer.Close();
    writer.Blank();

    if (hierarchy is null)
    {
      writer.Line($"private {Violated}? FindActiveViolation(out {state} violated)");
      writer.Open();
      writer.Line("violated = State;");
      writer.Line($"return FirstViolatedInvariantOf(State) is string name ? new {Violated}(StateNameOf(State), name) : null;");
      writer.Close();
      writer.Blank();
    }
    else
    {
      writer.Line($"private {Violated}? FindActiveViolation(out {state} violated) => ViolationAtOrAbove(State, out violated);");
      writer.Blank();
      writer.Line("// Outermost first: a container's violation is handled before its substates'.");
      writer.Line($"private {Violated}? ViolationAtOrAbove({state} state, out {state} violated)");
      writer.Open();
      writer.Line($"if (ParentOf(state) is {state} parent && ViolationAtOrAbove(parent, out violated) is {Violated} outer)");
      writer.Open();
      writer.Line("return outer;");
      writer.Close();
      writer.Blank();
      writer.Line("violated = state;");
      writer.Line($"return FirstViolatedInvariantOf(state) is string name ? new {Violated}(StateNameOf(state), name) : null;");
      writer.Close();
      writer.Blank();
    }

    string[] handlers = transitions.Where(static t => t.IsViolation).Select(static t => t.Source).Distinct().ToArray();
    TriggerModel? violatedTrigger = transitions.FirstOrDefault(static t => t.IsViolation) is TransitionModel first ? triggers[first.TriggerId] : null;

    writer.Line("// An active state's violation: its own .OnViolation() transitions, then its containers' (14.2.3.9.4).");
    writer.Line($"private bool DispatchViolation({state} state, {Violated} signal)");
    writer.Open();
    if (handlers.Length == 0)
    {
      writer.Line("return false;");
    }
    else if (hierarchy is null)
    {
      writer.Line("switch (state)");
      writer.Open();
      foreach (string source in handlers)
      {
        writer.Line($"case {state}.{source}:");
        writer.Indent();
        writer.Line($"return {FireName(source, violatedTrigger!)}(signal);");
        writer.Outdent();
      }

      writer.Line("default:");
      writer.Indent();
      writer.Line("return false;");
      writer.Outdent();
      writer.Close();
    }
    else
    {
      writer.Line($"for ({state}? level = state; level is {state} source; level = ParentOf(source))");
      writer.Open();
      writer.Line("switch (source)");
      writer.Open();
      foreach (string source in handlers)
      {
        writer.Line($"case {state}.{source}:");
        writer.Indent();
        writer.Line($"if ({FireName(source, violatedTrigger!)}(signal))");
        writer.Open();
        writer.Line("return true;");
        writer.Close();
        writer.Blank();
        writer.Line("break;");
        writer.Outdent();
      }

      writer.Close();
      writer.Close();
      writer.Blank();
      writer.Line("return false;");
    }

    writer.Close();
    writer.Blank();

    writer.Line("// A violation found on entry: only the violated state's own .OnViolation() transitions apply.");
    writer.Line($"private bool DispatchViolationOnEntry({state} state, {Violated} signal)");
    writer.Open();
    if (handlers.Length == 0)
    {
      writer.Line("return false;");
    }
    else
    {
      writer.Line("switch (state)");
      writer.Open();
      foreach (string source in handlers)
      {
        writer.Line($"case {state}.{source}:");
        writer.Indent();
        writer.Line($"return {FireName(source, violatedTrigger!)}OnEntry(signal);");
        writer.Outdent();
      }

      writer.Line("default:");
      writer.Indent();
      writer.Line("return false;");
      writer.Outdent();
      writer.Close();
    }

    writer.Close();
    writer.Blank();
  }

  private static void EmitDeferralPump
  (
    Writer writer,
    MachineModel model,
    StateModel[] states,
    TransitionModel[] transitions,
    TriggerModel[] triggers,
    string state,
    string nameText,
    MachineHierarchy? hierarchy
  )
  {
    StateModel[] deferring = states.Where(static s => s.Deferred.Length > 0).ToArray();
    writer.Line("// Deferrable triggers per state; a compatible subtype is deferred too (UML 2.5.1 14.2.3.4.4, 14.2.3.9.2).");
    writer.Line($"private static bool Defers({state} state, {SignalType} signal) => state switch");
    writer.Open();
    foreach (StateModel s in deferring)
    {
      writer.Line($"{state}.{s.Name} => signal is {string.Join(" or ", s.Deferred)},");
    }

    writer.Line("_ => false,");
    writer.Close(";");
    writer.Blank();

    string[] all = deferring.SelectMany(static s => s.Deferred).Distinct().ToArray();
    writer.Line($"private static bool IsDeferrable({SignalType} signal) => signal is {string.Join(" or ", all)};");
    writer.Blank();

    writer.Line($"private void Defer({SignalType} signal, {state} state)");
    writer.Open();
    writer.Line("if (DeferredPool.Count >= global::TimeWarp.Ramani.MachineLimits.DeferredQueueCapacity)");
    writer.Open();
    writer.Line("throw DeferredQueueFull(signal, state);");
    writer.Close();
    writer.Blank();
    writer.Line("DeferredPool.AddLast(signal);");
    writer.Line("ReleasedInFlight = null;");
    writer.Close();
    writer.Blank();

    writer.Line($"private global::System.InvalidOperationException DeferredQueueFull({SignalType} signal, {state} state) =>");
    writer.Indent();
    writer.Line($"new(\"Machine '{nameText}': state '\" + StateNameOf(state) + \"' defers \" + signal.GetType().Name + \", but the deferred queue is full (\" + global::TimeWarp.Ramani.MachineLimits.DeferredQueueCapacity + \" signals).\");");
    writer.Outdent();
    writer.Blank();

    EmitWouldDefer(writer, model, transitions, triggers, state, hierarchy);

    writer.Line("// Every deferred signal goes back to the front of the pool, oldest first; one still deferred returns.");
    writer.Line("private void ReleaseDeferred()");
    writer.Open();
    writer.Line($"for (global::System.Collections.Generic.LinkedListNode<{SignalType}>? node = DeferredPool.Last; node is not null; node = node.Previous)");
    writer.Open();
    writer.Line("EventPool.AddFirst(node.Value);");
    writer.Close();
    writer.Blank();
    writer.Line("ReleasedCount += DeferredPool.Count;");
    writer.Line("DeferredPool.Clear();");
    writer.Close();
    writer.Blank();

    writer.Line("// Every accepted request not yet taken, oldest first: the deferred queue, then the released signals");
    writer.Line("// still waiting at the front of the pool (review M1). Fresh signals behind them are not included.");
    writer.Line($"private {SignalType}[] DeferredSnapshot()");
    writer.Open();
    writer.Line($"{SignalType}[] deferred = new {SignalType}[DeferredPool.Count + ReleasedCount];");
    writer.Line("DeferredPool.CopyTo(deferred, 0);");
    writer.Line($"global::System.Collections.Generic.LinkedListNode<{SignalType}>? node = EventPool.First;");
    writer.Line("for (int index = DeferredPool.Count; index < deferred.Length; index++)");
    writer.Open();
    writer.Line("deferred[index] = node!.Value;");
    writer.Line("node = node.Next;");
    writer.Close();
    writer.Blank();
    writer.Line("return deferred;");
    writer.Close();
    writer.Blank();
  }

  // 060-007 review M3: whether Dispatch would defer the signal in the current configuration. The same
  // walk as Dispatch (innermost first, each state's rows before its deferral), evaluating guards and
  // junction selections only, which run no behavior. Step asks it only when the deferred queue is full,
  // so a refused deferral fails the step before any behavior runs.
  // 060-008: Send and SendAsync of a machine with a doActivity. Every host signal goes through the pump
  // (MachineMailbox): Send posts and returns, SendAsync returns the step's task. A signal sent by a
  // behavior during a step (the calling thread is the consumer) stays in the run-to-completion pool and
  // runs after the current step, before the next posted item (14.2.3.9.1).
  private static void EmitActivitySend(Writer writer, MachineModel model, string nameText)
  {
    string add = model.HasDeferrals ? "EventPool.AddLast(signal);" : "EventPool.Enqueue(signal);";
    writer.Line("/// <summary>");
    writer.Line("/// Sends a signal through the event pump: it runs in its own run-to-completion step on the pump, after the");
    writer.Line("/// items already queued (UML 2.5.1 14.2.3.9.1). Safe from any thread; returns before the step runs. From a");
    writer.Line("/// behavior, the signal runs after the current step. A signal that enables no transition is deferred");
    writer.Line("/// when an active state defers it, otherwise discarded and reported to OnUnhandled.");
    writer.Line("/// </summary>");
    writer.Line("/// <param name=\"signal\">The signal.</param>");
    writer.Line($"public void Send({SignalType} signal)");
    writer.Open();
    EmitStartedCheck(writer, nameText);
    writer.Line("if (PumpMailbox.IsConsumerThread)");
    writer.Open();
    writer.Line(add);
    writer.Line("return;");
    writer.Close();
    writer.Blank();
    writer.Line("PumpMailbox.Post(signal);");
    writer.Close();
    writer.Blank();

    writer.Line("/// <summary>");
    writer.Line("/// Sends a signal through the event pump and returns a task that completes when its step has run, or");
    writer.Line("/// faults with the exception the step threw (the machine keeps running). From a behavior it is Send.");
    writer.Line("/// </summary>");
    writer.Line("/// <param name=\"signal\">The signal.</param>");
    writer.Line("/// <returns>The step's task.</returns>");
    writer.Line($"public {TaskType} SendAsync({SignalType} signal)");
    writer.Open();
    EmitStartedCheck(writer, nameText);
    writer.Line("if (PumpMailbox.IsConsumerThread)");
    writer.Open();
    writer.Line(add);
    writer.Line($"return {TaskType}.CompletedTask;");
    writer.Close();
    writer.Blank();
    writer.Line("return PumpMailbox.PostAndWaitAsync(signal);");
    writer.Close();
    writer.Blank();
  }

  private static void EmitStartedCheck(Writer writer, string nameText)
  {
    writer.Line("global::System.ArgumentNullException.ThrowIfNull(signal);");
    writer.Line("if (!IsStarted)");
    writer.Open();
    writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}' is not started. Call Start or Restore first.\");");
    writer.Close();
    writer.Blank();
  }

  // 060-008: the doActivity plumbing and the pump's public surface. Decisions in StateBuilder Design
  // (TimeWarp.Ramani) and MachineMailbox Design; the mechanics:
  // - Start<X>Activity (from Enter_X, after the entry behavior): a new activation id, a token source
  //   linked to HostCancellation, and Run<X>Activity on the thread pool.
  // - Run<X>Activity awaits the activity and posts DoActivityCompleted or DoActivityFaulted to the
  //   pump's activity lane. An OperationCanceledException while its own token is cancelled (exit or
  //   host) posts nothing. It never touches the machine's state.
  // - Abort<X>Activity (from Exit_X, before the exit behavior): clears the activation id (a later end
  //   is stale), cancels the token without running its callbacks on the pump (CancelAsync; the source is
  //   disposed once they ran) and hands the task to WhenIdleAsync.
  // - ProcessPumpItem is the mailbox's step: a host signal joins the run-to-completion pool, an
  //   activity end is StepActivityEnd; then the pool drains (behavior-sent and released signals).
  // - StepActivityEnd drops a stale end (DroppedActivityEnds) before anything runs; otherwise it is a
  //   step like Step: invariants, DispatchActivityEnd, completions, report, deferred release.
  // - DispatchActivityEnd: a completion clears the activation, runs the result behavior and queues the
  //   state's completion event (a composite's only when its region is final); a fault clears it and
  //   goes to DispatchFault (the state's fault rows, then its containers'), else a typed exception.
  private static void EmitActivityPump
  (
    Writer writer,
    MachineModel model,
    StateModel[] states,
    TransitionModel[] transitions,
    string state,
    string nameText,
    MachineHierarchy? hierarchy
  )
  {
    StateModel[] doStates = states.Where(static s => s.DoActivity is not null).ToArray();
    string context = model.ContextTypeName;
    const string Completed = "global::TimeWarp.Ramani.DoActivityCompleted";
    const string Faulted = "global::TimeWarp.Ramani.DoActivityFaulted";

    writer.Line("/// <summary>Gets or sets the host's token. Each doActivity's token is linked to it; cancelling it ends the activities");
    writer.Line("/// without a fault and cancels <see cref=\"Completion\"/>. Set it before Start or Restore.</summary>");
    writer.Line($"public {CancellationTokenType} HostCancellation {{ get; set; }}");
    writer.Blank();
    writer.Line("/// <summary>Gets the number of doActivity ends dropped because their activation was no longer current (the state was exited).</summary>");
    writer.Line("public long DroppedActivityEnds => global::System.Threading.Interlocked.Read(ref DroppedActivityEndCount);");
    writer.Blank();
    writer.Line("/// <summary>Gets a task that completes when a final state of the top region is active, faults when a step nobody");
    writer.Line("/// awaits fails (the pump stops), and is cancelled when <see cref=\"HostCancellation\"/> is cancelled.</summary>");
    writer.Line($"public {TaskType} Completion => PumpMailbox.Completion;");
    writer.Blank();
    writer.Line("/// <summary>Waits until no signal or activity end is queued, no step runs, and every doActivity of an exited state has unwound.</summary>");
    writer.Line("/// <returns>A task that completes when the pump is idle.</returns>");
    writer.Line($"public {TaskType} WhenIdleAsync() => PumpMailbox.WhenIdleAsync();");
    writer.Blank();

    writer.Line($"private {MailboxType} PumpMailbox");
    writer.Open();
    writer.Line("get");
    writer.Open();
    writer.Line($"{MailboxType}? mailbox = global::System.Threading.Volatile.Read(ref Mailbox);");
    writer.Line("if (mailbox is null)");
    writer.Open();
    writer.Line($"global::System.Threading.Interlocked.CompareExchange(ref Mailbox, new {MailboxType}(MachineName, ProcessPumpItem), null);");
    writer.Line("mailbox = Mailbox!;");
    writer.Close();
    writer.Blank();
    writer.Line("return mailbox;");
    writer.Close();
    writer.Close();
    writer.Blank();

    writer.Line("// One item from the pump: a host signal joins the run-to-completion pool; an activity end is its own step.");
    writer.Line($"private void ProcessPumpItem({SignalType} item, bool isActivityEnd)");
    writer.Open();
    writer.Line("try");
    writer.Open();
    writer.Line("if (isActivityEnd)");
    writer.Open();
    writer.Line("StepActivityEnd(item);");
    writer.Close();
    writer.Line("else");
    writer.Open();
    writer.Line(model.HasDeferrals ? "EventPool.AddLast(item);" : "EventPool.Enqueue(item);");
    writer.Close();
    writer.Blank();
    writer.Line("DispatchEventPool();");
    writer.Close();
    writer.Line("catch");
    writer.Open();
    writer.Line("AbortStep();");
    writer.Line("throw;");
    writer.Close();
    writer.Blank();
    writer.Line("if (IsCompleted)");
    writer.Open();
    writer.Line("PumpMailbox.Complete();");
    writer.Close();
    writer.Close();
    writer.Blank();

    writer.Line("// A doActivity end: dropped when its activation is not current, else one run-to-completion step.");
    writer.Line($"private void StepActivityEnd({SignalType} end)");
    writer.Open();
    writer.Line("if (!IsCurrentActivation(end))");
    writer.Open();
    writer.Line("global::System.Threading.Interlocked.Increment(ref DroppedActivityEndCount);");
    writer.Line("return;");
    writer.Close();
    writer.Blank();
    if (model.HasDeferrals)
    {
      writer.Line($"{state} before = State;");
    }

    if (model.HasInvariants)
    {
      writer.Line("StepViolations.Clear();");
    }

    writer.Line("SettleStepStart();");
    writer.Line($"{OutcomeType} outcome;");
    writer.Line("if (IsCurrentActivation(end))");
    writer.Open();
    writer.Line("outcome = DispatchActivityEnd(end);");
    writer.Close();
    writer.Line("else");
    writer.Open();
    writer.Line("// A start-of-step violation transition left the state: the end is stale now.");
    writer.Line("global::System.Threading.Interlocked.Increment(ref DroppedActivityEndCount);");
    writer.Line($"outcome = {OutcomeType}.Discarded;");
    writer.Close();
    writer.Blank();
    writer.Line("SettleStepEnd();");
    writer.Line("NotifyStep(end, outcome);");
    if (model.HasDeferrals)
    {
      writer.Line("if (State != before && DeferredPool.Count > 0)");
      writer.Open();
      writer.Line("IsReleasePending = true;");
      writer.Close();
    }

    writer.Close();
    writer.Blank();

    writer.Line($"private bool IsCurrentActivation({SignalType} end) => end switch");
    writer.Open();
    writer.Line($"{Completed} completed => completed.Activation != 0 && ActivationOf(completed.State) == completed.Activation,");
    writer.Line($"{Faulted} faulted => faulted.Activation != 0 && ActivationOf(faulted.State) == faulted.Activation,");
    writer.Line("_ => false,");
    writer.Close(";");
    writer.Blank();

    writer.Line("private long ActivationOf(string state) => state switch");
    writer.Open();
    foreach (StateModel s in doStates)
    {
      writer.Line($"\"{s.Name}\" => {s.Name}Activation,");
    }

    writer.Line("_ => 0,");
    writer.Close(";");
    writer.Blank();

    bool hasCompletion(string name) => transitions.Any(transition => transition.IsCompletion && transition.Source == name);
    writer.Line("// A current activity end: its completion runs the result behavior and generates the completion event");
    writer.Line("// (UML 2.5.1 14.2.3.8.3); its fault is dispatched to the fault transitions.");
    writer.Line($"private {OutcomeType} DispatchActivityEnd({SignalType} end)");
    writer.Open();
    writer.Line($"if (end is {Completed} completed)");
    writer.Open();
    writer.Line("switch (completed.State)");
    writer.Open();
    foreach (StateModel s in doStates)
    {
      DoActivityModel doActivity = s.DoActivity!;
      writer.Line($"case \"{s.Name}\":");
      writer.Indent();
      writer.Line($"{s.Name}Activation = 0;");
      if (doActivity.ResultTypeName is string resultType && doActivity.Result is ActivityModel result)
      {
        writer.Line($"{CallTarget(result, $"{s.Name}DoResult")}(MachineContext, ({resultType})completed.Result!);");
      }

      if (s.IsComposite)
      {
        writer.Line($"{s.Name}IsDoDone = true;");
        string[] finals = states.Where(other => other.IsFinal && other.Parent == s.Name).Select(other => $"{state}.{other.Name}").ToArray();
        if (hasCompletion(s.Name) && finals.Length > 0)
        {
          writer.Line($"if (State is {string.Join(" or ", finals)})");
          writer.Open();
          writer.Line($"CompletionPool.Enqueue({state}.{s.Name});");
          writer.Close();
        }
      }
      else if (hasCompletion(s.Name))
      {
        writer.Line($"CompletionPool.Enqueue({state}.{s.Name});");
      }

      writer.Line($"return {OutcomeType}.Taken;");
      writer.Outdent();
    }

    writer.Close();
    writer.Close();
    writer.Blank();
    writer.Line($"if (end is {Faulted} faulted && TryStateOf(faulted.State, out {state} faultedState))");
    writer.Open();
    writer.Line("switch (faultedState)");
    writer.Open();
    foreach (StateModel s in doStates)
    {
      writer.Line($"case {state}.{s.Name}:");
      writer.Indent();
      writer.Line($"{s.Name}Activation = 0;");
      writer.Line("break;");
      writer.Outdent();
    }

    writer.Close();
    writer.Blank();
    if (model.HasFaults)
    {
      writer.Line("if (DispatchFault(faultedState, faulted))");
      writer.Open();
      writer.Line($"return {OutcomeType}.Taken;");
      writer.Close();
      writer.Blank();
    }

    writer.Line("throw new global::TimeWarp.Ramani.MachineDoActivityFaultedException(MachineName, faulted.State, faulted.Exception);");
    writer.Close();
    writer.Blank();
    writer.Line($"return {OutcomeType}.Discarded;");
    writer.Close();
    writer.Blank();

    if (model.HasFaults)
    {
      string[] faultSources = transitions.Where(static t => t.IsFault).Select(static t => t.Source).Distinct().ToArray();
      TriggerModel faultTrigger = model.Triggers.ToArray()[transitions.First(static t => t.IsFault).TriggerId];
      writer.Line("// A doActivity fault: the owning state's fault transitions, then its containers' (14.2.3.9.4 priority).");
      writer.Line($"private bool DispatchFault({state} state, {Faulted} signal)");
      writer.Open();
      if (hierarchy is not null)
      {
        writer.Line($"for ({state}? level = state; level is {state} source; level = ParentOf(source))");
        writer.Open();
        writer.Line("switch (source)");
      }
      else
      {
        writer.Line("switch (state)");
      }

      writer.Open();
      foreach (string source in faultSources)
      {
        writer.Line($"case {state}.{source}:");
        writer.Indent();
        writer.Line($"if ({FireName(source, faultTrigger)}(signal))");
        writer.Open();
        writer.Line("return true;");
        writer.Close();
        writer.Blank();
        writer.Line("break;");
        writer.Outdent();
      }

      writer.Close();
      if (hierarchy is not null)
      {
        writer.Close();
      }

      writer.Blank();
      writer.Line("return false;");
      writer.Close();
      writer.Blank();
    }

    writer.Line("// Restore: every restored state with a doActivity starts it again, outermost first, as the pump's consumer.");
    writer.Line("private void ResumeActivities()");
    writer.Open();
    writer.Line("PumpMailbox.RunExclusive(() =>");
    writer.Open();
    foreach (StateModel s in doStates)
    {
      writer.Line($"if (IsActive({state}.{s.Name}))");
      writer.Open();
      writer.Line($"Start{s.Name}Activity();");
      writer.Close();
    }

    writer.Close(");");
    writer.Close();
    writer.Blank();

    foreach (StateModel s in doStates)
    {
      DoActivityModel doActivity = s.DoActivity!;
      string name = SymbolDisplay.FormatLiteral(s.Name, quote: true);
      writer.Line($"private void Start{s.Name}Activity()");
      writer.Open();
      writer.Line("long activation = ++LastActivation;");
      writer.Line($"{s.Name}Activation = activation;");
      if (s.IsComposite)
      {
        writer.Line($"{s.Name}IsDoDone = false;");
      }

      writer.Line("global::System.Threading.CancellationTokenSource cancellation = global::System.Threading.CancellationTokenSource.CreateLinkedTokenSource(HostCancellation);");
      writer.Line($"{s.Name}Cancellation = cancellation;");
      writer.Line($"{context} context = MachineContext;");
      writer.Line($"{CancellationTokenType} token = cancellation.Token;");
      writer.Line($"{s.Name}Activity = {TaskType}.Run(() => Run{s.Name}Activity(context, activation, token));");
      writer.Close();
      writer.Blank();

      writer.Line($"// Runs on the thread pool, beside the state; it only posts to the pump (never runs a transition here).");
      writer.Line($"private async {TaskType} Run{s.Name}Activity({context} context, long activation, {CancellationTokenType} cancellationToken)");
      writer.Open();
      writer.Line("try");
      writer.Open();
      string call = $"{CallTarget(doActivity.Activity, $"{s.Name}DoActivity")}(context, cancellationToken)";
      if (doActivity.ResultTypeName is string resultType)
      {
        writer.Line($"{resultType} result = await {call}.ConfigureAwait(false);");
        writer.Line($"PumpMailbox.PostActivityEnd(new {Completed}({name}, activation, result));");
      }
      else
      {
        writer.Line($"await {call}.ConfigureAwait(false);");
        writer.Line($"PumpMailbox.PostActivityEnd(new {Completed}({name}, activation, null));");
      }

      writer.Close();
      writer.Line("catch (global::System.OperationCanceledException) when (cancellationToken.IsCancellationRequested)");
      writer.Open();
      writer.Line("// Aborted by exit or by the host: not a fault, and the state does not complete (14.2.3.4.6).");
      writer.Close();
      writer.Line("catch (global::System.Exception exception)");
      writer.Open();
      writer.Line($"PumpMailbox.PostActivityEnd(new {Faulted}({name}, activation, exception));");
      writer.Close();
      writer.Close();
      writer.Blank();

      writer.Line($"private void Abort{s.Name}Activity()");
      writer.Open();
      writer.Line($"{s.Name}Activation = 0;");
      writer.Line($"{TaskType}? activity = {s.Name}Activity;");
      writer.Line($"{s.Name}Activity = null;");
      writer.Line("if (activity is not null)");
      writer.Open();
      writer.Line("PumpMailbox.TrackUnwinding(activity);");
      writer.Close();
      writer.Blank();
      writer.Line($"if ({s.Name}Cancellation is global::System.Threading.CancellationTokenSource cancellation)");
      writer.Open();
      writer.Line($"{s.Name}Cancellation = null;");
      writer.Line("// Callbacks run off the pump. The source is disposed only after the activity has unwound: its");
      writer.Line("// catch filter reads the token, and a disposed source would turn an own-cancel into a fault.");
      writer.Line($"{TaskType} cancelled = cancellation.CancelAsync();");
      writer.Line($"{TaskType} unwound = activity is null ? cancelled : {TaskType}.WhenAll(cancelled, activity);");
      writer.Line("_ = unwound.ContinueWith(static (_, source) => ((global::System.Threading.CancellationTokenSource)source!).Dispose(), cancellation, global::System.Threading.Tasks.TaskScheduler.Default);");
      writer.Close();
      writer.Close();
      writer.Blank();
    }
  }

  private static void EmitWouldDefer(Writer writer, MachineModel model, TransitionModel[] transitions, TriggerModel[] triggers, string state, MachineHierarchy? hierarchy)
  {
    TransitionModel[] signalRows = transitions.Where(static transition => transition.IsSignalRow).ToArray();
    writer.Line($"private bool WouldDefer({SignalType} signal, out {state} deferring)");
    writer.Open();
    if (hierarchy is null)
    {
      writer.Line($"{state} source = State;");
    }
    else
    {
      writer.Line($"for ({state}? level = State; level is {state} source; level = ParentOf(source))");
      writer.Open();
    }

    if (signalRows.Length > 0)
    {
      writer.Line("for (int signalId = SignalIdOf(signal); signalId >= 0; signalId = NextSignalIdOf(signal, signalId))");
      writer.Open();
      writer.Line("switch (source, signalId)");
      writer.Open();
      foreach (IGrouping<(string Source, int TriggerId), TransitionModel> group in Groups(signalRows))
      {
        TriggerModel trigger = triggers[group.Key.TriggerId];
        TransitionModel[] rows = group.ToArray();
        string typed = $"({trigger.SignalTypeName})signal";
        List<string> enabled = [];
        for (int i = 0; i < rows.Length; i++)
        {
          TransitionModel row = rows[i];
          string guard = row.Guard is ActivityModel activity && !row.IsElse
            ? $"{CallTarget(activity, MemberName(rows, i, trigger, "Guard"))}(MachineContext, {typed})"
            : "true";
          if (row.TargetKind == TransitionTargetKind.Junction)
          {
            string select = $"Select{JunctionIdentifier(model, row.Target)}(signal, out _)";
            enabled.Add(guard == "true" ? select : $"({guard} && {select})");
          }
          else
          {
            enabled.Add(guard);
          }
        }

        writer.Line($"case ({state}.{group.Key.Source}, {trigger.ConstName}):");
        writer.Indent();
        writer.Line(enabled.Contains("true") ? "deferring = default;" : $"if ({string.Join(" || ", enabled)})");
        if (enabled.Contains("true"))
        {
          writer.Line("return false;");
        }
        else
        {
          writer.Open();
          writer.Line("deferring = default;");
          writer.Line("return false;");
          writer.Close();
          writer.Blank();
          writer.Line("break;");
        }

        writer.Outdent();
      }

      writer.Close();
      writer.Close();
      writer.Blank();
    }

    writer.Line("if (Defers(source, signal))");
    writer.Open();
    writer.Line("deferring = source;");
    writer.Line("return true;");
    writer.Close();
    if (hierarchy is not null)
    {
      writer.Close();
    }

    writer.Blank();
    writer.Line("deferring = default;");
    writer.Line("return false;");
    writer.Close();
    writer.Blank();
  }

  private static string InvariantMemberName(StateModel state, int index) =>
    $"{state.Name}Invariant{index.ToString(System.Globalization.CultureInfo.InvariantCulture)}";

  private static void EmitCatchClearFinally(Writer writer)
  {
    writer.Line("catch");
    writer.Open();
    writer.Line("EventPool.Clear();");
    writer.Line("throw;");
    writer.Close();
    writer.Line("finally");
    writer.Open();
    writer.Line("IsInStep = false;");
    writer.Close();
  }

  private static void EmitSignalsHandledIn(Writer writer, StateModel[] states, TransitionModel[] transitions, string state)
  {
    writer.Line("/// <summary>Returns the signal types that have a transition from <paramref name=\"state\"/>.</summary>");
    writer.Line("/// <param name=\"state\">The state.</param>");
    writer.Line("/// <returns>The handled signal types, in declaration order; empty for a final state.</returns>");
    writer.Line($"public static global::System.Collections.Generic.IReadOnlyList<global::System.Type> SignalsHandledIn({state} state) => state switch");
    writer.Open();
    foreach (StateModel s in states)
    {
      if (transitions.Any(transition => transition.Source == s.Name && transition.IsSignalRow))
      {
        writer.Line($"{state}.{s.Name} => {s.Name}HandledSignals,");
      }
    }

    writer.Line("_ => global::System.Array.Empty<global::System.Type>(),");
    writer.Close(";");
    writer.Blank();
  }

  // 060-007: the dispatch switch holds signal rows only (completion and violation transitions are
  // fired by the pump). With the phase-4 pump, Dispatch returns the step outcome, and a level with no
  // enabled transition defers the signal when that level defers it, before any container is tried
  // (StateBuilder Design: transition before deferral, innermost first).
  private static void EmitDispatch(Writer writer, MachineModel model, TransitionModel[] transitions, TriggerModel[] triggers, string state, MachineHierarchy? hierarchy)
  {
    TransitionModel[] signalRows = transitions.Where(static transition => transition.IsSignalRow).ToArray();
    bool isPump = model.HasRunToCompletionPump;
    string taken = isPump ? $"return {OutcomeType}.Taken;" : "return true;";
    writer.Line(isPump ? $"private {OutcomeType} Dispatch({SignalType} signal)" : $"private bool Dispatch({SignalType} signal)");
    writer.Open();
    if (signalRows.Length > 0 || model.HasDeferrals || model.HasSubmachineStates)
    {
      if (hierarchy is not null)
      {
        // 14.2.3.9.4: the innermost active state's transitions first, then each container's.
        writer.Line($"for ({state}? level = State; level is {state} source; level = ParentOf(source))");
        writer.Open();
      }

      if (model.HasSubmachineStates)
      {
        // 060-009: an active submachine sees the signal before its state's own rows (14.2.3.4.7).
        writer.Line($"if (DispatchSubmachine({(hierarchy is null ? "State" : "source")}, signal))");
        writer.Open();
        writer.Line(taken);
        writer.Close();
        if (signalRows.Length > 0)
        {
          writer.Blank();
        }
      }

      if (signalRows.Length > 0)
      {
        writer.Line("for (int signalId = SignalIdOf(signal); signalId >= 0; signalId = NextSignalIdOf(signal, signalId))");
        writer.Open();
        writer.Line(hierarchy is null ? "switch (State, signalId)" : "switch (source, signalId)");
        writer.Open();
        foreach (IGrouping<(string Source, int TriggerId), TransitionModel> group in Groups(signalRows))
        {
          TriggerModel trigger = triggers[group.Key.TriggerId];
          TransitionModel[] rows = group.ToArray();
          writer.Line($"case ({state}.{group.Key.Source}, {trigger.ConstName}):");
          writer.Indent();
          if (IsInline(rows))
          {
            EmitFireRow(writer, model, rows, 0, trigger, targetVariable: null, hierarchy, $"({trigger.SignalTypeName})signal");
            writer.Line(taken);
          }
          else
          {
            writer.Line($"if ({FireName(group.Key.Source, trigger)}(({trigger.SignalTypeName})signal))");
            writer.Open();
            writer.Line(taken);
            writer.Close();
            writer.Blank();
            writer.Line("break;");
          }

          writer.Outdent();
        }

        writer.Close();
        writer.Close();
      }

      if (model.HasDeferrals)
      {
        if (signalRows.Length > 0)
        {
          writer.Blank();
        }

        string level = hierarchy is null ? "State" : "source";
        writer.Line($"if (Defers({level}, signal))");
        writer.Open();
        writer.Line($"Defer(signal, {level});");
        writer.Line($"return {OutcomeType}.Deferred;");
        writer.Close();
      }

      if (hierarchy is not null)
      {
        writer.Close();
      }

      writer.Blank();
    }

    if (model.HasDeferrals)
    {
      // 060-007 review M9: a discarded signal is committed before the hook runs; a throwing hook does
      // not park it for a second delivery.
      writer.Line("ReleasedInFlight = null;");
    }

    if (model.HasSubmachineProtocol)
    {
      // 060-009: as a submachine, an unhandled signal falls through to the containing state's rows.
      writer.Line("if (!IsSubmachine)");
      writer.Open();
      writer.Line("OnUnhandled(signal, State);");
      writer.Close();
      writer.Blank();
    }
    else
    {
      writer.Line("OnUnhandled(signal, State);");
    }

    writer.Line(isPump ? $"return {OutcomeType}.Discarded;" : "return false;");
    writer.Close();
    writer.Blank();
  }

  private static void EmitFireMethods
  (
    Writer writer,
    MachineModel model,
    TransitionModel[] transitions,
    TriggerModel[] triggers,
    string state,
    string nameText,
    MachineHierarchy? hierarchy
  )
  {
    foreach (IGrouping<(string Source, int TriggerId), TransitionModel> group in Groups(transitions))
    {
      TransitionModel[] rows = group.ToArray();
      if (rows[0].IsCompletion || rows[0].IsViaExit || IsInline(rows))
      {
        continue;
      }

      EmitFireMethod(writer, model, rows, triggers[group.Key.TriggerId], state, nameText, hierarchy, onEntry: false);
      if (rows[0].IsViolation)
      {
        EmitFireMethod(writer, model, rows, triggers[group.Key.TriggerId], state, nameText, hierarchy, onEntry: true);
      }
    }

    foreach (IGrouping<(string Source, int TriggerId), TransitionModel> group in Groups(transitions).Where(static group => group.Key.TriggerId < 0))
    {
      EmitFireMethod(writer, model, group.ToArray(), trigger: null, state, nameText, hierarchy, onEntry: false);
    }
  }

  // One Fire method for a group of rows of one source on one trigger (or the completion rows of one
  // source, trigger null): evaluate every guard, fail fast when two hold, fire the enabled row, else
  // the Else row, else return false. onEntry (060-007): the violated state was never entered, so the
  // rows skip its exit (see EmitFireRow).
  private static void EmitFireMethod
  (
    Writer writer,
    MachineModel model,
    TransitionModel[] rows,
    TriggerModel? trigger,
    string state,
    string nameText,
    MachineHierarchy? hierarchy,
    bool onEntry
  )
  {
    string source = rows[0].Source;
    bool isCompletion = trigger is null;
    string fireName = isCompletion ? CompletionFireName(rows[0]) : FireName(source, trigger!) + (onEntry ? "OnEntry" : string.Empty);
    writer.Line(isCompletion ? $"private bool {fireName}()" : $"private bool {fireName}({trigger!.SignalTypeName} signal)");
    writer.Open();
    if (rows.Length == 1 && rows[0] is { Guard: null, IsElse: false, IsFault: false } && rows[0].TargetKind != TransitionTargetKind.Junction)
    {
      // One unguarded row (a completion or violation transition; a signal row is inline): it fires.
      EmitFireRow(writer, model, rows, 0, trigger, targetVariable: null, hierarchy, isScoped: true, onEntry: onEntry);
      writer.Line("return true;");
      writer.Close();
      writer.Blank();
      return;
    }

    List<int> guarded = [];
    int elseRow = -1;
    for (int i = 0; i < rows.Length; i++)
    {
      TransitionModel row = rows[i];
      if (row.IsElse)
      {
        elseRow = i;
        continue;
      }

      guarded.Add(i);
      string guard = row.Guard is ActivityModel activity
        ? isCompletion
          ? $"{CallTarget(activity, CompletionMemberName(rows, i, "Guard"))}(MachineContext)"
          : $"{CallTarget(activity, MemberName(rows, i, trigger!, "Guard"))}(MachineContext, signal)"
        : "true";
      if (row.FaultType is string faultType)
      {
        // 060-008: the exception type filters the row before its guard runs.
        guard = guard == "true" ? $"signal.Exception is {faultType}" : $"signal.Exception is {faultType} && {guard}";
      }

      if (row.TargetKind == TransitionTargetKind.Junction)
      {
        writer.Line($"{state} target{i} = default;");
        string select = $"Select{JunctionIdentifier(model, row.Target)}(signal, out target{i})";
        writer.Line($"bool enabled{i} = {(guard == "true" ? select : $"{guard} && {select}")};");
      }
      else
      {
        writer.Line($"bool enabled{i} = {guard};");
      }
    }

    if (rows[0].IsFault)
    {
      // 060-008: the most specific matching exception type wins. Types that match one exception are on
      // one inheritance chain, so a row is enabled only when no deeper (more specific) row is.
      foreach (int i in guarded.OrderBy(i => rows[i].FaultDepth))
      {
        int[] deeper = guarded.Where(j => rows[j].FaultDepth > rows[i].FaultDepth).ToArray();
        if (deeper.Length > 0)
        {
          writer.Line($"enabled{i} = enabled{i} && !({string.Join(" || ", deeper.Select(static j => $"enabled{j}"))});");
        }
      }
    }

    if (guarded.Count > 1)
    {
      writer.Line($"if ({string.Join(" + ", guarded.Select(static i => $"(enabled{i} ? 1 : 0)"))} > 1)");
      writer.Open();
      string on = rows[0].ViaExitPoint is string exitPoint ? $"exit point '{exitPoint}'"
        : isCompletion ? "its completion event"
        : rows[0].IsFault ? "a doActivity fault"
        : trigger!.SimpleName;
      writer.Line($"throw {ConflictException(nameText, $"state '{source}'", on)};");
      writer.Close();
    }

    if (guarded.Count > 0)
    {
      writer.Blank();
    }

    foreach (int i in guarded)
    {
      writer.Line($"if (enabled{i})");
      writer.Open();
      EmitFireRow(writer, model, rows, i, trigger, $"target{i}", hierarchy, isScoped: true, onEntry: onEntry);
      writer.Line("return true;");
      writer.Close();
      writer.Blank();
    }

    if (elseRow < 0)
    {
      writer.Line("return false;");
    }
    else if (rows[elseRow].TargetKind == TransitionTargetKind.Junction)
    {
      writer.Line($"if (!Select{JunctionIdentifier(model, rows[elseRow].Target)}(signal, out {state} elseTarget))");
      writer.Open();
      writer.Line("return false;");
      writer.Close();
      writer.Blank();
      EmitFireRow(writer, model, rows, elseRow, trigger, "elseTarget", hierarchy, onEntry: onEntry);
      writer.Line("return true;");
    }
    else
    {
      EmitFireRow(writer, model, rows, elseRow, trigger, targetVariable: null, hierarchy, onEntry: onEntry);
      writer.Line("return true;");
    }

    writer.Close();
    writer.Blank();
  }

  // Exit, effect, enter for one enabled row. Internal: effect only. Junction: the target was selected
  // with the guards. Choice: the target is selected after exit and effect.
  private static void EmitFireRow
  (
    Writer writer,
    MachineModel model,
    TransitionModel[] rows,
    int i,
    TriggerModel? trigger,
    string? targetVariable,
    MachineHierarchy? hierarchy,
    string signal = "signal",
    bool isScoped = false,
    bool onEntry = false
  )
  {
    TransitionModel row = rows[i];
    if (row.IsSignalRow && model.HasDeferrals)
    {
      // 060-007 review M9: the signal is committed once its row is about to exit or run its effect.
      // A throw from here on does not park a released signal for a second run (nothing rolls back).
      writer.Line("ReleasedInFlight = null;");
    }

    if (hierarchy is not null)
    {
      EmitHierarchicalFireRow(writer, model, rows, i, trigger, targetVariable, hierarchy, signal, isScoped, onEntry);
      return;
    }

    if (row.TargetKind == TransitionTargetKind.ExitPoint)
    {
      // 060-009: checked before anything is exited (see EmitSubmachineProtocol).
      writer.Line($"ThrowIfNotSubmachine(\"{row.Target}\");");
    }

    if (!row.IsInternal && !onEntry)
    {
      writer.Line($"Exit_{row.Source}();");
    }

    if (EffectCall(rows, i, trigger, signal) is string effectCall)
    {
      writer.Line(effectCall);
    }

    if (row.IsInternal)
    {
      return;
    }

    switch (row.TargetKind)
    {
      case TransitionTargetKind.Junction:
        writer.Line($"EnterTarget({targetVariable});");
        break;
      case TransitionTargetKind.Choice:
        PseudostateModel choice = model.Pseudostates.First(pseudostate => pseudostate.IsChoice && pseudostate.Name == row.Target);
        writer.Line($"EnterTarget(Select{choice.Identifier}(signal));");
        break;
      case TransitionTargetKind.ExitPoint:
        writer.Line($"ReachExitPoint(SubmachineResult.ExitedVia_{row.Target});");
        break;
      default:
        writer.Line($"Enter_{row.Target}();");
        break;
    }
  }

  // 060-006: exits below the source (run time), the precomputed exit path up to the LCA, the effect,
  // then the precomputed entry path and the target's default or history entry. See
  // machine-hierarchy.cs. `leaf` is the innermost active state before the first exit; Exit_<C> of a
  // composite with history remembers it. Unless the caller's block already scopes it (isScoped), a
  // block keeps `leaf` local to this row: switch sections share one scope, and a Fire method's else
  // row would clash with the `leaf` of its guarded rows.
  private static void EmitHierarchicalFireRow
  (
    Writer writer,
    MachineModel model,
    TransitionModel[] rows,
    int i,
    TriggerModel? trigger,
    string? targetVariable,
    MachineHierarchy hierarchy,
    string signal,
    bool isScoped,
    bool onEntry
  )
  {
    TransitionModel row = rows[i];
    string? effect = EffectCall(rows, i, trigger, signal);
    if (row.IsInternal)
    {
      if (effect is not null)
      {
        writer.Line(effect);
      }

      return;
    }

    string? lca = hierarchy.Lca(row);
    List<string> exitPath = row.IsLocal ? [] : hierarchy.ExitPath(row.Source, lca);
    bool exitsBelow = hierarchy[row.Source].IsComposite;
    if (onEntry)
    {
      // 060-007: the violated source was never entered; State is its parent (or the state the
      // compound transition left), so only the source's ancestors below the LCA are exited.
      exitPath.RemoveAt(0);
      exitsBelow = false;
    }
    bool needsLeaf = exitsBelow || exitPath.Any(level => hierarchy[level].History is not null);
    bool opensBlock = needsLeaf && !isScoped;
    if (opensBlock)
    {
      writer.Open();
    }

    if (row.TargetKind == TransitionTargetKind.ExitPoint)
    {
      // 060-009: checked before anything is exited (see EmitSubmachineProtocol).
      writer.Line($"ThrowIfNotSubmachine(\"{row.Target}\");");
    }

    if (needsLeaf)
    {
      writer.Line($"{model.StateTypeName} leaf = State;");
    }

    if (exitsBelow)
    {
      writer.Line($"ExitBelow({model.StateTypeName}.{row.Source}, leaf);");
    }

    foreach (string level in exitPath)
    {
      writer.Line($"Exit_{level}({(hierarchy[level].History is null ? string.Empty : "leaf")});");
    }

    if (effect is not null)
    {
      writer.Line(effect);
    }

    switch (row.TargetKind)
    {
      case TransitionTargetKind.Junction:
        writer.Line($"EnterTarget({targetVariable});");
        break;
      case TransitionTargetKind.Choice:
        PseudostateModel choice = model.Pseudostates.First(pseudostate => pseudostate.IsChoice && pseudostate.Name == row.Target);
        writer.Line($"EnterTarget(Select{choice.Identifier}(signal));");
        break;
      case TransitionTargetKind.History:
        foreach (string level in hierarchy.EntryPath(lca, row.Target))
        {
          writer.Line($"Enter_{level}();");
        }

        writer.Line($"EnterHistory_{row.Target}();");
        break;
      case TransitionTargetKind.ExitPoint:
        writer.Line($"ReachExitPoint(SubmachineResult.ExitedVia_{row.Target});");
        break;
      default:
        EmitEnterPath(writer, hierarchy, lca, row.Target);
        break;
    }

    if (opensBlock)
    {
      writer.Close();
      writer.Blank();
    }
  }

  private static void EmitPseudostates(Writer writer, MachineModel model, StateModel[] states, string state, string nameText, MachineHierarchy? hierarchy)
  {
    if (model.Pseudostates.Length == 0)
    {
      return;
    }

    foreach (PseudostateModel pseudostate in model.Pseudostates)
    {
      BranchModel[] branches = pseudostate.Branches.ToArray();
      string name = InLiteral(pseudostate.Name);
      writer.Line($"// {pseudostate.KindName} \"{name}\": guards evaluated {(pseudostate.IsChoice ? "after exit and effect (dynamic)" : "before exit (static)")}, UML 2.5.1 14.2.3.7.");
      writer.Line(pseudostate.IsChoice
        ? $"private {state} Select{pseudostate.Identifier}({SignalType} signal)"
        : $"private bool Select{pseudostate.Identifier}({SignalType} signal, out {state} target)");
      writer.Open();
      List<int> guarded = [];
      int elseBranch = -1;
      for (int i = 0; i < branches.Length; i++)
      {
        if (branches[i].IsElse)
        {
          elseBranch = i;
          continue;
        }

        guarded.Add(i);
        writer.Line($"bool enabled{i} = {CallTarget(branches[i].Guard!, BranchGuardName(pseudostate, i))}(MachineContext, signal);");
      }

      if (guarded.Count > 1)
      {
        writer.Line($"if ({string.Join(" + ", guarded.Select(static i => $"(enabled{i} ? 1 : 0)"))} > 1)");
        writer.Open();
        writer.Line($"throw {ConflictException(nameText, $"{pseudostate.KindName.ToLowerInvariant()} '{name}'", "its outgoing transitions")};");
        writer.Close();
      }

      if (guarded.Count > 0)
      {
        writer.Blank();
      }

      foreach (int i in guarded)
      {
        writer.Line($"if (enabled{i})");
        writer.Open();
        if (pseudostate.IsChoice)
        {
          writer.Line($"return {state}.{branches[i].Target};");
        }
        else
        {
          writer.Line($"target = {state}.{branches[i].Target};");
          writer.Line("return true;");
        }

        writer.Close();
        writer.Blank();
      }

      if (pseudostate.IsChoice)
      {
        writer.Line(elseBranch >= 0
          ? $"return {state}.{branches[elseBranch].Target};"
          : $"throw new global::System.InvalidOperationException(\"Machine '{nameText}': no guard of choice '{name}' holds and it has no else, so the model is ill formed (UML 2.5.1 14.2.3.7).\");");
      }
      else if (elseBranch >= 0)
      {
        writer.Line($"target = {state}.{branches[elseBranch].Target};");
        writer.Line("return true;");
      }
      else
      {
        writer.Line("target = default;");
        writer.Line("return false;");
      }

      writer.Close();
      writer.Blank();
    }

    HashSet<string> targets = new(model.Pseudostates.SelectMany(static p => p.Branches.Select(static b => b.Target)), StringComparer.Ordinal);
    writer.Line($"private void EnterTarget({state} state)");
    writer.Open();
    writer.Line("switch (state)");
    writer.Open();
    foreach (StateModel s in states.Where(s => targets.Contains(s.Name)))
    {
      writer.Line($"case {state}.{s.Name}:");
      writer.Indent();
      if (hierarchy is null)
      {
        writer.Line($"Enter_{s.Name}();");
      }
      else
      {
        // A choice or junction is a vertex of the top region: enter the target from there.
        EmitEnterPath(writer, hierarchy, from: null, s.Name);
      }

      writer.Line("return;");
      writer.Outdent();
    }

    writer.Line("default:");
    writer.Indent();
    writer.Line($"throw new global::System.ArgumentOutOfRangeException(nameof(state), state, \"Not a choice or junction target of machine '{nameText}'.\");");
    writer.Outdent();
    writer.Close();
    writer.Close();
    writer.Blank();
  }

  // ---- 060-009: submachines ----

  private const string SubmachineSlotType = "global::TimeWarp.Ramani.MachineSubmachineSlot";
  private const string NotValidType = "global::TimeWarp.Ramani.MachineConfigurationNotValidException";

  private static void EmitSubmachineFields(Writer writer, MachineModel model)
  {
    if (model.HasSubmachineProtocol)
    {
      writer.Line("private SubmachineResult? SubmachineExit;");
    }

    foreach (StateModel s in model.States.Where(static s => s.IsSubmachineState))
    {
      string type = s.Submachine!.TypeName;
      writer.Line($"private readonly {type} {s.Name}Submachine = new();");
      writer.Line($"private {type}.SubmachineResult {s.Name}SubmachineResult;");
    }
  }

  private static void EmitSubmachineSendCheck(Writer writer, MachineModel model, string nameText)
  {
    if (!model.HasSubmachineProtocol)
    {
      return;
    }

    writer.Line("if (IsSubmachine)");
    writer.Open();
    writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}' runs as a submachine; send the signal to its containing machine, which dispatches it here first (UML 2.5.1 14.2.3.4.7).\");");
    writer.Close();
    writer.Blank();
  }

  // Restore(snapshot): one submachine slot per active submachine state, checked with the rest before
  // anything changes; the submachine's own Restore checks its configuration (and refuses it) before this
  // machine changes.
  private static void EmitRestoreSubmachines(Writer writer, MachineModel model, string configuration, string leaf, string context)
  {
    StateModel[] submachineStates = model.States.Where(static s => s.IsSubmachineState).ToArray();
    if (submachineStates.Length == 0)
    {
      return;
    }

    string state = model.StateTypeName;
    foreach (StateModel s in submachineStates)
    {
      writer.Line($"{SubmachineSlotType}? {Camel(s.Name)}SubmachineSlot = null;");
    }

    writer.Line($"foreach ({SubmachineSlotType} slot in {configuration}.Submachines ?? global::System.Array.Empty<{SubmachineSlotType}>())");
    writer.Open();
    writer.Line("switch (slot.State)");
    writer.Open();
    foreach (StateModel s in submachineStates)
    {
      string local = $"{Camel(s.Name)}SubmachineSlot";
      writer.Line($"case \"{s.Name}\" when {leaf} == {state}.{s.Name} && {local} is null:");
      writer.Indent();
      writer.Line($"{local} = slot;");
      writer.Line("break;");
      writer.Outdent();
    }

    writer.Line("default:");
    writer.Indent();
    writer.Line($"throw new {NotValidType}(MachineName, {configuration}, \"'\" + slot.State + \"' is not an active submachine state, or has two submachine slots\");");
    writer.Outdent();
    writer.Close();
    writer.Close();
    writer.Blank();
    foreach (StateModel s in submachineStates)
    {
      string local = $"{Camel(s.Name)}SubmachineSlot";
      writer.Line($"if ({leaf} == {state}.{s.Name} && {local} is null)");
      writer.Open();
      writer.Line($"throw new {NotValidType}(MachineName, {configuration}, \"submachine state '{s.Name}' is active, but the configuration holds no configuration of its submachine\");");
      writer.Close();
      writer.Blank();
      writer.Line($"if ({local} is not null)");
      writer.Open();
      writer.Line($"{s.Name}Submachine.RestoreAsSubmachine({local}.Configuration, {context});");
      writer.Close();
      writer.Blank();
    }
  }

  // The submachine side: what a containing machine's generated code calls. A machine runs as a
  // submachine between EnterVia_<point> (or EnterDefault, or RestoreAsSubmachine) and the step that
  // leaves through an exit point, or ExitAsSubmachine. Each call is one part of the containing machine's
  // run-to-completion step: it dispatches, then runs the completion events it generated (14.2.3.8.3),
  // and answers what happened. The submachine has no event pool of its own while it runs as one.
  private static void EmitSubmachineProtocol(Writer writer, MachineModel model, string state, string context, string nameText, MachineHierarchy? hierarchy)
  {
    ConnectionPointModel[] entries = model.ConnectionPoints.Where(static point => point.IsEntry).ToArray();
    ConnectionPointModel[] exits = model.ConnectionPoints.Where(static point => !point.IsEntry).ToArray();
    bool isPump = model.HasRunToCompletionPump;

    writer.Line("/// <summary>What a step of this machine did as the submachine of a containing submachine state (UML 2.5.1 14.2.3.4.7, 060-009).</summary>");
    writer.Line("public enum SubmachineResult");
    writer.Open();
    writer.Line("/// <summary>No transition of the submachine was enabled; the containing state's own transitions are tried next.</summary>");
    writer.Line("NotHandled,");
    writer.Blank();
    writer.Line("/// <summary>The submachine took the signal, or was entered, and is still active.</summary>");
    writer.Line("Handled,");
    writer.Blank();
    writer.Line("/// <summary>The submachine entered a final state of its top region, so the submachine state completes (UML 2.5.1 14.2.3.8.3).</summary>");
    writer.Line("Completed,");
    foreach (ConnectionPointModel exit in exits)
    {
      writer.Blank();
      writer.Line($"/// <summary>The submachine left through exit point '{exit.Name}' (UML 2.5.1 14.2.3.7 exitPoint).</summary>");
      writer.Line($"ExitedVia_{exit.Name},");
    }

    writer.Close();
    writer.Blank();

    writer.Line("/// <summary>Gets a value indicating whether this machine runs as the submachine of a containing machine's submachine state.</summary>");
    writer.Line("public bool IsSubmachine { get; private set; }");
    writer.Blank();

    void EmitEnter(string method, string summary, Action body)
    {
      writer.Line("/// <summary>");
      writer.Line($"/// {summary} Binds the context of the containing machine and runs the completion events");
      writer.Line("/// the entry generated. Called by the containing machine's generated code (060-009).");
      writer.Line("/// </summary>");
      writer.Line("/// <param name=\"context\">The containing machine's context object.</param>");
      writer.Line("/// <returns>Handled, or Completed or ExitedVia_ when the entry already led there.</returns>");
      writer.Line($"public SubmachineResult {method}({context} context)");
      writer.Open();
      writer.Line("BeginSubmachine(context);");
      writer.Line("try");
      writer.Open();
      body();
      writer.Line("return EndSubmachineStep(isTaken: true, wasCompleted: false);");
      writer.Close();
      EmitSubmachineCatchFinally(writer, isPump);
      writer.Close();
      writer.Blank();
    }

    EmitEnter("EnterDefault", "Enters this machine as a submachine by default entry: its initial transition (UML 2.5.1 14.2.3.4.7).", () =>
    {
      if (hierarchy is null)
      {
        writer.Line($"Enter_{model.InitialState}();");
      }
      else
      {
        EmitEnterPath(writer, hierarchy, null, model.InitialState!);
      }
    });
    foreach (ConnectionPointModel entry in entries)
    {
      EmitEnter($"EnterVia_{entry.Name}", $"Enters this machine as a submachine through entry point '{entry.Name}', into '{entry.Target}' (UML 2.5.1 14.2.3.7 entryPoint).", () =>
      {
        if (hierarchy is null)
        {
          writer.Line($"Enter_{entry.Target}();");
        }
        else
        {
          EmitEnterPath(writer, hierarchy, null, entry.Target!);
        }
      });
    }

    writer.Line("/// <summary>");
    writer.Line("/// Dispatches a signal the containing machine received while its submachine state is active: the");
    writer.Line("/// submachine sees it first (UML 2.5.1 14.2.3.4.7). Called by the containing machine's generated code.");
    writer.Line("/// </summary>");
    writer.Line("/// <param name=\"signal\">The signal.</param>");
    writer.Line("/// <returns>NotHandled when no transition was enabled, else Handled, Completed or ExitedVia_.</returns>");
    writer.Line($"public SubmachineResult DispatchAsSubmachine({SignalType} signal)");
    writer.Open();
    writer.Line("global::System.ArgumentNullException.ThrowIfNull(signal);");
    writer.Line("if (!IsSubmachine)");
    writer.Open();
    writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}' is not active as a submachine.\");");
    writer.Close();
    writer.Blank();
    writer.Line("bool wasCompleted = IsCompleted;");
    writer.Line("IsInStep = true;");
    writer.Line("try");
    writer.Open();
    if (isPump)
    {
      writer.Line("SettleStepStart();");
      writer.Line($"bool isTaken = Dispatch(signal) == {OutcomeType}.Taken;");
    }
    else
    {
      writer.Line("bool isTaken = Dispatch(signal);");
    }

    writer.Line("return EndSubmachineStep(isTaken, wasCompleted);");
    writer.Close();
    EmitSubmachineCatchFinally(writer, isPump);
    writer.Close();
    writer.Blank();

    writer.Line("/// <summary>");
    writer.Line("/// Exits every active state of this submachine, innermost first, because the containing submachine");
    writer.Line("/// state is exited (UML 2.5.1 14.2.3.4.6). Does nothing when the submachine is not active.");
    writer.Line("/// </summary>");
    writer.Line("public void ExitAsSubmachine()");
    writer.Open();
    writer.Line("if (!IsSubmachine)");
    writer.Open();
    writer.Line("return;");
    writer.Close();
    writer.Blank();
    writer.Line("IsInStep = true;");
    writer.Line("try");
    writer.Open();
    writer.Line("ExitConfiguration();");
    writer.Close();
    writer.Line("finally");
    writer.Open();
    writer.Line("IsInStep = false;");
    writer.Close();
    writer.Blank();
    writer.Line("EndSubmachine();");
    writer.Close();
    writer.Blank();

    writer.Line("/// <summary>");
    writer.Line("/// Restores this machine as the active submachine of a containing machine being restored (060-009):");
    writer.Line("/// the configuration is checked and set as by Restore(snapshot, context), and no behavior runs.");
    writer.Line("/// </summary>");
    writer.Line("/// <param name=\"configuration\">The submachine's stored configuration.</param>");
    writer.Line("/// <param name=\"context\">The containing machine's context object.</param>");
    writer.Line($"public void RestoreAsSubmachine({ConfigurationType} configuration, {context} context)");
    writer.Open();
    writer.Line("Restore(new global::TimeWarp.Ramani.MachineSnapshot(DefinitionHash, configuration), context);");
    writer.Line("IsSubmachine = true;");
    writer.Line("SubmachineExit = null;");
    writer.Close();
    writer.Blank();

    writer.Line($"private void BeginSubmachine({context} context)");
    writer.Open();
    writer.Line("ThrowIfStarted();");
    writer.Line("MachineContext = context;");
    writer.Line("IsStarted = true;");
    writer.Line("IsSubmachine = true;");
    writer.Line("SubmachineExit = null;");
    writer.Line("IsInStep = true;");
    writer.Close();
    writer.Blank();

    writer.Line("// The end of a submachine step: the completion events it generated, then what the containing state");
    writer.Line("// needs to know. After an exit point nothing is active, so no completion event runs.");
    writer.Line("private SubmachineResult EndSubmachineStep(bool isTaken, bool wasCompleted)");
    writer.Open();
    if (isPump)
    {
      writer.Line("if (SubmachineExit is null)");
      writer.Open();
      writer.Line("SettleStepEnd();");
      writer.Close();
      writer.Blank();
    }

    writer.Line("if (SubmachineExit is SubmachineResult exit)");
    writer.Open();
    writer.Line("EndSubmachine();");
    writer.Line("return exit;");
    writer.Close();
    writer.Blank();
    writer.Line("if (IsCompleted && !wasCompleted)");
    writer.Open();
    writer.Line("return SubmachineResult.Completed;");
    writer.Close();
    writer.Blank();
    writer.Line("return isTaken ? SubmachineResult.Handled : SubmachineResult.NotHandled;");
    writer.Close();
    writer.Blank();

    writer.Line("private void EndSubmachine()");
    writer.Open();
    writer.Line("IsStarted = false;");
    writer.Line("IsSubmachine = false;");
    writer.Line("SubmachineExit = null;");
    if (model.HasCompletions)
    {
      writer.Line("CompletionPool.Clear();");
    }

    writer.Close();
    writer.Blank();

    writer.Line("// An exit point is a way out of a submachine; a machine started on its own refuses it before any exit.");
    writer.Line("private void ThrowIfNotSubmachine(string exitPoint)");
    writer.Open();
    writer.Line("if (!IsSubmachine)");
    writer.Open();
    writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}' reached exit point '\" + exitPoint + \"', but it does not run as a submachine: an exit point leaves a submachine state (UML 2.5.1 14.2.3.7 exitPoint).\");");
    writer.Close();
    writer.Close();
    writer.Blank();

    writer.Line("// Every state was exited and the effect ran: the containing submachine state continues (14.2.3.5).");
    writer.Line("private void ReachExitPoint(SubmachineResult exit)");
    writer.Open();
    writer.Line("SubmachineExit = exit;");
    if (model.HasCompletions)
    {
      writer.Line("CompletionPool.Clear();");
    }

    writer.Close();
    writer.Blank();

    StateModel[] all = model.States.ToArray();
    bool hasHistory = all.Any(static s => s.History is not null);
    writer.Line("// Exits every active state, innermost first (UML 2.5.1 14.2.3.4.6). A final state of the top region has no exit.");
    writer.Line("private void ExitConfiguration()");
    writer.Open();
    if (hasHistory)
    {
      writer.Line($"{state} leaf = State;");
    }

    writer.Line("while (true)");
    writer.Open();
    writer.Line("switch (State)");
    writer.Open();
    foreach (StateModel s in all.Where(static s => !(s.IsFinal && s.Parent is null)))
    {
      writer.Line($"case {state}.{s.Name}:");
      writer.Indent();
      writer.Line($"Exit_{s.Name}({(s.History is null ? string.Empty : "leaf")});");
      writer.Line(s.Parent is null ? "return;" : "break;");
      writer.Outdent();
    }

    writer.Line("default:");
    writer.Indent();
    writer.Line("return;");
    writer.Outdent();
    writer.Close();
    writer.Close();
    writer.Close();
    writer.Blank();
  }

  private static void EmitSubmachineCatchFinally(Writer writer, bool isPump)
  {
    writer.Line("catch");
    writer.Open();
    writer.Line(isPump ? "AbortStep();" : "EventPool.Clear();");
    writer.Line("throw;");
    writer.Close();
    writer.Line("finally");
    writer.Open();
    writer.Line("IsInStep = false;");
    writer.Close();
  }

  // The containing side: a field per submachine state holds its submachine. Entering the state enters
  // the submachine; a signal reaches it first; an exit or completion it reports is queued on the
  // completion pool, so the bound transition fires in this step, after the step's own transition.
  private static void EmitSubmachineStates(Writer writer, MachineModel model, string state, string nameText)
  {
    StateModel[] submachineStates = model.States.Where(static s => s.IsSubmachineState).ToArray();
    if (submachineStates.Length == 0)
    {
      return;
    }

    writer.Line("// 060-009: the signal reaches an active submachine first (UML 2.5.1 14.2.3.4.7); true when it took it.");
    writer.Line($"private bool DispatchSubmachine({state} state, {SignalType} signal)");
    writer.Open();
    writer.Line("switch (state)");
    writer.Open();
    foreach (StateModel s in submachineStates)
    {
      writer.Line($"case {state}.{s.Name}:");
      writer.Indent();
      writer.Line($"return Settle{s.Name}Submachine({s.Name}Submachine.DispatchAsSubmachine(signal));");
      writer.Outdent();
    }

    writer.Line("default:");
    writer.Indent();
    writer.Line("return false;");
    writer.Outdent();
    writer.Close();
    writer.Close();
    writer.Blank();

    writer.Line($"private {SubmachineSlotType}[]? SubmachineSlots()");
    writer.Open();
    writer.Line($"global::System.Collections.Generic.List<{SubmachineSlotType}>? slots = null;");
    foreach (StateModel s in submachineStates)
    {
      writer.Line($"if ({s.Name}Submachine.IsSubmachine && IsActive({state}.{s.Name}))");
      writer.Open();
      writer.Line($"(slots ??= new()).Add(new {SubmachineSlotType}(\"{s.Name}\", {s.Name}Submachine.Configuration));");
      writer.Close();
      writer.Blank();
    }

    writer.Line("return slots?.ToArray();");
    writer.Close();
    writer.Blank();

    foreach (StateModel s in submachineStates)
    {
      SubmachineModel submachine = s.Submachine!;
      string resultType = $"{submachine.TypeName}.SubmachineResult";
      EntryReferenceModel[] references = submachine.Entries.ToArray();
      writer.Line($"// Enters the submachine of {s.Name}: through the entry point whose reference guard holds, else the");
      writer.Line("// unguarded reference, else by default entry (UML 2.5.1 14.2.3.4.7, 14.2.3.5).");
      writer.Line($"private void EnterSubmachine_{s.Name}()");
      writer.Open();
      List<int> guarded = [];
      int unguarded = -1;
      for (int i = 0; i < references.Length; i++)
      {
        if (references[i].Guard is ActivityModel guard)
        {
          guarded.Add(i);
          writer.Line($"bool enabled{i} = {CallTarget(guard, EntryGuardName(s, i))}(MachineContext);");
        }
        else
        {
          unguarded = i;
        }
      }

      if (guarded.Count > 1)
      {
        writer.Line($"if ({string.Join(" + ", guarded.Select(static i => $"(enabled{i} ? 1 : 0)"))} > 1)");
        writer.Open();
        writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}': in submachine state '{s.Name}', more than one entry reference guard holds. Guards of entry references must be mutually exclusive; Ramani fails fast instead of choosing arbitrarily (UML 2.5.1 14.2.3.9.4).\");");
        writer.Close();
        writer.Blank();
      }

      string fallback = unguarded >= 0
        ? $"{s.Name}Submachine.EnterVia_{references[unguarded].Name}(MachineContext)"
        : $"{s.Name}Submachine.EnterDefault(MachineContext)";
      string choice = fallback;
      for (int g = guarded.Count - 1; g >= 0; g--)
      {
        int i = guarded[g];
        choice = $"enabled{i} ? {s.Name}Submachine.EnterVia_{references[i].Name}(MachineContext) : {choice}";
      }

      writer.Line($"{resultType} result = {choice};");
      writer.Line($"Settle{s.Name}Submachine(result);");
      writer.Close();
      writer.Blank();

      writer.Line($"private bool Settle{s.Name}Submachine({resultType} result)");
      writer.Open();
      writer.Line("switch (result)");
      writer.Open();
      writer.Line($"case {resultType}.NotHandled:");
      writer.Indent();
      writer.Line("return false;");
      writer.Outdent();
      writer.Line($"case {resultType}.Handled:");
      writer.Indent();
      writer.Line("return true;");
      writer.Outdent();
      writer.Line("default:");
      writer.Indent();
      writer.Line($"{s.Name}SubmachineResult = result;");
      writer.Line($"CompletionPool.Enqueue({state}.{s.Name});");
      writer.Line("return true;");
      writer.Outdent();
      writer.Close();
      writer.Close();
      writer.Blank();

      bool hasCompletion = model.Transitions.Any(transition => transition.IsCompletion && transition.Source == s.Name);
      HashSet<string> bound = new(model.Transitions.Where(transition => transition.Source == s.Name && transition.IsViaExit).Select(static transition => transition.ViaExitPoint!), StringComparer.Ordinal);
      writer.Line($"// The submachine of {s.Name} left through an exit point: the transition bound to it (14.2.3.5). Or it");
      writer.Line("// completed: the submachine state's completion transitions (14.2.3.4.7, 14.2.3.8.3).");
      writer.Line($"private void Fire{s.Name}Submachine()");
      writer.Open();
      writer.Line($"{resultType} result = {s.Name}SubmachineResult;");
      writer.Line($"{s.Name}SubmachineResult = default;");
      writer.Line("switch (result)");
      writer.Open();
      foreach (string exitPoint in submachine.ExitPoints)
      {
        writer.Line($"case {resultType}.ExitedVia_{exitPoint}:");
        writer.Indent();
        if (bound.Contains(exitPoint))
        {
          writer.Line($"if (!Fire{s.Name}ExitVia_{exitPoint}())");
          writer.Open();
          writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}': the submachine of state '{s.Name}' left through exit point '{exitPoint}', but no transition bound to it with .ViaExit is enabled (UML 2.5.1 14.2.3.5).\");");
          writer.Close();
          writer.Blank();
          writer.Line("return;");
        }
        else
        {
          writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}': the submachine of state '{s.Name}' left through exit point '{exitPoint}', which has no .ViaExit binding, so the transition has nowhere to go (SM018).\");");
        }

        writer.Outdent();
      }

      writer.Line($"case {resultType}.Completed:");
      writer.Indent();
      if (hasCompletion)
      {
        writer.Line($"Fire{s.Name}Completion();");
      }

      writer.Line("return;");
      writer.Outdent();
      writer.Close();
      writer.Close();
      writer.Blank();
    }
  }

  private static string EntryGuardName(StateModel state, int index) =>
    $"{state.Name}EntryGuard{index.ToString(System.Globalization.CultureInfo.InvariantCulture)}";

  private static string ConflictException(string nameText, string where, string signal) =>
    $"new global::System.InvalidOperationException(\"Machine '{nameText}': in {where}, more than one transition on {signal} is enabled. " +
    "Guards of one source on one trigger must be mutually exclusive; Ramani fails fast instead of choosing arbitrarily " +
    "(UML 2.5.1 14.2.3.9.3, 14.2.3.9.4).\")";

  private static IEnumerable<IGrouping<(string Source, int TriggerId), TransitionModel>> Groups(TransitionModel[] transitions) =>
    transitions.GroupBy(static transition => (transition.Source, transition.TriggerId));

  // One unguarded transition that always fires is emitted inline in the dispatch switch; an external
  // one to a state is the phase-1 shape, unchanged from 060-002. A junction can be not enabled, so
  // it always goes through a Fire method.
  private static bool IsInline(TransitionModel[] rows) =>
    rows.Length == 1
    && rows[0].IsSignalRow
    && rows[0] is { Guard: null, IsElse: false }
    && rows[0].TargetKind != TransitionTargetKind.Junction;

  private static string JunctionIdentifier(MachineModel model, string name) =>
    model.Pseudostates.First(pseudostate => !pseudostate.IsChoice && pseudostate.Name == name).Identifier;

  private static string SignalStem(TriggerModel trigger) => trigger.ConstName.Substring(0, trigger.ConstName.Length - "SignalId".Length);

  private static string FireName(string source, TriggerModel trigger) => $"Fire{source}On{SignalStem(trigger)}";

  private static string MemberName(TransitionModel[] rows, int index, TriggerModel trigger, string role) =>
    $"{rows[index].Source}On{SignalStem(trigger)}{role}{(rows.Length > 1 ? index.ToString(System.Globalization.CultureInfo.InvariantCulture) : string.Empty)}";

  // The effect call of one row, or null when it has none. A completion effect takes the context only.
  private static string? EffectCall(TransitionModel[] rows, int i, TriggerModel? trigger, string signal) => rows[i].Effect switch
  {
    ActivityModel effect when trigger is null => $"{CallTarget(effect, CompletionMemberName(rows, i, "Effect"))}(MachineContext);",
    ActivityModel effect => $"{CallTarget(effect, MemberName(rows, i, trigger, "Effect"))}(MachineContext, {signal});",
    _ => null,
  };

  // 060-007: `<Source>Completion<Role>`, with the row index when the state has several completion
  // transitions. No "On", so it cannot clash with the members of a signal type named Completion.
  private static string CompletionMemberName(TransitionModel[] rows, int index, string role) =>
    $"{rows[index].Source}{(rows[index].ViaExitPoint is string exitPoint ? "ExitVia_" + exitPoint : "Completion")}{role}" +
    $"{(rows.Length > 1 ? index.ToString(System.Globalization.CultureInfo.InvariantCulture) : string.Empty)}";

  // 060-009: a `.ViaExit` group fires through Fire<Source>ExitVia_<point>, a completion group through Fire<Source>Completion.
  private static string CompletionFireName(TransitionModel row) =>
    row.ViaExitPoint is string exitPoint ? $"Fire{row.Source}ExitVia_{exitPoint}" : $"Fire{row.Source}Completion";

  private static string BranchGuardName(PseudostateModel pseudostate, int index) =>
    $"{pseudostate.Identifier}Branch{index.ToString(System.Globalization.CultureInfo.InvariantCulture)}Guard";

  private static void EmitSignalIds(Writer writer, TriggerModel[] triggers)
  {
    if (triggers.Length == 0)
    {
      writer.Line($"private static int SignalIdOf({SignalType} signal) => -1;");
      writer.Blank();
      writer.Line(NoNextSignalId);
      writer.Blank();
      return;
    }

    writer.Line($"private static int SignalIdOf({SignalType} signal) => signal switch");
    writer.Open();
    foreach (TriggerModel trigger in triggers.OrderByDescending(static t => t.Rank).ThenBy(static t => t.Id))
    {
      writer.Line($"{trigger.SignalTypeName} => {trigger.ConstName},");
    }

    writer.Line("_ => -1,");
    writer.Close(";");
    writer.Blank();

    TriggerModel[] related = triggers.Where(static t => t.FallbackIds.Length > 0).ToArray();
    if (related.Length == 0)
    {
      writer.Line(NoNextSignalId);
      writer.Blank();
      return;
    }

    writer.Line($"private static int NextSignalIdOf({SignalType} signal, int signalId) => signalId switch");
    writer.Open();
    foreach (TriggerModel trigger in related)
    {
      foreach (int fallbackId in trigger.FallbackIds)
      {
        TriggerModel fallback = triggers[fallbackId];
        writer.Line($"{trigger.ConstName} when signal is {fallback.SignalTypeName} => {fallback.ConstName},");
      }
    }

    writer.Line("_ => -1,");
    writer.Close(";");
    writer.Blank();
  }

  // 060-007: with invariants, Enter_ does nothing once a violation is pending (the rest of the
  // compound transition is not entered), and a state with invariants checks them before it becomes
  // active and before its entry behavior. A simple state with completion transitions queues its
  // completion event after the entry behavior (no doActivity yet, 14.2.3.8.3); a final state queues
  // the completion event of its composite parent when that parent has completion transitions (14.2.3.6).
  private static void EmitEnter(Writer writer, MachineModel model, StateModel s, string state)
  {
    writer.Line($"private void Enter_{s.Name}()");
    writer.Open();
    if (model.HasInvariants)
    {
      writer.Line("if (PendingViolation is not null)");
      writer.Open();
      writer.Line("return;");
      writer.Close();
      writer.Blank();
    }

    if (s.Invariants.Length > 0)
    {
      writer.Line($"if (FirstViolatedInvariantOf({state}.{s.Name}) is string violated)");
      writer.Open();
      writer.Line($"ViolatedState = {state}.{s.Name};");
      writer.Line($"PendingViolation = new global::TimeWarp.Ramani.InvariantViolated(\"{s.Name}\", violated);");
      writer.Line("IsViolationOnEntry = true;");
      writer.Line("return;");
      writer.Close();
      writer.Blank();
    }

    writer.Line($"State = {state}.{s.Name};");
    if (model.HasInvariants)
    {
      writer.Line("HasEnteredState = true;");
    }

    if (s.Entry is ActivityModel entry)
    {
      writer.Line($"{CallTarget(entry, $"{s.Name}EntryBehavior")}(MachineContext);");
    }

    if (s.DoActivity is not null)
    {
      // 060-008: the doActivity starts after the entry behavior (14.2.3.4.3).
      writer.Line($"Start{s.Name}Activity();");
    }

    if (s.IsSubmachineState)
    {
      // 060-009: the submachine is entered after the submachine state's entry behavior (14.2.3.4.7);
      // a submachine state completes when its submachine does, not on entry.
      writer.Line($"EnterSubmachine_{s.Name}();");
    }

    bool hasCompletion(string name) => model.Transitions.Any(transition => transition.IsCompletion && transition.Source == name);
    if (!s.IsFinal && !s.IsComposite && !s.IsSubmachineState && s.DoActivity is null && hasCompletion(s.Name))
    {
      writer.Line($"CompletionPool.Enqueue({state}.{s.Name});");
    }

    if (s.IsFinal && s.Parent is string parent && hasCompletion(parent))
    {
      if (model.States.First(other => other.Name == parent).DoActivity is not null)
      {
        // 060-008: a composite with a doActivity completes once its region is final and the activity is done.
        writer.Line($"if ({parent}IsDoDone)");
        writer.Open();
        writer.Line($"CompletionPool.Enqueue({state}.{parent});");
        writer.Close();
      }
      else
      {
        writer.Line($"CompletionPool.Enqueue({state}.{parent});");
      }
    }

    writer.Close();
    writer.Blank();
  }

  private static void EmitExit(Writer writer, MachineModel model, StateModel s, string state, MachineHierarchy? hierarchy)
  {
    writer.Line(s.History is null ? $"private void Exit_{s.Name}()" : $"private void Exit_{s.Name}({state} leaf)");
    writer.Open();
    if (s.DoActivity is not null)
    {
      // 060-008: an ongoing doActivity is aborted before the exit behavior (14.2.3.4.6).
      writer.Line($"Abort{s.Name}Activity();");
    }

    if (s.IsSubmachineState)
    {
      // 060-009: the submachine's active states are exited first, innermost first (14.2.3.4.6); after
      // an exit point they are already exited and this does nothing.
      writer.Line($"{s.Name}Submachine.ExitAsSubmachine();");
      writer.Line($"{s.Name}SubmachineResult = default;");
    }

    if (s.Exit is ActivityModel exit)
    {
      writer.Line($"{CallTarget(exit, $"{s.Name}ExitBehavior")}(MachineContext);");
    }

    if (s.History is HistoryModel history && hierarchy is not null)
    {
      if (history.IsDeep && model.HasInvariants)
      {
        // 060-007: after a violation on entry, leaf can be a composite whose region was never
        // entered; deep history keeps its last complete configuration then.
        writer.Line("if (!IsComposite(leaf))");
        writer.Open();
        writer.Line($"{s.Name}History = leaf;");
        writer.Close();
      }
      else if (history.IsDeep)
      {
        writer.Line($"{s.Name}History = leaf;");
      }
      else
      {
        writer.Line($"{s.Name}History = leaf switch");
        writer.Open();
        foreach (StateModel child in hierarchy.ChildrenOf(s.Name))
        {
          IEnumerable<string> below = hierarchy.States
            .Where(other => other.Name == child.Name || hierarchy.IsInside(other.Name, child.Name))
            .Select(other => $"{state}.{other.Name}");
          writer.Line($"{string.Join(" or ", below)} => {state}.{child.Name},");
        }

        writer.Line($"_ => {s.Name}History,");
        writer.Close(";");
      }
    }

    if (s.Parent is string parent)
    {
      writer.Line($"State = {state}.{parent};");
    }

    writer.Close();
    writer.Blank();
  }

  private static void EmitBehaviorMethod(Writer writer, ActivityModel? activity, string methodName, string[] parameterTypes, string returnType = "void")
  {
    if (activity is not { Form: ActivityForm.Lambda } lambda)
    {
      return;
    }

    string[] names = lambda.ParameterNames.ToArray();
    string parameters = string.Join(", ", parameterTypes.Select((type, i) => $"{type} {(i < names.Length ? names[i] : $"unused{i}")}"));
    string modifiers = lambda.IsAsync ? "private static async" : "private static";
    if (lambda.IsExpressionBody)
    {
      writer.Line($"{modifiers} {returnType} {methodName}({parameters}) => {lambda.Body};");
    }
    else
    {
      writer.Line($"{modifiers} {returnType} {methodName}({parameters})");
      writer.Block(lambda.Body!);
    }

    writer.Blank();
  }

  private static string CallTarget(ActivityModel activity, string generatedName) =>
    activity.Form == ActivityForm.MethodGroup ? activity.MethodName! : generatedName;

  // Text to place inside a "..." literal. FormatLiteral with quote: false leaves '"' unescaped, which broke
  // the generated code for a machine, region or pseudostate name with a quote in it (found by 063-001).
  private static string InLiteral(string text)
  {
    string quoted = SymbolDisplay.FormatLiteral(text, quote: true);
    return quoted.Substring(1, quoted.Length - 2);
  }

  private sealed class Writer
  {
    private readonly StringBuilder Text = new();
    private int Depth;

    public void Line(string line)
    {
      if (line.Length > 0)
      {
        Text.Append(' ', Depth * 2);
      }

      Text.Append(line).Append('\n');
    }

    public void Blank() => Text.Append('\n');

    public void Open()
    {
      Line("{");
      Depth++;
    }

    public void Close(string suffix = "")
    {
      TrimTrailingBlank();
      Depth--;
      Line("}" + suffix);
    }

    public void Indent() => Depth++;

    public void Outdent() => Depth--;

    // Copies a lambda's block body. Lines after the first are re-indented relative to the closing
    // brace, which carries the block's original indentation.
    public void Block(string block)
    {
      string[] lines = block.Replace("\r\n", "\n").Split('\n');
      string last = lines[lines.Length - 1];
      int baseIndent = last.Length - last.TrimStart().Length;
      Line(lines[0].Trim());
      for (int i = 1; i < lines.Length; i++)
      {
        string line = lines[i];
        int indent = line.Length - line.TrimStart().Length;
        Line(line.Substring(Math.Min(indent, baseIndent)).TrimEnd());
      }
    }

    public void TrimTrailingBlank()
    {
      while (Text.Length >= 2 && Text[Text.Length - 1] == '\n' && Text[Text.Length - 2] == '\n')
      {
        Text.Length--;
      }
    }

    public override string ToString() => Text.ToString();
  }
}
