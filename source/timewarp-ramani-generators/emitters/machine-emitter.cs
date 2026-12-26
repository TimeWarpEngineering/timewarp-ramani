#region Purpose
// Emits the generated half of the author's partial machine class: active state, event pool, dense
// signal ids, the (state, signal) dispatch switch, Enter_X/Exit_X sequences, Start/Restore/Send and
// the OnUnhandled hook.
#endregion
#region Design
// Emitted surface (one machine instance = one execution of the StateMachine, UML 2.5.1 14.2.3.1):
//   MachineName           const, the Machine.Named string (kept from then).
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
//                         Returns the MachineStep for that signal (the observer's instance). From a
//                         behavior it queues the signal and returns null; SendAsync, on a doActivity
//                         machine, completes with the step after the current one.
//   SignalsHandledIn(s)   the trigger types with a transition from s, so an OnUnhandled hook can
//                         build a "legal here" refusal like ganda's (example.md, discard vs refuse).
//   SignalsEffectiveIn(s) those types plus the transitions of every composite that contains s,
//                         innermost first. A flat machine delegates to SignalsHandledIn.
//   OnUnhandled           partial void hook, called when a dispatched signal enables no transition.
//                         The signal is discarded (14.2.3.9.1); the hook may log or throw to refuse.
//   SignalIgnored         event, raised after OnUnhandled with signal, configuration and
//                         context, once per ignored signal.
//   SignalRefused         event, raised when a `.Refuse<T>()` or `.RefuseOthers()` row refuses
//                         a signal, with the reason (also MachineStep.Reason, outcome Refused).
//   SignalsRefusedIn(s)   the `.Refuse<T>()` types of s; RefusesOthers(s) whether s has `.RefuseOthers()`.
//                         SignalsHandledIn stays transitions only, so the three answers stay apart.
//
// Context: the context object is bound once (Start/Restore) and passed to every behavior, matching
// UML's context Classifier object that owns the execution (14.2.3.1). Rejected: a context parameter
// on Send (each call could pass a different object, so one execution would not have one context).
// 060-004 revisits context ownership (snapshot record or mutable) for guards.
//
// Run-to-completion: a signal sent while a step runs (from an entry, exit or effect behavior) is
// queued and dispatched after the current step completes, never re-entrantly. A behavior that throws
// ends the step and propagates the exception. Configuration and history are restored. Context and
// external effects remain. Only sends from that step are dropped. Older sends run on the next
// drain unless the mailbox stops, in which case outstanding waiters fault.
// Not thread-safe without a doActivity; a machine with one sends every signal through its event
// pump (060-008, below).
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
// Orthogonal states: a machine with a state of two or more regions is emitted by
// machine-emitter.orthogonal.cs instead (one slot per region, per-region dispatch in one step); its
// Design holds the decisions. Every other machine keeps the code above, byte for byte.
// Naming follows tw-csharp in emitted code: PascalCase members, no underscore prefixes. Enter_X and
// Exit_X keep the underscore between verb and state because the task names them that way and it
// keeps them apart from author members named EnterX. The same holds for 060-009's EnterVia_<point>, ExitedVia_<point>,
// EnterSubmachine_<S> and Fire<S>ExitVia_<point>: the task names the result ExitedVia_<name>, and the
// point name is kept as written so it reads like the DSL. Every name is fully qualified with global::,
// except lambda bodies, which bind through the copied using directives.
//
// Partial files: each concern is emitted by its own machine-emitter.<concern>.cs, which
// holds that concern's Design: lifecycle (Start, Restore, Send), enter-exit, behaviors, dispatch, fire,
// pseudostates, hierarchy, pump, settle, deferral, invariants, activity, submachine-protocol,
// submachine-states, refusals and writer. "The code above" in this Design means the non-orthogonal path.
//
// Emit:
// The machine type (the innermost header) implements IRestorableMachine.
//
// EmitBody:
// A machine with a doActivity knows a step runs from its pump (MachineMailbox) instead.
//
// EmitConstants:
// MachineName, DefinitionHash, the dense signal ids and the per-state handled-signal arrays.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private const string SignalType = "global::TimeWarp.Ramani.ISignal";
  private const string RestorableType = "global::TimeWarp.Ramani.IRestorableMachine";
  private const string ConfigurationType = "global::TimeWarp.Ramani.MachineConfiguration";
  private const string OutcomeType = "global::TimeWarp.Ramani.MachineStepOutcome";
  private const string StepType = "global::TimeWarp.Ramani.MachineStep";
  private const string TaskType = "global::System.Threading.Tasks.Task";
  private const string CancellationTokenType = "global::System.Threading.CancellationToken";
  private const string MailboxType = "global::TimeWarp.Ramani.MachineMailbox";
  private const string NoNextSignalId = $"private static int NextSignalIdOf({SignalType} signal, int signalId) => -1;";

  public static string Emit(MachineModel machineModel, bool drawDiagrams)
  {
    Writer writer = new();
    writer.Line("// <auto-generated/>");
    writer.Line
    (
      machineModel.HasOrthogonalStates ? "// TimeWarp.Ramani.Generators: orthogonal machine dispatch."
      : machineModel.IsHierarchical ? "// TimeWarp.Ramani.Generators: hierarchical machine dispatch."
      : "// TimeWarp.Ramani.Generators: flat machine dispatch."
    );
    writer.Line($"// Machine: {machineModel.MachineName}; TState: {machineModel.StateTypeName}; TContext: {machineModel.ContextTypeName}");
    writer.Line("#nullable enable");
    writer.Blank();

    if (machineModel.CompilationUnitUsingsEquatableArray.Length > 0)
    {
      foreach (string directive in machineModel.CompilationUnitUsingsEquatableArray)
      {
        writer.Line(directive);
      }

      writer.Blank();
    }

    if (machineModel.Namespace is not null)
    {
      writer.Line($"namespace {machineModel.Namespace};");
      writer.Blank();
    }

    if (machineModel.NamespaceUsingsEquatableArray.Length > 0)
    {
      foreach (string directive in machineModel.NamespaceUsingsEquatableArray)
      {
        writer.Line(directive);
      }

      writer.Blank();
    }

    string[] headers = machineModel.TypeHeadersEquatableArray.ToArray();
    for (int i = 0; i < headers.Length; i++)
    {
      writer.Line(i == headers.Length - 1 ? $"{headers[i]} : {RestorableType}<{machineModel.ContextTypeName}>" : headers[i]);
      writer.Open();
    }

    if (drawDiagrams)
    {
      string title = SymbolDisplay.FormatLiteral(MermaidEmitter.PeleLabel(machineModel.MachineName), quote: true);
      writer.Line("/// <summary>The state diagram with labels taken from the machine source.</summary>");
      writer.Line($"public static global::TimeWarp.Ramani.Pele.StateDiagramDefinition Diagram {{ get; }} = new(MachineName, {title}, static db =>");
      writer.Line("[");
      foreach (string statement in new PeleSourceWriter(machineModel).Write())
      {
        writer.Line($"  {statement},");
      }

      writer.Line("]);");
      writer.Blank();
    }

    if (machineModel.HasOrthogonalStates)
    {
      EmitOrthogonalBody(writer, machineModel);
    }
    else
    {
      EmitBody(writer, machineModel);
    }

    for (int i = 0; i < machineModel.TypeHeadersEquatableArray.Length; i++)
    {
      writer.Close();
    }

    return writer.ToString();
  }

  private static void EmitBody(Writer writer, MachineModel machineModel)
  {
    StateModel[] states = machineModel.StatesEquatableArray.ToArray();
    TriggerModel[] triggers = machineModel.TriggersEquatableArray.ToArray();
    TransitionModel[] transitions = machineModel.TransitionsEquatableArray.ToArray();
    string state = machineModel.StateTypeName;
    string context = machineModel.ContextTypeName;
    string nameText = InLiteral(machineModel.MachineName);
    EmitConstants(writer, machineModel, states, triggers, transitions);

    MachineHierarchy? machineHierarchy = machineModel.IsHierarchical ? new MachineHierarchy(machineModel) : null;
    StateModel[] histories = states.Where(static stateModel => stateModel.HistoryModel is not null).ToArray();
    string waiter = machineModel.HasDoActivities ? $", global::System.Threading.Tasks.TaskCompletionSource<{StepType}>? Waiter = null" : string.Empty;
    writer.Line($"private readonly record struct PooledSignal({SignalType} Signal, bool ReturnsStep{waiter});");
    EmitEventPool(writer, machineModel);
    writer.Line($"private {context} MachineContext = default!;");
    if (!machineModel.HasDoActivities)
    {
      writer.Line("private bool IsInStep;");
    }

    EmitPumpFields(writer, machineModel, state);
    foreach (StateModel compositeStateModel in histories)
    {
      writer.Line($"private {state}? {compositeStateModel.Name}History;");
    }

    EmitSubmachineFields(writer, machineModel);

    writer.Blank();

    writer.Line(machineHierarchy is null ? "/// <summary>Gets the active state.</summary>" : "/// <summary>Gets the innermost active state; its ancestors are active too (UML 2.5.1 14.2.3.4.4).</summary>");
    writer.Line($"public {state} State {{ get; private set; }}");
    writer.Blank();
    writer.Line("/// <summary>Gets a value indicating whether Start or Restore has run.</summary>");
    writer.Line("public bool IsStarted { get; private set; }");
    writer.Blank();
    string[] finals = states.Where(static stateModel => stateModel.IsFinal && stateModel.Parent is null).Select(stateModel => $"{state}.{stateModel.Name}").ToArray();
    writer.Line("/// <summary>Gets a value indicating whether a final state of the top region is active, so the machine has completed (UML 2.5.1 14.2.3.6).</summary>");
    writer.Line(finals.Length == 0
      ? "public bool IsCompleted => false;"
      : $"public bool IsCompleted => IsStarted && State is {string.Join(" or ", finals)};");
    writer.Blank();
    if (machineModel.HasDeferrals)
    {
      writer.Line("/// <summary>Gets the deferred signals, oldest first (UML 2.5.1 14.2.3.4.4 Deferred Events).</summary>");
      writer.Line($"public global::System.Collections.Generic.IReadOnlyList<{SignalType}> Deferred => DeferredSnapshot();");
      writer.Blank();
    }

    EmitRestorableSurface(writer, context, machineHierarchy, histories.Length > 0, machineModel.HasSubmachineStates);
    EmitStart(writer, machineModel, context, machineHierarchy);
    EmitRestore(writer, machineModel, states, state, context, nameText);
    EmitRestoreSnapshot(writer, machineModel, states, state, context, nameText, machineHierarchy, histories);
    if (machineHierarchy is not null)
    {
      EmitHierarchyTables(writer, machineHierarchy, histories, state);
    }

    EmitPumpSend(writer, machineModel, state, nameText);
    if (machineModel.HasRunToCompletionPump)
    {
      EmitPump(writer, machineModel, state, nameText, machineHierarchy);
    }

    if (machineModel.HasSubmachineProtocol)
    {
      EmitSubmachineProtocol(writer, machineModel, state, context, nameText, machineHierarchy);
    }

    EmitSignalsHandledIn(writer, states, transitions, state);
    EmitSignalsEffectiveIn(writer, states, transitions, triggers, state);
    EmitRefusalSurface(writer, machineModel, state, machineHierarchy is not null);

    writer.Line("/// <summary>");
    writer.Line("/// Called when a dispatched signal enables no transition in the active state. The signal is");
    writer.Line("/// discarded (UML 2.5.1 14.2.3.9.1). Implement it to log the signal, or throw to refuse it.");
    writer.Line("/// </summary>");
    writer.Line("/// <param name=\"signal\">The discarded signal.</param>");
    string stateParameter = StateParameterName(state);
    writer.Line($"/// <param name=\"{stateParameter.TrimStart('@')}\">The active state.</param>");
    writer.Line($"partial void OnUnhandled({SignalType} signal, {state} {stateParameter});");
    writer.Blank();

    EmitDispatch(writer, machineModel, transitions, triggers, state, machineHierarchy);
    EmitSignalIds(writer, triggers);
    EmitFireMethods(writer, machineModel, transitions, triggers, state, nameText, machineHierarchy);
    EmitPseudostates(writer, machineModel, states, state, nameText, machineHierarchy);
    EmitSubmachineStates(writer, machineModel, state, nameText);

    foreach (StateModel stateModel in states)
    {
      EmitEnter(writer, machineModel, stateModel, state);
      if (!stateModel.IsFinal || stateModel.Parent is not null)
      {
        EmitExit(writer, machineModel, stateModel, state, machineHierarchy);
      }
    }

    if (machineHierarchy is not null)
    {
      EmitHierarchyEntries(writer, machineHierarchy, transitions, state, nameText);
    }

    EmitBehaviorMethods(writer, machineModel, states, transitions, triggers, context);
  }

  private static void EmitConstants(Writer writer, MachineModel machineModel, StateModel[] states, TriggerModel[] triggers, TransitionModel[] transitions)
  {
    string name = SymbolDisplay.FormatLiteral(machineModel.MachineName, quote: true);
    writer.Line("/// <summary>The name given to Machine.Named for this machine.</summary>");
    writer.Line($"public const string MachineName = {name};");
    writer.Blank();
    writer.Line("/// <summary>The lowercase hex SHA-256 of this machine's canonical definition (060-005). Restore refuses a snapshot taken under another.</summary>");
    writer.Line($"public const string DefinitionHash = \"{MachineDefinitionHash.Compute(machineModel)}\";");
    writer.Blank();
    writer.Line("/// <summary>This machine as a Mermaid stateDiagram-v2, built from the same model as this code (063-001; mapping in mermaid-emitter.cs).</summary>");
    writer.Line($"public const string Mermaid = {MermaidEmitter.Literal(machineModel)};");
    writer.Blank();

    foreach (TriggerModel triggerModel in triggers)
    {
      writer.Line($"private const int {triggerModel.ConstName} = {triggerModel.Id};");
    }

    if (triggers.Length > 0)
    {
      writer.Blank();
    }

    foreach (StateModel handledStateModel in states)
    {
      TriggerModel[] handledTriggers = transitions
        .Where(transitionModel => transitionModel.Source == handledStateModel.Name && transitionModel.IsSignalRow)
        .Select(transitionModel => triggers[transitionModel.TriggerId])
        .Distinct()
        .ToArray();
      if (handledTriggers.Length > 0)
      {
        string types = string.Join(", ", handledTriggers.Select(static triggerModel => $"typeof({triggerModel.SignalTypeName})"));
        writer.Line($"private static readonly global::System.Type[] {handledStateModel.Name}HandledSignals = new global::System.Type[] {{ {types} }};");
      }
    }

    if (states.Any(stateModel => transitions.Any(transitionModel => transitionModel.Source == stateModel.Name && transitionModel.IsSignalRow)))
    {
      writer.Blank();
    }
  }

  private static string Camel(string name) => char.ToLowerInvariant(name[0]) + name.Substring(1);

  private static string StateParameterName(string stateTypeName)
  {
    string shortName = stateTypeName.Substring(stateTypeName.LastIndexOfAny(['.', ':']) + 1);
    string parameterName = Camel(shortName);
    if (parameterName == "signal") return "stateSignal";
    return SyntaxFacts.GetKeywordKind(parameterName) == SyntaxKind.None ? parameterName : "@" + parameterName;
  }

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
    foreach (TriggerModel triggerModel in triggers.OrderByDescending(static triggerModel => triggerModel.Rank).ThenBy(static triggerModel => triggerModel.Id))
    {
      writer.Line($"{triggerModel.SignalTypeName} => {triggerModel.ConstName},");
    }

    writer.Line("_ => -1,");
    writer.Close(";");
    writer.Blank();

    TriggerModel[] related = triggers.Where(static triggerModel => triggerModel.FallbackIdsEquatableArray.Length > 0).ToArray();
    if (related.Length == 0)
    {
      writer.Line(NoNextSignalId);
      writer.Blank();
      return;
    }

    writer.Line($"private static int NextSignalIdOf({SignalType} signal, int signalId) => signalId switch");
    writer.Open();
    foreach (TriggerModel triggerModel in related)
    {
      foreach (int fallbackId in triggerModel.FallbackIdsEquatableArray)
      {
        TriggerModel fallbackTriggerModel = triggers[fallbackId];
        writer.Line($"{triggerModel.ConstName} when signal is {fallbackTriggerModel.SignalTypeName} => {fallbackTriggerModel.ConstName},");
      }
    }

    writer.Line("_ => -1,");
    writer.Close(";");
    writer.Blank();
  }

  private static void EmitEventPool(Writer writer, MachineModel machineModel)
  {
    writer.Line(machineModel.HasDeferrals
      ? "private readonly global::System.Collections.Generic.LinkedList<PooledSignal> EventPool = new();"
      : "private readonly global::System.Collections.Generic.Queue<PooledSignal> EventPool = new();");
  }
}
