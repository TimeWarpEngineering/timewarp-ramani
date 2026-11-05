#region Purpose
// Reads one `Machine.Named<TState, TContext>(name)...Build()` chain with the semantic model and
// builds the MachineModel (states with their parents, transitions, guards, choice and junction
// pseudostates, history pseudostates, triggers, behaviors, and 060-009's entry and exit points and
// submachine states), reporting what it cannot read.
#endregion
#region Design
// Pattern from Nuru's dsl-interpreter.cs: "execute" the DSL by dispatching each builder call to a
// model-building step, using the semantic model (not syntax shape) to decide what a call is, and
// fail fast on anything unrecognized. Ramani's chain is a single expression, so the interpreter
// does not track variables: it lists the invocations from `Named` out to `Build` and walks them in
// order with a cursor (machine, state, transition or pseudostate builder), mirroring the run-time
// builders in TimeWarp.Ramani (StateMachineBuilder, StateBuilder, TransitionBuilder,
// PseudostateBuilder, and later CompletionTransitionBuilder and ExitTransitionBuilder).
//
// A call is recognized only when it binds to a member of one of those four builder types.
// Extension methods on the builders, or anything else in the chain, are SM012 (fail fast, the
// parent draft rule: statements the interpreter does not recognize are errors).
//
// Arguments must be readable at compile time:
// - states: an enum member of TState (`TaskPhase.Backlog`), via IFieldSymbol.ConstantValue;
// - behaviors: a static method group or a non-capturing, non-async lambda (see ActivityModel);
// - guards (060-004): the same two forms, else SM013 (the draft's "guard not static or
//   non-capturing"): the generator copies a guard into a static method, so a guard that captures
//   or reads an instance could see state the machine does not own, and its purity could not be
//   reasoned about;
// - the machine name and pseudostate names: compile-time constants.
// Otherwise SM012. The run-time builder's own rules (duplicate state or pseudostate name, second
// Initial, undeclared target, missing or second target, second guard, second Entry/Exit/Effect,
// second Else on a pseudostate, a choice or junction with no incoming or outgoing transition)
// become SM023, so the author learns at compile time what Build() would throw at run time.
//
// SM005 (initial transition with a guard or trigger, 14.5.6.7 outgoing_from_initial): the builder
// gives the initial transition no When, Else or On, so such a chain does not compile. The
// interpreter still reads it, because the generator runs on code that does not compile yet, and
// reports SM005 with the UML rule instead of leaving the author with a bare CS1061. Every call after
// a call that does not bind at all is on an unknown receiver, so the interpreter stops there (one
// root-cause diagnostic, not one per later call).
//
// Capture check for lambdas: the generated behavior is a private static method of the machine
// class, so a lambda body may use only its own parameters and locals, static members, and types.
// A reference to an outer local or parameter, a local function, `this`/`base`, or an instance
// member through implicit `this` is a capture (SM012). `static` lambdas pass by construction.
//
// Composite states (060-006): `.State(id, s => ...)` (on the machine or a state builder) carries a
// configure lambda. The interpreter reads the lambda body as a chain rooted at the lambda's
// parameter (an expression body, or a block of expression statements, each such a chain) and walks
// it with the same Dispatch, after pushing the state cursor; the cursor is popped when the lambda's
// chain ends. So nesting is a stack of cursors, and every call still binds to one of the four
// builder types. A configure argument that is not such a lambda is SM012. Inside the lambda:
// - Initial, State, Final and History on the state builder declare the state's region;
// - `.Done()` on the lambda's state builder is SM023 (the run-time builder throws: the lambda
//   completes the state), and the walk stops, because the chain after it is on the machine builder;
// - a transition still open when the lambda's chain ends, or when a later `.On` starts another, is
//   SM023 (Build throws: it was never added).
// History on the machine builder does not bind (the top region has no history pseudostate). Like
// SM005, the interpreter names the UML rule for it: SM007. History on a state that ends up with no
// substates is SM007 too. The region rules Build enforces (composite initial targets a direct
// substate, history default inside the composite, GoToHistory to a composite with history,
// GoToLocal to a state inside its composite source) are SM023; a composite with no initial is SM004,
// reported by the validator.
// States are listed in declaration order (a composite before its substates), not completion order.
//
// Phase 4 (060-007): `.Defer<T>()` (a concrete signal type per state; a second one of a type is
// SM023), `.Invariant(condition, name)` (the condition read like a guard but reported as SM020; the
// name a constant, unique in the state, else SM023), `.OnViolation()` (a transition on
// InvariantViolated, IsViolation; an internal, local, choice or junction target is SM023) and
// `.OnCompletion()` (a transition with no trigger, TriggerId -1, read through the fifth builder type,
// CompletionTransitionBuilder). Like SM005, calls that do not bind name the UML rule: `.On<T>()` on a
// completion builder and a two-parameter completion guard are SM015, `.Invariant` after a
// machine-level Initial or Final or on a choice or junction builder is SM019. SM014 (a deferral that
// an always-enabled transition group of the same state on that type or a supertype makes dead) needs
// signal-type conversions, so it is reported here at the end of the chain.
//
// Phase 4 (060-008): `.Do(activity)` and `.Do<TResult>(activity, result)` (a second one in a state is
// SM023). The activity is read like a behavior, except that a lambda may be async (the only async
// behavior, StateBuilder Design); an async entry, exit, effect, guard or invariant stays an error.
// TResult comes from the bound method's type argument. `.OnFault<TException>()` and `.OnFault()` are
// transitions on DoActivityFaulted with the exception type (System.Exception for `.OnFault()`) and its
// inheritance depth; `.Else()` on one is SM023 (Build throws), and so is `.On<DoActivityFaulted>()` or
// `.On<DoActivityCompleted>()`, which would take the pump's own records as ordinary signals. SM024 (a
// fault row on a state where neither it nor a state inside it has a doActivity) is reported at the
// end of the chain, when every state is known.
//
// Phase 5 (060-009): `.EntryPoint(name, to)` and `.ExitPoint(name)` on the machine builder (constant
// names, letters, digits and underscores, distinct, else SM023; an entry target must be a declared state);
// `.Submachine<TMachine>(id, s => ...)` on the machine or a state builder, read like `.State(id, s => ...)`
// with the machine type (a concrete class, else SM012); on a submachine state `.ViaEntry(name)` /
// `.ViaEntry(name, when)` (a guard read like a completion guard; a second reference to one point or a
// second unguarded one is SM023) and `.ViaExit(name, x => ...)`, whose lambda is one transition read
// through the sixth builder type, ExitTransitionBuilder (TriggerId -2 - k per (state, exit point), so
// each exit point's bindings group alone); `.ExitVia(name)` on a transition or completion builder (a
// target of kind ExitPoint, which must be a declared exit point, else SM023). ViaEntry or ViaExit on a
// state that is not a submachine state, and a region, deferral, invariant, doActivity, fault or
// violation row on one, are SM023 (Build throws). Whether the names exist on the submachine (SM017,
// SM018) and recursion (SM021) need the other machine's chain: RamaniGenerator.Resolve checks them.
// A named argument inside a lambda (`ParkChild(ctx, blocked: true)`) is not a capture: it names the
// callee's parameter (fixed in 060-009; it was reported as SM012).
//
// Phase 5 (060-010): `.Region(name, r => ...)` on a state builder declares a named region, read
// through the seventh builder type, RegionBuilder (Initial, State with a configure lambda, Final). The
// region lambda is walked like a state lambda, with a region cursor beside the state cursor; each
// state declared in it records the region's index (StateModel.RegionIndex), and the owning state lists
// its regions (StateModel.Regions). The name must be a non-empty constant, unique among the state's
// regions, else SM012 or SM023. A state with named regions and also an implicit region (Initial, State
// or Final on its own builder), or with named regions and a history pseudostate, is SM023 (Build
// throws). The region rules (an initial per region that targets a direct substate of that region) are
// checked with the rest at the end of the chain; a region with no initial is SM004 (validator). SM011
// and SM026 need the whole model and are the validator's.
//
// Compatible triggers (14.2.3.9.2): BuildTriggers orders the listed signal types most specific
// first and gives each one its fallbacks (see TriggerModel). One state with transitions on two
// incomparable signal types that one signal can match (two interfaces, or an interface and an
// unsealed class) is SM003: the outcome would depend on arm order (review 060-002 M1).
#endregion

using Microsoft.CodeAnalysis.Text;

namespace TimeWarp.Ramani.Generators;

internal sealed class MachineInterpreter
{
  private const string RamaniNamespace = "TimeWarp.Ramani";
  private const string MachineBuilderName = "StateMachineBuilder";
  private const string StateBuilderName = "StateBuilder";
  private const string TransitionBuilderName = "TransitionBuilder";
  private const string PseudostateBuilderName = "PseudostateBuilder";
  private const string CompletionTransitionBuilderName = "CompletionTransitionBuilder";
  private const string ExitTransitionBuilderName = "ExitTransitionBuilder";
  private const string RegionBuilderName = "RegionBuilder";

  private readonly SemanticModel SemanticModel;
  private readonly CancellationToken CancellationToken;
  private readonly string MachineName;
  private readonly INamedTypeSymbol StateType;
  private readonly List<DiagnosticInfo> Diagnostics = [];
  private readonly List<(int Order, StateModel Model)> States = [];
  private readonly Dictionary<string, string> StateNamesByValue = new(StringComparer.Ordinal);
  private readonly List<PendingTransition> Transitions = [];
  private readonly List<ITypeSymbol> TriggerTypes = [];
  private readonly List<PseudostateModel> Pseudostates = [];
  private readonly HashSet<string> UnreadablePseudostates = new(StringComparer.Ordinal);
  private readonly Dictionary<(string State, int Region), LocationInfo?> RegionInitials = [];
  private readonly Dictionary<string, List<(ITypeSymbol Type, LocationInfo Location)>> DeferredTypesByState = new(StringComparer.Ordinal);
  private readonly List<ConnectionPointModel> ConnectionPoints = [];
  private readonly Dictionary<(string Source, string ExitPoint), int> ViaExitTriggerIds = [];

  private string? InitialState;
  private LocationInfo? InitialLocation;
  private PendingState? CurrentState;
  private PendingTransition? CurrentTransition;
  private PendingPseudostate? CurrentPseudostate;
  private PendingRegion? CurrentRegion;
  private string? PreviousCall;
  private bool IsStopped;
  private int NextOrder;

  private MachineInterpreter
  (
    SemanticModel semanticModel,
    CancellationToken cancellationToken,
    string machineName,
    INamedTypeSymbol stateType
  )
  {
    SemanticModel = semanticModel;
    CancellationToken = cancellationToken;
    MachineName = machineName;
    StateType = stateType;
  }

  public static InterpretedMachine Interpret
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax named,
    InvocationExpressionSyntax build,
    string machineName,
    INamedTypeSymbol stateType,
    CancellationToken cancellationToken
  )
  {
    MachineInterpreter interpreter = new(semanticModel, cancellationToken, machineName, stateType);
    return interpreter.Run(named, build);
  }

  private InterpretedMachine Run(InvocationExpressionSyntax named, InvocationExpressionSyntax build)
  {
    foreach (InvocationExpressionSyntax call in ChainBetween(named, build))
    {
      CancellationToken.ThrowIfCancellationRequested();
      Dispatch(call);
      if (IsStopped)
      {
        // The rest of the chain is unread, so whole-chain checks (targets, pseudostates) would only
        // report follow-on errors. The root-cause diagnostic is enough; nothing is emitted.
        return new InterpretedMachine(InitialState, default, default, default, default, Diagnostics.ToImmutableArray()) { ConnectionPoints = default };
      }
    }

    StateModel[] states = States.OrderBy(static state => state.Order).Select(static state => state.Model).ToArray();
    List<TransitionModel> transitions = [];
    HashSet<string> declared = new(states.Select(static state => state.Name), StringComparer.Ordinal);
    Dictionary<string, StateModel> byName = states.ToDictionary(static state => state.Name, StringComparer.Ordinal);
    if (InitialState is not null && !declared.Contains(InitialState))
    {
      IllFormed
      (
        InitialLocation!,
        $"the initial pseudostate targets '{InitialState}', which is not a declared state " +
        "(UML 2.5.1 14.5.11.8 transition_vertices)"
      );
    }
    else if (InitialState is not null && byName[InitialState].Parent is string initialParent)
    {
      IllFormed
      (
        InitialLocation!,
        $"the initial pseudostate targets '{InitialState}', which is a substate of '{initialParent}', not a state of the top region " +
        "(Ramani: the initial transition targets a direct substate of its own region, UML 2.5.1 14.2.3.4.5 default entry)"
      );
    }

    CheckRegions(byName);

    HashSet<string> entered = new(StringComparer.Ordinal);
    foreach (PendingTransition pending in Transitions)
    {
      if (pending.Target is null)
      {
        continue;
      }

      if (pending.TargetKind == TransitionTargetKind.ExitPoint && !ConnectionPoints.Any(point => !point.IsEntry && point.Name == pending.Target))
      {
        IllFormed
        (
          pending.TargetLocation!,
          $"the transition from '{pending.Source}' on {pending.TriggerName} targets exit point '{pending.Target}', which is not a declared " +
          "exit point; declare it with .ExitPoint(name) (UML 2.5.1 14.5.11.8 transition_vertices)"
        );
        continue;
      }

      if (pending.TargetKind is TransitionTargetKind.State or TransitionTargetKind.History && !declared.Contains(pending.Target))
      {
        IllFormed
        (
          pending.TargetLocation!,
          $"the transition from '{pending.Source}' on {pending.TriggerName} targets '{pending.Target}', " +
          "which is not a declared state (UML 2.5.1 14.5.11.8 transition_vertices)"
        );
        continue;
      }

      if (pending.TargetKind == TransitionTargetKind.History && byName[pending.Target].History is null)
      {
        IllFormed
        (
          pending.TargetLocation!,
          $"the transition from '{pending.Source}' on {pending.TriggerName} targets the history of '{pending.Target}', which is not " +
          "a composite state with a .History(...) pseudostate (UML 2.5.1 14.5.11.8 transition_vertices, 14.2.3.7)"
        );
        continue;
      }

      if (pending.IsLocal && !IsInside(byName, pending.Target, pending.Source))
      {
        IllFormed
        (
          pending.TargetLocation!,
          $"the local transition from '{pending.Source}' on {pending.TriggerName} targets '{pending.Target}', which is not a state " +
          $"inside '{pending.Source}' (UML 2.5.1 14.5.11.8 state_is_local: a local Transition has a composite source State and does not exit it)"
        );
        continue;
      }

      if (pending.TargetKind is TransitionTargetKind.Choice or TransitionTargetKind.Junction)
      {
        bool isChoice = pending.TargetKind == TransitionTargetKind.Choice;
        if (UnreadablePseudostates.Contains(pending.Target))
        {
          continue;
        }

        if (!Pseudostates.Any(pseudostate => pseudostate.Name == pending.Target && pseudostate.IsChoice == isChoice))
        {
          string kind = isChoice ? "choice" : "junction";
          IllFormed
          (
            pending.TargetLocation!,
            $"the transition from '{pending.Source}' on {pending.TriggerName} targets {kind} '{pending.Target}', " +
            $"which is not a declared {kind} (UML 2.5.1 14.5.11.8 transition_vertices)"
          );
          continue;
        }

        entered.Add(pending.Target);
      }

      transitions.Add
      (
        new TransitionModel
        (
          pending.Source,
          pending.Target,
          pending.TargetKind,
          pending.IsInternal,
          pending.TriggerId,
          pending.Guard,
          pending.IsElse,
          pending.Effect,
          pending.Location
        )
        {
          IsLocal = pending.IsLocal,
          IsCompletion = pending.IsCompletion,
          IsViolation = pending.IsViolation,
          FaultType = pending.FaultType?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
          FaultDepth = pending.FaultType is ITypeSymbol faultType ? FaultDepthOf(faultType) : 0,
          ViaExitPoint = pending.ViaExitPoint,
        }
      );
    }

    foreach (ConnectionPointModel point in ConnectionPoints)
    {
      if (point.Target is string target && !declared.Contains(target))
      {
        IllFormed
        (
          point.Location,
          $"entry point '{point.Name}' targets '{target}', which is not a declared state (UML 2.5.1 14.5.11.8 transition_vertices)"
        );
      }
    }

    CheckPseudostates(declared, entered);

    bool[,] mayShareSubtype = MayShareSubtype();
    ReportAmbiguousTriggers(transitions, mayShareSubtype);
    ReportDeadDeferrals(transitions);
    ReportUnraisedFaults(byName, transitions);
    return new InterpretedMachine
    (
      InitialState,
      new EquatableArray<StateModel>(states.ToImmutableArray()),
      new EquatableArray<TransitionModel>(transitions.ToImmutableArray()),
      new EquatableArray<PseudostateModel>(Pseudostates.ToImmutableArray()),
      new EquatableArray<TriggerModel>(BuildTriggers(mayShareSubtype)),
      Diagnostics.ToImmutableArray()
    )
    {
      ConnectionPoints = new EquatableArray<ConnectionPointModel>(ConnectionPoints.ToImmutableArray()),
    };
  }

  private static List<InvocationExpressionSyntax> ChainBetween(InvocationExpressionSyntax named, InvocationExpressionSyntax build)
  {
    List<InvocationExpressionSyntax> calls = [];
    ExpressionSyntax? receiver = MachineChainLocator.ReceiverOf(build);
    while (receiver is InvocationExpressionSyntax invocation && invocation != named)
    {
      calls.Add(invocation);
      receiver = MachineChainLocator.ReceiverOf(invocation);
    }

    calls.Reverse();
    return calls;
  }

  private void Dispatch(InvocationExpressionSyntax call)
  {
    LocationInfo location = CallLocation(call);
    string name = MethodName(call);
    string? previousCall = PreviousCall;
    PreviousCall = null;
    IMethodSymbol? resolved = ResolveCall(call);
    if (resolved is null && PlainMethodName(call) == "History" && ReceiverIsBuilder(call, MachineBuilderName))
    {
      Diagnostics.Add
      (
        DiagnosticInfo.Create
        (
          RamaniDiagnostics.HistoryOutsideComposite,
          location,
          MachineName,
          "the top region of the machine"
        )
      );
      IsStopped = true;
      return;
    }

    // 060-007: SM015 and SM019 name the UML rule for calls that do not bind, like SM005.
    if (resolved is null && PlainMethodName(call) == "On" && ReceiverIsBuilder(call, CompletionTransitionBuilderName))
    {
      Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.CompletionWithTrigger, location, MachineName, name));
      IsStopped = true;
      return;
    }

    if (resolved is null && PlainMethodName(call) == "Invariant" && InvariantHostOf(call, previousCall) is string host)
    {
      Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.InvariantOnPseudostateOrFinal, location, MachineName, host));
      IsStopped = true;
      return;
    }

    if (resolved is null && previousCall == $"{StateBuilderName}.Initial" && PlainMethodName(call) is "When" or "Else")
    {
      Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.InitialWithGuardOrTrigger, location, MachineName, "guard", name));
      IsStopped = true;
      return;
    }

    if (resolved is null && previousCall == $"{MachineBuilderName}.Initial" && PlainMethodName(call) is "When" or "Else" or "On")
    {
      bool isTrigger = PlainMethodName(call) == "On";
      Diagnostics.Add
      (
        DiagnosticInfo.Create
        (
          RamaniDiagnostics.InitialWithGuardOrTrigger,
          location,
          MachineName,
          isTrigger ? "trigger" : "guard",
          name
        )
      );
      IsStopped = true;
      return;
    }

    if (resolved is not IMethodSymbol method
      || method.ReducedFrom is not null
      || method.IsExtensionMethod
      || method.ContainingType?.ContainingNamespace?.ToDisplayString() != RamaniNamespace)
    {
      Unreadable
      (
        location,
        $"'{name}' is not a Ramani builder call. The generator reads only Initial, State, Final, History, Choice, Junction, " +
        "Entry, Exit, Do, Defer, Invariant, On, OnCompletion, OnViolation, OnFault, When, Else, Internal, GoTo, GoToLocal, GoToHistory, " +
        "GoToChoice, GoToJunction, Effect, Done, Submachine, EntryPoint, ExitPoint, ViaEntry, ViaExit, ExitVia and Region in a Machine.Named(...)...Build() chain."
      );
      IsStopped = resolved is null;
      return;
    }

    PreviousCall = $"{method.ContainingType.Name}.{method.Name}";
    if (method.ContainingType.Name == StateBuilderName && CurrentState is { SubmachineType: not null } submachineState && RejectedOnSubmachine(method.Name) is string rejected)
    {
      IllFormed(location, $"submachine state '{submachineState.Name}' cannot declare {rejected} (Build throws)");
      return;
    }

    switch (method.ContainingType.Name, method.Name)
    {
      case (MachineBuilderName, "Submachine"):
        DispatchLambdaState(call, location, parent: null, method.TypeArguments[0]);
        break;
      case (StateBuilderName, "Submachine"):
        DispatchLambdaState(call, location, CurrentState, method.TypeArguments[0]);
        break;
      case (MachineBuilderName, "EntryPoint"):
        DispatchConnectionPoint(call, location, isEntry: true);
        break;
      case (MachineBuilderName, "ExitPoint"):
        DispatchConnectionPoint(call, location, isEntry: false);
        break;
      case (StateBuilderName, "ViaEntry"):
        DispatchViaEntry(call, location);
        break;
      case (StateBuilderName, "ViaExit"):
        DispatchViaExit(call, location);
        break;
      case (TransitionBuilderName, "ExitVia"):
      case (CompletionTransitionBuilderName, "ExitVia"):
        DispatchGoToPseudostate(call, location, TransitionTargetKind.ExitPoint);
        break;
      case (ExitTransitionBuilderName, "GoTo"):
        DispatchGoTo(call, location);
        break;
      case (ExitTransitionBuilderName, "GoToHistory"):
        DispatchGoToHistory(call, location);
        break;
      case (ExitTransitionBuilderName, "When"):
        DispatchWhen(call, location);
        break;
      case (ExitTransitionBuilderName, "Else"):
        DispatchElse(location);
        break;
      case (ExitTransitionBuilderName, "Effect"):
        DispatchEffect(call, location);
        break;
      case (MachineBuilderName, "Initial"):
        DispatchInitial(call, location);
        break;
      case (MachineBuilderName, "State") when method.Parameters.Length == 2:
        DispatchLambdaState(call, location, parent: null);
        break;
      case (MachineBuilderName, "State"):
        DispatchState(call, location);
        break;
      case (StateBuilderName, "State"):
        DispatchLambdaState(call, location, CurrentState);
        break;
      case (StateBuilderName, "Initial"):
        DispatchRegionInitial(call, location);
        break;
      case (StateBuilderName, "Region"):
        DispatchNamedRegion(call, location);
        break;
      case (RegionBuilderName, "Initial"):
        DispatchNamedRegionInitial(call, location);
        break;
      case (RegionBuilderName, "State"):
        DispatchLambdaState(call, location, CurrentState, regionIndex: CurrentRegion?.Index ?? 0, region: CurrentRegion);
        break;
      case (RegionBuilderName, "Final"):
        DispatchNamedRegionFinal(call, location);
        break;
      case (StateBuilderName, "Final"):
        DispatchRegionFinal(call, location);
        break;
      case (StateBuilderName, "History"):
        DispatchHistory(call, location);
        break;
      case (MachineBuilderName, "Final"):
        DispatchFinal(call, location);
        break;
      case (MachineBuilderName, "Choice"):
        DispatchPseudostate(call, location, isChoice: true);
        break;
      case (MachineBuilderName, "Junction"):
        DispatchPseudostate(call, location, isChoice: false);
        break;
      case (PseudostateBuilderName, "When"):
        DispatchBranch(call, location, isElse: false);
        break;
      case (PseudostateBuilderName, "Else"):
        DispatchBranch(call, location, isElse: true);
        break;
      case (PseudostateBuilderName, "Done"):
        DispatchPseudostateDone();
        break;
      case (StateBuilderName, "Entry"):
        DispatchEntryOrExit(call, location, isEntry: true);
        break;
      case (StateBuilderName, "Exit"):
        DispatchEntryOrExit(call, location, isEntry: false);
        break;
      case (StateBuilderName, "On"):
        DispatchOn(method, location);
        break;
      case (StateBuilderName, "OnViolation"):
        DispatchOnViolation(method, location);
        break;
      case (StateBuilderName, "OnCompletion"):
        DispatchOnCompletion(location);
        break;
      case (StateBuilderName, "Do"):
        DispatchDo(call, method, location);
        break;
      case (StateBuilderName, "OnFault"):
        DispatchOnFault(method, location);
        break;
      case (StateBuilderName, "Defer"):
        DispatchDefer(method, location);
        break;
      case (StateBuilderName, "Invariant"):
        DispatchInvariant(call, location);
        break;
      case (CompletionTransitionBuilderName, "GoTo"):
        DispatchGoTo(call, location);
        break;
      case (CompletionTransitionBuilderName, "GoToLocal"):
        DispatchGoTo(call, location, isLocal: true);
        break;
      case (CompletionTransitionBuilderName, "GoToHistory"):
        DispatchGoToHistory(call, location);
        break;
      case (CompletionTransitionBuilderName, "When"):
        DispatchWhen(call, location);
        break;
      case (CompletionTransitionBuilderName, "Else"):
        DispatchElse(location);
        break;
      case (CompletionTransitionBuilderName, "Effect"):
        DispatchEffect(call, location);
        break;
      case (CompletionTransitionBuilderName, "Done"):
        DispatchTransitionDone(location);
        break;
      case (StateBuilderName, "Done") when CurrentState is { IsConfiguredByLambda: true }:
        IllFormed
        (
          location,
          $"state '{CurrentState.Name}' is configured by a lambda and is completed when the lambda returns; remove .Done() " +
          "(Build throws: the state would be added a second time, at the machine level)"
        );
        IsStopped = true;
        break;
      case (StateBuilderName, "Done"):
        DispatchStateDone();
        break;
      case (TransitionBuilderName, "GoTo"):
        DispatchGoTo(call, location);
        break;
      case (TransitionBuilderName, "GoToLocal"):
        DispatchGoTo(call, location, isLocal: true);
        break;
      case (TransitionBuilderName, "GoToHistory"):
        DispatchGoToHistory(call, location);
        break;
      case (TransitionBuilderName, "Internal"):
        DispatchInternal(location);
        break;
      case (TransitionBuilderName, "GoToChoice"):
        DispatchGoToPseudostate(call, location, TransitionTargetKind.Choice);
        break;
      case (TransitionBuilderName, "GoToJunction"):
        DispatchGoToPseudostate(call, location, TransitionTargetKind.Junction);
        break;
      case (TransitionBuilderName, "When"):
        DispatchWhen(call, location);
        break;
      case (TransitionBuilderName, "Else"):
        DispatchElse(location);
        break;
      case (TransitionBuilderName, "Effect"):
        DispatchEffect(call, location);
        break;
      case (TransitionBuilderName, "Done"):
        DispatchTransitionDone(location);
        break;
      default:
        Unreadable(location, $"'{method.ContainingType.Name}.{method.Name}' is not part of the Ramani surface this generator reads");
        break;
    }
  }

  // A behavior lambda may use members this generator emits (`log.Machine.Send(...)`), which do not
  // exist yet while the generator runs. The lambda then fails to bind and the builder call has no
  // Symbol, only candidates. Builder methods are overloaded only by arity (`State(id)` and
  // `State(id, configure)`, 060-006), so the one candidate that takes the call's argument count is it.
  private IMethodSymbol? ResolveCall(InvocationExpressionSyntax call)
  {
    SymbolInfo info = SemanticModel.GetSymbolInfo(call, CancellationToken);
    if (info.Symbol is IMethodSymbol method)
    {
      return method;
    }

    int count = call.ArgumentList.Arguments.Count;
    IMethodSymbol[] candidates = info.CandidateSymbols
      .OfType<IMethodSymbol>()
      .Where(candidate => candidate.Parameters.Count(static parameter => !parameter.IsOptional) <= count && count <= candidate.Parameters.Length)
      .ToArray();
    return candidates.Length == 1 ? candidates[0] : null;
  }

  // The receiver of an unbound call has a type when the chain before it binds.
  private bool ReceiverIsBuilder(InvocationExpressionSyntax call, string builderName) =>
    MachineChainLocator.ReceiverOf(call) is ExpressionSyntax receiver
    && SemanticModel.GetTypeInfo(receiver, CancellationToken).Type is INamedTypeSymbol type
    && type.Name == builderName
    && type.ContainingNamespace?.ToDisplayString() == RamaniNamespace;

  private void DispatchInitial(InvocationExpressionSyntax call, LocationInfo location)
  {
    if (ReadState(call) is not (string name, _))
    {
      return;
    }

    if (InitialState is not null)
    {
      IllFormed
      (
        location,
        $"the region already has an initial pseudostate targeting '{InitialState}' " +
        "(UML 2.5.1 14.5.8.6 initial_vertex: at most one initial Vertex)"
      );
      return;
    }

    InitialState = name;
    InitialLocation = location;
  }

  private void DispatchState(InvocationExpressionSyntax call, LocationInfo location)
  {
    (string Name, string Value)? state = ReadState(call);
    CurrentState = state is (string name, string value) ? new PendingState(name, value, location) : PendingState.Unreadable(location);
    CurrentState.Order = NextOrder++;
  }

  // 060-006: `.State(id, s => ...)`. Reads the id, pushes the state cursor, walks the lambda's chain,
  // pops the cursor and completes the state, as the run-time builder does when the lambda returns.
  private void DispatchLambdaState
  (
    InvocationExpressionSyntax call,
    LocationInfo location,
    PendingState? parent,
    ITypeSymbol? submachine = null,
    int regionIndex = 0,
    PendingRegion? region = null
  )
  {
    SeparatedSyntaxList<ArgumentSyntax> arguments = call.ArgumentList.Arguments;
    if (arguments.Count != 2)
    {
      Unreadable(location, $"'{MethodName(call)}' needs a state and a configure lambda");
      IsStopped = true;
      return;
    }

    (string Name, string Value)? id = ReadStateExpression(arguments[0].Expression);
    PendingState state = id is (string name, string value) ? new PendingState(name, value, location) : PendingState.Unreadable(location);
    state.Order = NextOrder++;
    state.IsConfiguredByLambda = true;
    state.Parent = parent?.Name;
    state.RegionIndex = regionIndex;
    state.IsUnderUnreadable = parent is { Name: null } || parent is { IsUnderUnreadable: true } || region is { Name: null };
    if (submachine is not null)
    {
      // 060-009: `.Submachine<TMachine>(id, ...)`. The machine type must be a concrete class.
      if (submachine is ITypeParameterSymbol or IErrorTypeSymbol || submachine.TypeKind != TypeKind.Class)
      {
        Unreadable(location, $"the submachine type '{submachine.ToDisplayString()}' of Submachine<TMachine>() must be a generated machine class");
        state.IsUnderUnreadable = true;
      }

      state.SubmachineType = submachine.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }

    if (region is not null)
    {
      region.SubstateCount++;
    }
    else if (parent is not null)
    {
      parent.SubstateCount++;
    }

    if (ConfigureChain(arguments[1].Expression) is not List<InvocationExpressionSyntax> calls)
    {
      IsStopped = true;
      return;
    }

    PendingState? savedState = CurrentState;
    PendingTransition? savedTransition = CurrentTransition;
    PendingPseudostate? savedPseudostate = CurrentPseudostate;
    PendingRegion? savedRegion = CurrentRegion;
    string? savedPrevious = PreviousCall;
    CurrentState = state;
    CurrentTransition = null;
    CurrentPseudostate = null;
    CurrentRegion = null;
    PreviousCall = null;
    foreach (InvocationExpressionSyntax inner in calls)
    {
      CancellationToken.ThrowIfCancellationRequested();
      Dispatch(inner);
      if (IsStopped)
      {
        return;
      }
    }

    ReportOpenTransition();
    CurrentState = savedState;
    CurrentTransition = savedTransition;
    CurrentPseudostate = savedPseudostate;
    CurrentRegion = savedRegion;
    PreviousCall = savedPrevious;
    CompleteState(state);
  }

  // 060-010: `.Region(name, r => ...)`. Reads the name, adds the region to the state, and walks the
  // lambda's chain with the region cursor set; RegionBuilder calls declare the region's vertices.
  private void DispatchNamedRegion(InvocationExpressionSyntax call, LocationInfo location)
  {
    PendingState state = CurrentState ?? PendingState.Unreadable(location);
    SeparatedSyntaxList<ArgumentSyntax> arguments = call.ArgumentList.Arguments;
    if (arguments.Count != 2)
    {
      Unreadable(location, "'Region' needs a region name and a configure lambda");
      IsStopped = true;
      return;
    }

    string? name = ReadConstantName(arguments[0].Expression, "the region name");
    if (name is not null && state.Regions.Any(region => region.Name == name))
    {
      IllFormed
      (
        location,
        $"state '{state.Name}' declares region '{name}' twice " +
        "(UML 2.5.1 7.8.10 members_distinguishable: all the members of a Namespace are distinguishable)"
      );
    }

    PendingRegion pending = new(name, state.Regions.Count, location);
    state.Regions.Add(pending);
    if (ConfigureChain(arguments[1].Expression) is not List<InvocationExpressionSyntax> calls)
    {
      IsStopped = true;
      return;
    }

    PendingRegion? savedRegion = CurrentRegion;
    string? savedPrevious = PreviousCall;
    CurrentRegion = pending;
    PreviousCall = null;
    foreach (InvocationExpressionSyntax inner in calls)
    {
      CancellationToken.ThrowIfCancellationRequested();
      Dispatch(inner);
      if (IsStopped)
      {
        return;
      }
    }

    CurrentRegion = savedRegion;
    PreviousCall = savedPrevious;
  }

  private void DispatchNamedRegionInitial(InvocationExpressionSyntax call, LocationInfo location)
  {
    if (CurrentRegion is not PendingRegion region || ReadState(call) is not (string name, _))
    {
      return;
    }

    if (region.Initial is not null)
    {
      IllFormed
      (
        location,
        $"region '{region.Name}' of state '{CurrentState?.Name}' already has an initial pseudostate targeting '{region.Initial}' " +
        "(UML 2.5.1 14.5.8.6 initial_vertex: at most one initial Vertex)"
      );
      return;
    }

    region.Initial = name;
    region.InitialLocation = location;
  }

  private void DispatchNamedRegionFinal(InvocationExpressionSyntax call, LocationInfo location)
  {
    PendingState parent = CurrentState ?? PendingState.Unreadable(location);
    PendingRegion region = CurrentRegion ?? new PendingRegion(null, 0, location);
    region.SubstateCount++;
    if (ReadState(call) is (string name, string value) && parent.Name is not null && !parent.IsUnderUnreadable && region.Name is not null)
    {
      AddState(new StateModel(name, value, IsFinal: true, Entry: null, Exit: null, location) { Parent = parent.Name, RegionIndex = region.Index }, NextOrder++);
    }
  }

  // The calls of a configure lambda: an expression body, or a block of expression statements, each
  // a chain of member calls rooted at the lambda's single parameter. Otherwise SM012 and null.
  private List<InvocationExpressionSyntax>? ConfigureChain(ExpressionSyntax argument)
  {
    string? parameter = argument switch
    {
      SimpleLambdaExpressionSyntax simple => simple.Parameter.Identifier.ValueText,
      ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters.Count: 1 } parenthesized => parenthesized.ParameterList.Parameters[0].Identifier.ValueText,
      _ => null,
    };
    LambdaExpressionSyntax? lambda = argument as LambdaExpressionSyntax;
    List<ExpressionSyntax> chains = [];
    if (lambda?.ExpressionBody is ExpressionSyntax body)
    {
      chains.Add(body);
    }
    else if (lambda?.Block is BlockSyntax block && block.Statements.All(static statement => statement is ExpressionStatementSyntax))
    {
      chains.AddRange(block.Statements.Cast<ExpressionStatementSyntax>().Select(static statement => statement.Expression));
    }

    if (parameter is null || lambda is null || chains.Count == 0 && lambda.Block is not { Statements.Count: 0 })
    {
      Unreadable
      (
        LocationInfo.From(argument),
        "the configure argument must be a lambda with one parameter whose body is a chain of builder calls on that parameter, " +
        "for example s => s.Initial(...).State(...)"
      );
      return null;
    }

    List<InvocationExpressionSyntax> calls = [];
    foreach (ExpressionSyntax chain in chains)
    {
      List<InvocationExpressionSyntax> part = [];
      ExpressionSyntax? receiver = Unwrap(chain);
      while (receiver is InvocationExpressionSyntax invocation)
      {
        part.Add(invocation);
        receiver = MachineChainLocator.ReceiverOf(invocation);
      }

      if (receiver is not IdentifierNameSyntax root || root.Identifier.ValueText != parameter)
      {
        Unreadable
        (
          LocationInfo.From(chain),
          $"'{chain}' is not a chain of builder calls on the lambda parameter '{parameter}'; the generator reads only " +
          $"{parameter}.Initial(...).State(...)... in a configure lambda"
        );
        return null;
      }

      part.Reverse();
      calls.AddRange(part);
    }

    return calls;

    static ExpressionSyntax? Unwrap(ExpressionSyntax? expression)
    {
      while (true)
      {
        switch (expression)
        {
          case ParenthesizedExpressionSyntax parenthesized:
            expression = parenthesized.Expression;
            break;
          case PostfixUnaryExpressionSyntax postfix when postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression):
            expression = postfix.Operand;
            break;
          default:
            return expression;
        }
      }
    }
  }

  private void DispatchRegionInitial(InvocationExpressionSyntax call, LocationInfo location)
  {
    PendingState state = CurrentState ?? PendingState.Unreadable(location);
    if (ReadState(call) is not (string name, _))
    {
      return;
    }

    if (state.Initial is not null)
    {
      IllFormed
      (
        location,
        $"the region of state '{state.Name}' already has an initial pseudostate targeting '{state.Initial}' " +
        "(UML 2.5.1 14.5.8.6 initial_vertex: at most one initial Vertex)"
      );
      return;
    }

    state.Initial = name;
    state.InitialLocation = location;
  }

  private void DispatchRegionFinal(InvocationExpressionSyntax call, LocationInfo location)
  {
    PendingState parent = CurrentState ?? PendingState.Unreadable(location);
    parent.SubstateCount++;
    if (ReadState(call) is (string name, string value) && parent.Name is not null && !parent.IsUnderUnreadable)
    {
      AddState(new StateModel(name, value, IsFinal: true, Entry: null, Exit: null, location) { Parent = parent.Name }, NextOrder++);
    }
  }

  private void DispatchHistory(InvocationExpressionSyntax call, LocationInfo location)
  {
    PendingState state = CurrentState ?? PendingState.Unreadable(location);
    SeparatedSyntaxList<ArgumentSyntax> arguments = call.ArgumentList.Arguments;
    bool? isDeep = arguments.Count is 1 or 2 ? ReadHistoryKind(arguments[0].Expression) : null;
    if (arguments.Count is not (1 or 2))
    {
      Unreadable(location, "'History' needs a HistoryKind and an optional default state");
    }

    string? @default = null;
    bool readable = isDeep is not null;
    if (arguments.Count == 2 && !IsNullLiteral(arguments[1].Expression))
    {
      @default = ReadStateExpression(arguments[1].Expression)?.Name;
      readable &= @default is not null;
    }

    if (state.History is not null || state.HasUnreadableHistory)
    {
      IllFormed
      (
        location,
        $"the region of state '{state.Name}' already has a history pseudostate (Ramani allows one per Region; " +
        "UML 2.5.1 14.5.8.6 allows at most one of each kind)"
      );
      return;
    }

    if (!readable)
    {
      state.HasUnreadableHistory = true;
      return;
    }

    state.History = new HistoryModel(isDeep!.Value, @default, location);
  }

  private bool? ReadHistoryKind(ExpressionSyntax argument)
  {
    if (SemanticModel.GetSymbolInfo(argument, CancellationToken).Symbol is IFieldSymbol { HasConstantValue: true, ContainingType: { Name: "HistoryKind" } type } field
      && type.ContainingNamespace?.ToDisplayString() == RamaniNamespace)
    {
      return field.Name == "Deep";
    }

    Unreadable(LocationInfo.From(argument), $"the history kind '{argument}' must be HistoryKind.Shallow or HistoryKind.Deep");
    return null;
  }

  private static bool IsNullLiteral(ExpressionSyntax expression) =>
    expression is LiteralExpressionSyntax literal && literal.IsKind(SyntaxKind.NullLiteralExpression)
    || expression is DefaultExpressionSyntax
    || expression is LiteralExpressionSyntax defaultLiteral && defaultLiteral.IsKind(SyntaxKind.DefaultLiteralExpression);

  // 060-009: region verbs on a submachine state break 14.5.9.8 submachine_or_regions; deferral,
  // invariants and a doActivity on one are outside 060-009's scope. Build throws for each (SM023).
  private static string? RejectedOnSubmachine(string method) => method switch
  {
    "State" or "Submachine" => "a substate (UML 2.5.1 14.5.9.8 submachine_or_regions)",
    "Initial" => "an initial pseudostate (UML 2.5.1 14.5.9.8 submachine_or_regions)",
    "Final" => "a final substate (UML 2.5.1 14.5.9.8 submachine_or_regions)",
    "History" => "a history pseudostate (UML 2.5.1 14.5.9.8 submachine_or_regions)",
    "Region" => "a region (UML 2.5.1 14.5.9.8 submachine_or_regions)",
    "Do" => "a doActivity (not supported on a submachine state, 060-009 scope)",
    "OnFault" => "a fault transition (not supported on a submachine state, 060-009 scope)",
    "OnViolation" => "a violation transition (not supported on a submachine state, 060-009 scope)",
    "Defer" => "a deferrable trigger (not supported on a submachine state, 060-009 scope)",
    "Invariant" => "a state invariant (not supported on a submachine state, 060-009 scope)",
    _ => null,
  };

  // 060-009: `.EntryPoint(name, to)` and `.ExitPoint(name)` on the machine builder.
  private void DispatchConnectionPoint(InvocationExpressionSyntax call, LocationInfo location, bool isEntry)
  {
    SeparatedSyntaxList<ArgumentSyntax> arguments = call.ArgumentList.Arguments;
    int expected = isEntry ? 2 : 1;
    if (arguments.Count != expected)
    {
      Unreadable(location, isEntry ? "'EntryPoint' needs a name and a target state" : "'ExitPoint' needs a name");
      return;
    }

    string? name = ReadConstantName(arguments[0].Expression, "connection point name");
    string? target = isEntry ? ReadStateExpression(arguments[1].Expression)?.Name : null;
    if (name is null || isEntry && target is null)
    {
      return;
    }

    if (!IsConnectionPointName(name))
    {
      IllFormed
      (
        location,
        $"the connection point name '{name}' must start with a letter and hold only letters, digits and underscores; it names the " +
        "generated EnterVia_ and ExitedVia_ members (Build throws)"
      );
      return;
    }

    if (ConnectionPoints.Any(existing => existing.Name == name))
    {
      IllFormed
      (
        location,
        $"the connection point '{name}' is declared twice (UML 2.5.1 7.8.10 members_distinguishable: all the members of a Namespace are distinguishable)"
      );
      return;
    }

    ConnectionPoints.Add(new ConnectionPointModel(name, target, location));
  }

  private static bool IsConnectionPointName(string name) =>
    name.Length > 0 && char.IsLetter(name[0]) && name.All(static c => char.IsLetterOrDigit(c) || c == '_');

  // 060-009: `.ViaEntry(name)` or `.ViaEntry(name, when)` on a submachine state.
  private void DispatchViaEntry(InvocationExpressionSyntax call, LocationInfo location)
  {
    PendingState state = CurrentState ?? PendingState.Unreadable(location);
    SeparatedSyntaxList<ArgumentSyntax> arguments = call.ArgumentList.Arguments;
    if (arguments.Count is not (1 or 2))
    {
      Unreadable(location, "'ViaEntry' needs an entry point name and an optional guard");
      return;
    }

    string? name = ReadConstantName(arguments[0].Expression, "entry point name");
    ActivityModel? guard = arguments.Count == 2 ? ReadActivity(arguments[1].Expression, ActivityRole.Guard) : null;
    if (name is null || arguments.Count == 2 && guard is null)
    {
      return;
    }

    if (state.SubmachineType is null)
    {
      IllFormed
      (
        location,
        $"state '{state.Name}' is not a submachine state; only submachine States can have connection point references " +
        "(UML 2.5.1 14.5.9.8 submachine_states, Build throws)"
      );
      return;
    }

    if (state.Entries.Any(existing => existing.Name == name))
    {
      IllFormed(location, $"submachine state '{state.Name}' already references entry point '{name}' (UML 2.5.1 7.8.10 members_distinguishable)");
      return;
    }

    if (guard is null && state.Entries.FirstOrDefault(static existing => existing.Guard is null) is EntryReferenceModel unguarded)
    {
      IllFormed
      (
        location,
        $"submachine state '{state.Name}' already has the unguarded entry reference '{unguarded.Name}', which '{name}' would overlap; " +
        "guard one of them (Ramani fails fast instead of choosing arbitrarily, UML 2.5.1 14.2.3.9.4; Build throws)"
      );
      return;
    }

    state.Entries.Add(new EntryReferenceModel(name, guard, location));
  }

  // 060-009: `.ViaExit(name, x => x.When(..).GoTo(..).Effect(..))` on a submachine state. The lambda's
  // chain is one transition (ExitTransitionBuilder), completed when the lambda returns.
  private void DispatchViaExit(InvocationExpressionSyntax call, LocationInfo location)
  {
    ReportOpenTransition();
    PendingState state = CurrentState ?? PendingState.Unreadable(location);
    SeparatedSyntaxList<ArgumentSyntax> arguments = call.ArgumentList.Arguments;
    if (arguments.Count != 2)
    {
      Unreadable(location, "'ViaExit' needs an exit point name and a lambda that configures the transition");
      return;
    }

    string? name = ReadConstantName(arguments[0].Expression, "exit point name");
    if (ConfigureChain(arguments[1].Expression) is not List<InvocationExpressionSyntax> calls)
    {
      IsStopped = true;
      return;
    }

    if (state.SubmachineType is null && state.Name is not null)
    {
      IllFormed
      (
        location,
        $"state '{state.Name}' is not a submachine state; only submachine States can have connection point references " +
        "(UML 2.5.1 14.5.9.8 submachine_states, Build throws)"
      );
      return;
    }

    if (name is null)
    {
      return;
    }

    string source = state.Name ?? string.Empty;
    if (!ViaExitTriggerIds.TryGetValue((source, name), out int triggerId))
    {
      triggerId = -2 - ViaExitTriggerIds.Count;
      ViaExitTriggerIds.Add((source, name), triggerId);
    }

    PendingTransition transition = new(source, signalType: null, triggerId, location)
    {
      IsReadable = state.Name is not null,
      ViaExitPoint = name,
    };
    string? savedPrevious = PreviousCall;
    CurrentTransition = transition;
    PreviousCall = null;
    foreach (InvocationExpressionSyntax inner in calls)
    {
      CancellationToken.ThrowIfCancellationRequested();
      Dispatch(inner);
      if (IsStopped)
      {
        return;
      }
    }

    PreviousCall = savedPrevious;
    if (CurrentTransition == transition)
    {
      DispatchTransitionDone(location);
    }

    CurrentTransition = null;
  }

  private string? ReadConstantName(ExpressionSyntax argument, string what)
  {
    if (SemanticModel.GetConstantValue(argument, CancellationToken) is { HasValue: true, Value: string name } && name.Length > 0)
    {
      return name;
    }

    Unreadable(LocationInfo.From(argument), $"the {what} '{argument}' must be a non-empty compile-time constant string");
    return null;
  }

  private void DispatchFinal(InvocationExpressionSyntax call, LocationInfo location)
  {
    if (ReadState(call) is (string name, string value))
    {
      AddState(new StateModel(name, value, IsFinal: true, Entry: null, Exit: null, location), NextOrder++);
    }
  }

  private void DispatchEntryOrExit(InvocationExpressionSyntax call, LocationInfo location, bool isEntry)
  {
    PendingState state = CurrentState ?? PendingState.Unreadable(location);
    ActivityModel? behavior = ReadBehavior(call);
    string kind = isEntry ? "entry" : "exit";
    if ((isEntry ? state.HasEntry : state.HasExit) && state.Name is not null)
    {
      IllFormed(location, $"state '{state.Name}' already has an {kind} behavior (UML 2.5.1 Figure 14.1 {kind} 0..1)");
    }

    if (isEntry)
    {
      state.HasEntry = true;
      state.Entry = behavior;
    }
    else
    {
      state.HasExit = true;
      state.Exit = behavior;
    }
  }

  // SM023 for a transition still open when the lambda's chain ends, or when a later `.On` in the same
  // configure block starts another: Build throws, because the open one was never added.
  private void ReportOpenTransition()
  {
    if (CurrentTransition is not PendingTransition open)
    {
      return;
    }

    CurrentTransition = null;
    IllFormed
    (
      open.Location,
      $"the transition on {open.TriggerName} in state '{open.Source}' is not completed with .Done(); " +
      "Build throws, because a transition without it is not part of the machine"
    );
  }

  private void DispatchOn(IMethodSymbol method, LocationInfo location)
  {
    ReportOpenTransition();
    ITypeSymbol signalType = method.TypeArguments[0];
    PendingState state = CurrentState ?? PendingState.Unreadable(location);
    if (signalType is ITypeParameterSymbol or IErrorTypeSymbol)
    {
      Unreadable(location, $"the signal type '{signalType.ToDisplayString()}' of On<TSignal>() must be a concrete type");
      CurrentTransition = new PendingTransition(state.Name ?? string.Empty, signalType, -1, location) { IsReadable = false };
      return;
    }

    if (signalType.ContainingNamespace?.ToDisplayString() == RamaniNamespace && signalType.Name is "DoActivityFaulted" or "DoActivityCompleted")
    {
      IllFormed
      (
        location,
        $"state '{state.Name}' declares .On<{signalType.Name}>(); the pump's own records are not signals a transition takes. " +
        "Use .OnFault<TException>() for a doActivity that throws and .OnCompletion() for one that completes (Build throws)"
      );
      CurrentTransition = new PendingTransition(state.Name ?? string.Empty, signalType, -1, location) { IsReadable = false };
      return;
    }

    int triggerId = TriggerTypes.FindIndex(existing => SymbolEqualityComparer.Default.Equals(existing, signalType));
    if (triggerId < 0)
    {
      triggerId = TriggerTypes.Count;
      TriggerTypes.Add(signalType);
    }

    CurrentTransition = new PendingTransition(state.Name ?? string.Empty, signalType, triggerId, location)
    {
      IsReadable = state.Name is not null,
    };
  }

  // 060-008: `.OnFault<TException>()` / `.OnFault()` is a transition on DoActivityFaulted, raised by the
  // pump, with the exception type as a filter in front of the guard.
  private void DispatchOnFault(IMethodSymbol method, LocationInfo location)
  {
    ReportOpenTransition();
    PendingState state = CurrentState ?? PendingState.Unreadable(location);
    ITypeSymbol signalType = ((INamedTypeSymbol)method.ReturnType).TypeArguments[2];
    ITypeSymbol? faultType = method.TypeArguments.Length == 1
      ? method.TypeArguments[0]
      : SemanticModel.Compilation.GetTypeByMetadataName("System.Exception");
    if (faultType is null or ITypeParameterSymbol or IErrorTypeSymbol)
    {
      Unreadable(location, $"the exception type of OnFault<TException>() must be a concrete type");
      CurrentTransition = new PendingTransition(state.Name ?? string.Empty, signalType, -1, location) { IsReadable = false };
      return;
    }

    int triggerId = TriggerTypes.FindIndex(existing => SymbolEqualityComparer.Default.Equals(existing, signalType));
    if (triggerId < 0)
    {
      triggerId = TriggerTypes.Count;
      TriggerTypes.Add(signalType);
    }

    CurrentTransition = new PendingTransition(state.Name ?? string.Empty, signalType, triggerId, location)
    {
      IsReadable = state.Name is not null,
      FaultType = faultType,
    };
  }

  // 060-008: `.Do(activity)` or `.Do<TResult>(activity, result)`. A second one in a state is SM023.
  private void DispatchDo(InvocationExpressionSyntax call, IMethodSymbol method, LocationInfo location)
  {
    PendingState state = CurrentState ?? PendingState.Unreadable(location);
    SeparatedSyntaxList<ArgumentSyntax> arguments = call.ArgumentList.Arguments;
    bool hasResult = method.TypeArguments.Length == 1;
    if (arguments.Count != (hasResult ? 2 : 1))
    {
      Unreadable(location, hasResult ? "'Do<TResult>' needs an activity and a result behavior" : "'Do' needs exactly one argument");
      return;
    }

    ActivityModel? activity = ReadActivity(arguments[0].Expression, ActivityRole.DoActivity);
    ActivityModel? result = hasResult ? ReadActivity(arguments[1].Expression, ActivityRole.Behavior) : null;
    string? resultType = null;
    if (hasResult)
    {
      ITypeSymbol type = method.TypeArguments[0];
      if (type is ITypeParameterSymbol or IErrorTypeSymbol)
      {
        Unreadable(location, $"the result type '{type.ToDisplayString()}' of Do<TResult>() must be a concrete type");
        return;
      }

      resultType = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier | SymbolDisplayMiscellaneousOptions.UseSpecialTypes));
    }

    if (state.HasDoActivity && state.Name is not null)
    {
      IllFormed(location, $"state '{state.Name}' already has a doActivity (UML 2.5.1 Figure 14.1 doActivity 0..1)");
      return;
    }

    state.HasDoActivity = true;
    if (activity is not null && (!hasResult || result is not null))
    {
      state.DoActivity = new DoActivityModel(activity, resultType, result, location);
    }
  }

  // SM024 (060-008): a fault row on a state where no doActivity can fault: neither the state nor any
  // state inside it has `.Do(...)`.
  private void ReportUnraisedFaults(Dictionary<string, StateModel> byName, List<TransitionModel> transitions)
  {
    HashSet<string> reported = new(StringComparer.Ordinal);
    foreach (TransitionModel transition in transitions.Where(static transition => transition.IsFault))
    {
      bool canFault = byName.Values.Any
      (
        state => state.DoActivity is not null && (state.Name == transition.Source || IsInside(byName, state.Name, transition.Source))
      );
      if (!canFault && reported.Add(transition.Source))
      {
        Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.FaultNeverRaised, transition.Location, MachineName, transition.Source));
      }
    }
  }

  // Inheritance distance from System.Exception: the deeper of two matching fault types is more specific.
  private static int FaultDepthOf(ITypeSymbol type)
  {
    int depth = 0;
    for (INamedTypeSymbol? current = type.BaseType; current is not null && current.SpecialType != SpecialType.System_Object; current = current.BaseType)
    {
      depth++;
    }

    return depth;
  }

  // 060-007: `.OnViolation()` is a transition on InvariantViolated, raised by the machine itself.
  private void DispatchOnViolation(IMethodSymbol method, LocationInfo location)
  {
    ReportOpenTransition();
    PendingState state = CurrentState ?? PendingState.Unreadable(location);
    ITypeSymbol signalType = ((INamedTypeSymbol)method.ReturnType).TypeArguments[2];
    int triggerId = TriggerTypes.FindIndex(existing => SymbolEqualityComparer.Default.Equals(existing, signalType));
    if (triggerId < 0)
    {
      triggerId = TriggerTypes.Count;
      TriggerTypes.Add(signalType);
    }

    CurrentTransition = new PendingTransition(state.Name ?? string.Empty, signalType, triggerId, location)
    {
      IsReadable = state.Name is not null,
      IsViolation = true,
    };
  }

  // 060-007: `.OnCompletion()` starts a completion transition: no trigger (TriggerId -1).
  private void DispatchOnCompletion(LocationInfo location)
  {
    ReportOpenTransition();
    PendingState state = CurrentState ?? PendingState.Unreadable(location);
    CurrentTransition = new PendingTransition(state.Name ?? string.Empty, signalType: null, triggerId: -1, location)
    {
      IsReadable = state.Name is not null,
      IsCompletion = true,
    };
  }

  // 060-007: `.Defer<TSignal>()`. A second deferral of one type in a state is SM023 (Build throws).
  private void DispatchDefer(IMethodSymbol method, LocationInfo location)
  {
    PendingState state = CurrentState ?? PendingState.Unreadable(location);
    ITypeSymbol signalType = method.TypeArguments[0];
    if (signalType is ITypeParameterSymbol or IErrorTypeSymbol)
    {
      Unreadable(location, $"the signal type '{signalType.ToDisplayString()}' of Defer<TSignal>() must be a concrete type");
      return;
    }

    if (state.Deferred.Any(deferred => SymbolEqualityComparer.Default.Equals(deferred.Type, signalType)))
    {
      IllFormed(location, $"state '{state.Name}' already defers {signalType.Name} (UML 2.5.1 14.5.9 deferrableTrigger: each trigger is listed once)");
      return;
    }

    state.Deferred.Add((signalType, location));
  }

  // 060-007: `.Invariant(condition, name)`. The condition is read like a guard (SM020 otherwise) and
  // the name is a compile-time constant; a second invariant with one name in a state is SM023.
  private void DispatchInvariant(InvocationExpressionSyntax call, LocationInfo location)
  {
    PendingState state = CurrentState ?? PendingState.Unreadable(location);
    SeparatedSyntaxList<ArgumentSyntax> arguments = call.ArgumentList.Arguments;
    if (arguments.Count != 2)
    {
      Unreadable(location, "'Invariant' needs a condition and a name");
      return;
    }

    ActivityModel? condition = ReadActivity(arguments[0].Expression, ActivityRole.Invariant);
    string? name = SemanticModel.GetConstantValue(arguments[1].Expression, CancellationToken) is { HasValue: true, Value: string text } && text.Length > 0
      ? text
      : null;
    if (name is null)
    {
      Unreadable(LocationInfo.From(arguments[1].Expression), $"the invariant name '{arguments[1].Expression}' must be a non-empty compile-time constant string");
      return;
    }

    if (state.Invariants.Any(existing => existing.Name == name))
    {
      IllFormed(location, $"state '{state.Name}' already has an invariant named '{name}' (invariant names are unique in a state, so a violation names one)");
      return;
    }

    if (condition is not null)
    {
      state.Invariants.Add(new InvariantModel(name, condition, location));
    }
  }

  // SM019: `.Invariant` after a machine-level Initial or Final, or on a choice or junction builder,
  // does not bind. Returns what the invariant was attached to, or null for any other unbound call.
  private string? InvariantHostOf(InvocationExpressionSyntax call, string? previousCall)
  {
    if (ReceiverIsBuilder(call, PseudostateBuilderName))
    {
      return "a choice or junction pseudostate";
    }

    return previousCall switch
    {
      $"{MachineBuilderName}.Initial" => "the initial pseudostate",
      $"{MachineBuilderName}.Final" => "a final state",
      _ => null,
    };
  }

  // SM014 (060-007): a deferral that can never take effect. Dispatch fires an enabled transition of a
  // state before it consults the state's deferral (StateBuilder Design), so a state that defers D and
  // has a transition group on D, or on a type D converts to, that is always enabled (an unguarded row
  // or an Else row) never defers D. An Else into a junction counts too: a junction is emitted only when
  // it is exhaustive (an else branch or a constant-true branch, else SM006), so its Select always
  // succeeds. Guarded rows only: the deferral is the fallback when every guard is false, which is legal
  // (14.2.3.4.4 override option).
  private void ReportDeadDeferrals(List<TransitionModel> transitions)
  {
    Compilation compilation = SemanticModel.Compilation;
    foreach (KeyValuePair<string, List<(ITypeSymbol Type, LocationInfo Location)>> entry in DeferredTypesByState)
    {
      foreach ((ITypeSymbol deferred, LocationInfo location) in entry.Value)
      {
        TransitionModel? always = transitions.FirstOrDefault
        (
          transition => transition.Source == entry.Key
            && transition.IsSignalRow
            && (transition.IsUnguarded || transition.IsElse)
            && (SymbolEqualityComparer.Default.Equals(TriggerTypes[transition.TriggerId], deferred)
              || IsSignalCompatible(compilation, deferred, TriggerTypes[transition.TriggerId]))
        );
        if (always is not null)
        {
          string handled = TriggerTypes[always.TriggerId].Name;
          string how = always.IsElse ? "an Else transition" : "an unguarded transition";
          Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.DeadDeferral, location, MachineName, entry.Key, deferred.Name, how, handled));
        }
      }
    }
  }

  private void DispatchGoTo(InvocationExpressionSyntax call, LocationInfo location, bool isLocal = false)
  {
    if (CurrentTransition is not PendingTransition transition)
    {
      return;
    }

    (string Name, string Value)? target = ReadState(call);
    if (IsSecondTarget(transition, location))
    {
      return;
    }

    transition.HasTarget = true;
    transition.Target = target?.Name;
    transition.TargetLocation = location;
    transition.IsLocal = isLocal;
    transition.IsReadable &= target is not null;
  }

  private void DispatchGoToHistory(InvocationExpressionSyntax call, LocationInfo location)
  {
    if (CurrentTransition is not PendingTransition transition)
    {
      return;
    }

    (string Name, string Value)? target = ReadState(call);
    if (IsSecondTarget(transition, location))
    {
      return;
    }

    transition.HasTarget = true;
    transition.Target = target?.Name;
    transition.TargetKind = TransitionTargetKind.History;
    transition.TargetLocation = location;
    transition.IsReadable &= target is not null;
  }

  private void DispatchInternal(LocationInfo location)
  {
    if (CurrentTransition is not PendingTransition transition || IsSecondTarget(transition, location))
    {
      return;
    }

    transition.HasTarget = true;
    transition.IsInternal = true;
    transition.Target = transition.Source;
    transition.TargetLocation = location;
  }

  private void DispatchGoToPseudostate(InvocationExpressionSyntax call, LocationInfo location, TransitionTargetKind kind)
  {
    if (CurrentTransition is not PendingTransition transition)
    {
      return;
    }

    string? name = ReadName(call);
    if (IsSecondTarget(transition, location))
    {
      return;
    }

    transition.HasTarget = true;
    transition.Target = name;
    transition.TargetKind = kind;
    transition.TargetLocation = location;
    transition.IsReadable &= name is not null;
  }

  private bool IsSecondTarget(PendingTransition transition, LocationInfo location)
  {
    if (!transition.HasTarget)
    {
      return false;
    }

    string existing = transition.IsInternal ? "is internal" : $"already targets '{transition.Target}'";
    IllFormed
    (
      location,
      $"the transition on {transition.TriggerName} {existing} " +
      "(UML 2.5.1 14.2.3.8: a Transition has a single target Vertex)"
    );
    return true;
  }

  private void DispatchWhen(InvocationExpressionSyntax call, LocationInfo location)
  {
    if (CurrentTransition is not PendingTransition transition)
    {
      return;
    }

    ExpressionSyntax? guardArgument = ReadSingleArgument(call);
    if (transition.IsCompletion && guardArgument is ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters.Count: > 1 })
    {
      Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.CompletionWithTrigger, location, MachineName, $"When({guardArgument})"));
      IsStopped = true;
      return;
    }

    ActivityModel? guard = guardArgument is ExpressionSyntax argument ? ReadActivity(argument, ActivityRole.Guard) : null;
    if (IsSecondGuard(transition, location))
    {
      return;
    }

    transition.HasGuard = true;
    transition.Guard = guard;
    transition.IsReadable &= guard is not null;
  }

  private void DispatchElse(LocationInfo location)
  {
    if (CurrentTransition is not PendingTransition transition || IsSecondGuard(transition, location))
    {
      return;
    }

    transition.HasGuard = true;
    transition.IsElse = true;
  }

  private bool IsSecondGuard(PendingTransition transition, LocationInfo location)
  {
    if (!transition.HasGuard)
    {
      return false;
    }

    IllFormed(location, $"the transition on {transition.TriggerName} already has a guard (UML 2.5.1 Figure 14.1 guard 0..1)");
    return true;
  }

  private void DispatchEffect(InvocationExpressionSyntax call, LocationInfo location)
  {
    if (CurrentTransition is not PendingTransition transition)
    {
      return;
    }

    ActivityModel? effect = ReadBehavior(call);
    if (transition.HasEffect)
    {
      IllFormed
      (
        location,
        $"the transition on {transition.TriggerName} already has an effect (UML 2.5.1 Figure 14.1 effect 0..1)"
      );
      return;
    }

    transition.HasEffect = true;
    transition.Effect = effect;
  }

  private void DispatchTransitionDone(LocationInfo location)
  {
    if (CurrentTransition is not PendingTransition transition)
    {
      return;
    }

    CurrentTransition = null;
    if (!transition.HasTarget)
    {
      IllFormed
      (
        location,
        $"the transition on {transition.TriggerName} has no target; call .GoTo(state), .GoToLocal(state), .GoToHistory(state), " +
        ".Internal(), .GoToChoice(name) or .GoToJunction(name) (UML 2.5.1 14.2.3.8: a Transition terminates on a single target Vertex)"
      );
      return;
    }

    if (transition.IsViolation && (transition.IsInternal || transition.IsLocal || transition.TargetKind is TransitionTargetKind.Choice or TransitionTargetKind.Junction))
    {
      IllFormed
      (
        location,
        $"the violation transition of state '{transition.Source}' must leave it with .GoTo(state) or .GoToHistory(state); internal, local, " +
        "choice and junction targets are not supported, because the state may not have been entered (Build throws)"
      );
      return;
    }

    if (transition.FaultType is not null && transition.IsElse)
    {
      IllFormed
      (
        location,
        $"the fault transition of state '{transition.Source}' on {transition.FaultType.Name} uses .Else(); declare the fallback " +
        "as a less specific .OnFault<TException>() or .OnFault() instead (Build throws)"
      );
      return;
    }

    if (transition.IsReadable)
    {
      CurrentState?.Transitions.Add(transition);
    }
  }

  private void DispatchStateDone()
  {
    if (CurrentState is not PendingState state)
    {
      return;
    }

    CurrentState = null;
    CompleteState(state);
  }

  private void CompleteState(PendingState state)
  {
    if (state.Name is null || state.Value is null || state.IsUnderUnreadable)
    {
      return;
    }

    bool hasNamedRegions = state.Regions.Count > 0;
    if (hasNamedRegions && (state.SubstateCount > 0 || state.Initial is not null))
    {
      IllFormed
      (
        state.Location,
        $"state '{state.Name}' declares named regions and also substates or an initial pseudostate of its own; declare every " +
        "substate inside a .Region(name, r => ...) (Build throws)"
      );
    }

    if (hasNamedRegions && state.History is HistoryModel regionHistory)
    {
      IllFormed
      (
        regionHistory.Location,
        $"state '{state.Name}' declares named regions and a history pseudostate; a history Pseudostate belongs to one Region " +
        "(UML 2.5.1 14.5.8.6), and a named region has none yet (Build throws)"
      );
    }

    bool isComposite = state.SubstateCount > 0 || hasNamedRegions;
    if (!isComposite && state.History is HistoryModel history)
    {
      Diagnostics.Add
      (
        DiagnosticInfo.Create(RamaniDiagnostics.HistoryOutsideComposite, history.Location, MachineName, $"state '{state.Name}', which has no substates")
      );
    }

    if (!isComposite && state.Initial is not null)
    {
      IllFormed
      (
        state.InitialLocation!,
        $"state '{state.Name}' declares an initial pseudostate targeting '{state.Initial}' but has no substates " +
        "(UML 2.5.1 14.2.3.4.5 default entry)"
      );
    }

    StateModel model = new(state.Name, state.Value, IsFinal: false, state.Entry, state.Exit, state.Location)
    {
      Parent = state.Parent,
      IsComposite = isComposite,
      InitialSubstate = hasNamedRegions ? (state.Regions.Count == 1 ? state.Regions[0].Initial : null) : isComposite ? state.Initial : null,
      History = isComposite && !hasNamedRegions ? state.History : null,
      RegionIndex = state.RegionIndex,
      Regions = new EquatableArray<RegionModel>(state.Regions.Select(static region => new RegionModel(region.Name ?? string.Empty, region.Initial, region.Location)).ToImmutableArray()),
      Deferred = new EquatableArray<string>(state.Deferred.Select(static deferred => deferred.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)).ToImmutableArray()),
      Invariants = new EquatableArray<InvariantModel>(state.Invariants.ToImmutableArray()),
      DoActivity = state.DoActivity,
      Submachine = state.SubmachineType is string submachineType
        ? new SubmachineModel(submachineType, new EquatableArray<EntryReferenceModel>(state.Entries.ToImmutableArray()), state.Location)
        : null,
    };
    DeferredTypesByState[state.Name] = state.Deferred;
    if (AddState(model, state.Order))
    {
      Transitions.AddRange(state.Transitions);
    }

    if (hasNamedRegions)
    {
      foreach (PendingRegion region in state.Regions)
      {
        RegionInitials[(state.Name, region.Index)] = region.InitialLocation;
      }
    }
    else if (isComposite)
    {
      RegionInitials[(state.Name, 0)] = state.InitialLocation;
    }
  }

  // 060-006: region rules that need every state: the composite's initial targets a direct substate,
  // the history default is inside the composite.
  private void CheckRegions(Dictionary<string, StateModel> byName)
  {
    foreach (StateModel state in byName.Values.Where(static state => state.IsComposite))
    {
      string?[] initials = state.RegionInitials();
      for (int index = 0; index < initials.Length; index++)
      {
        if (initials[index] is not string initial || !RegionInitials.TryGetValue((state.Name, index), out LocationInfo? found) || found is not LocationInfo initialLocation)
        {
          continue;
        }

        string owner = state.Regions.Length > 0 ? $"region '{state.RegionName(index)}' of '{state.Name}'" : $"'{state.Name}'";
        if (!byName.TryGetValue(initial, out StateModel? target))
        {
          IllFormed
          (
            initialLocation,
            $"the initial pseudostate of {owner} targets '{initial}', which is not a declared state (UML 2.5.1 14.5.11.8 transition_vertices)"
          );
        }
        else if (target.Parent != state.Name || target.RegionIndex != index)
        {
          IllFormed
          (
            initialLocation,
            $"the initial pseudostate of {owner} targets '{initial}', which is not a direct substate of it " +
            "(Ramani: the initial transition targets a direct substate of its own region, UML 2.5.1 14.2.3.4.5 default entry)"
          );
        }
      }

      if (state.History is { Default: string @default } history && !IsInside(byName, @default, state.Name))
      {
        IllFormed
        (
          history.Location,
          $"the default history transition of '{state.Name}' targets '{@default}', which is not a state inside it " +
          "(UML 2.5.1 14.2.3.7: the default history transition terminates on a substate of the composite State)"
        );
      }
    }
  }

  // True when state is a proper descendant of ancestor.
  private static bool IsInside(Dictionary<string, StateModel> byName, string state, string ancestor)
  {
    string? current = byName.TryGetValue(state, out StateModel? model) ? model.Parent : null;
    while (current is not null)
    {
      if (current == ancestor)
      {
        return true;
      }

      current = byName.TryGetValue(current, out StateModel? parent) ? parent.Parent : null;
    }

    return false;
  }

  private void DispatchPseudostate(InvocationExpressionSyntax call, LocationInfo location, bool isChoice)
  {
    string? name = ReadName(call);
    string? identifier = name is null ? null : IdentifierOf(name);
    if (name is not null && identifier is null)
    {
      Unreadable(location, $"the pseudostate name \"{name}\" has no letter or digit to build a C# identifier from");
    }

    CurrentPseudostate = new PendingPseudostate(identifier is null ? null : name, identifier ?? string.Empty, isChoice, location);
  }

  private void DispatchBranch(InvocationExpressionSyntax call, LocationInfo location, bool isElse)
  {
    PendingPseudostate pseudostate = CurrentPseudostate ?? new PendingPseudostate(null, string.Empty, isChoice: true, location);
    SeparatedSyntaxList<ArgumentSyntax> arguments = call.ArgumentList.Arguments;
    int expected = isElse ? 1 : 2;
    if (arguments.Count != expected)
    {
      Unreadable(location, $"'{MethodName(call)}' on a {(pseudostate.IsChoice ? "choice" : "junction")} needs {expected} argument(s)");
      pseudostate.IsReadable = false;
      return;
    }

    ActivityModel? guard = isElse ? null : ReadActivity(arguments[0].Expression, ActivityRole.Guard);
    (string Name, string Value)? target = ReadStateExpression(arguments[expected - 1].Expression);
    if (isElse && pseudostate.Branches.Any(static branch => branch.IsElse))
    {
      IllFormed
      (
        location,
        $"{pseudostate.KindName} '{pseudostate.Name}' already has an else transition (UML 2.5.1 14.2.3.7: the else guard " +
        "may be defined for at most one outgoing Transition)"
      );
      return;
    }

    if (target is null || (!isElse && guard is null))
    {
      pseudostate.IsReadable = false;
      return;
    }

    pseudostate.Branches.Add(new BranchModel(guard, isElse, target.Value.Name, location));
  }

  private void DispatchPseudostateDone()
  {
    if (CurrentPseudostate is not PendingPseudostate pseudostate)
    {
      return;
    }

    CurrentPseudostate = null;
    if (pseudostate.Name is null)
    {
      return;
    }

    if (!pseudostate.IsReadable)
    {
      // Already reported (SM012/SM013); transitions into it are not reported again.
      UnreadablePseudostates.Add(pseudostate.Name);
      return;
    }

    if (Pseudostates.Any(existing => existing.Name == pseudostate.Name))
    {
      IllFormed
      (
        pseudostate.Location,
        $"the vertex name '{pseudostate.Name}' is declared twice " +
        "(UML 2.5.1 7.8.10 members_distinguishable: all the members of a Namespace are distinguishable)"
      );
      return;
    }

    if (Pseudostates.FirstOrDefault(existing => existing.Identifier == pseudostate.Identifier) is PseudostateModel clash)
    {
      Unreadable
      (
        pseudostate.Location,
        $"the pseudostate names \"{clash.Name}\" and \"{pseudostate.Name}\" both become the C# identifier " +
        $"'{pseudostate.Identifier}' in generated code; rename one"
      );
      return;
    }

    Pseudostates.Add
    (
      new PseudostateModel
      (
        pseudostate.Name,
        pseudostate.Identifier,
        pseudostate.IsChoice,
        new EquatableArray<BranchModel>(pseudostate.Branches.ToImmutableArray()),
        pseudostate.Location
      )
    );
  }

  // 14.5.6.7 choice_vertex / junction_vertex: at least one incoming and one outgoing Transition.
  // 7.8.10: a pseudostate name is distinct from every state name. 14.5.11.8: branch targets exist.
  private void CheckPseudostates(HashSet<string> declaredStates, HashSet<string> entered)
  {
    foreach (PseudostateModel pseudostate in Pseudostates)
    {
      if (declaredStates.Contains(pseudostate.Name))
      {
        IllFormed
        (
          pseudostate.Location,
          $"the vertex name '{pseudostate.Name}' is declared twice " +
          "(UML 2.5.1 7.8.10 members_distinguishable: all the members of a Namespace are distinguishable)"
        );
      }

      if (pseudostate.Branches.Length == 0 || !entered.Contains(pseudostate.Name))
      {
        string rule = pseudostate.IsChoice ? "choice_vertex" : "junction_vertex";
        IllFormed
        (
          pseudostate.Location,
          $"{pseudostate.KindName} '{pseudostate.Name}' needs at least one incoming and one outgoing transition " +
          $"(UML 2.5.1 14.5.6.7 {rule})"
        );
      }

      foreach (BranchModel branch in pseudostate.Branches)
      {
        if (!declaredStates.Contains(branch.Target))
        {
          IllFormed
          (
            branch.Location,
            $"{pseudostate.KindName} '{pseudostate.Name}' targets '{branch.Target}', which is not a declared state " +
            "(UML 2.5.1 14.5.11.8 transition_vertices)"
          );
        }
      }
    }
  }

  private bool AddState(StateModel state, int order)
  {
    if (StateNamesByValue.TryGetValue(state.Value, out string? existing))
    {
      string alias = existing == state.Name ? string.Empty : $" (same value as '{existing}')";
      IllFormed
      (
        state.Location,
        $"state '{state.Name}'{alias} is declared twice " +
        "(UML 2.5.1 7.8.10 members_distinguishable: all the members of a Namespace are distinguishable)"
      );
      return false;
    }

    StateNamesByValue.Add(state.Value, state.Name);
    States.Add((order, state));
    return true;
  }

  private (string Name, string Value)? ReadState(InvocationExpressionSyntax call)
  {
    if (call.ArgumentList.Arguments.Count != 1)
    {
      Unreadable(CallLocation(call), $"'{MethodName(call)}' needs exactly one state argument");
      return null;
    }

    return ReadStateExpression(call.ArgumentList.Arguments[0].Expression);
  }

  private (string Name, string Value)? ReadStateExpression(ExpressionSyntax argument)
  {
    if (SemanticModel.GetSymbolInfo(argument, CancellationToken).Symbol is IFieldSymbol { HasConstantValue: true } field
      && SymbolEqualityComparer.Default.Equals(field.ContainingType, StateType))
    {
      return (field.Name, Convert.ToString(field.ConstantValue, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty);
    }

    Unreadable
    (
      LocationInfo.From(argument),
      $"the state argument '{argument}' is not a member of {StateType.Name}; write the enum member, " +
      $"for example {StateType.Name}.{StateType.MemberNames.FirstOrDefault() ?? "Member"}"
    );
    return null;
  }

  private ActivityModel? ReadBehavior(InvocationExpressionSyntax call) =>
    ReadSingleArgument(call) is ExpressionSyntax argument ? ReadActivity(argument, ActivityRole.Behavior) : null;

  private ExpressionSyntax? ReadSingleArgument(InvocationExpressionSyntax call)
  {
    if (call.ArgumentList.Arguments.Count != 1)
    {
      Unreadable(CallLocation(call), $"'{MethodName(call)}' needs exactly one argument");
      return null;
    }

    return call.ArgumentList.Arguments[0].Expression;
  }

  // A pseudostate name: a compile-time constant string.
  private string? ReadName(InvocationExpressionSyntax call)
  {
    if (ReadSingleArgument(call) is not ExpressionSyntax argument)
    {
      return null;
    }

    if (SemanticModel.GetConstantValue(argument, CancellationToken) is { HasValue: true, Value: string name } && name.Length > 0)
    {
      return name;
    }

    Unreadable(LocationInfo.From(argument), $"the pseudostate name '{argument}' must be a non-empty compile-time constant string");
    return null;
  }

  // "pr-state" -> "PrState"; null when the name has no letter or digit.
  private static string? IdentifierOf(string name)
  {
    StringBuilder identifier = new();
    bool upper = true;
    foreach (char c in name)
    {
      if (!char.IsLetterOrDigit(c))
      {
        upper = true;
        continue;
      }

      identifier.Append(upper ? char.ToUpperInvariant(c) : c);
      upper = false;
    }

    if (identifier.Length == 0)
    {
      return null;
    }

    return char.IsDigit(identifier[0]) ? "Pseudostate" + identifier : identifier.ToString();
  }

  private ActivityModel? ReadActivity(ExpressionSyntax argument, ActivityRole role) => argument switch
  {
    LambdaExpressionSyntax lambda => ReadLambda(lambda, role),
    _ => ReadMethodGroup(argument, role),
  };

  private ActivityModel? ReadLambda(LambdaExpressionSyntax lambda, ActivityRole role)
  {
    if (lambda.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword))
    {
      if (role == ActivityRole.Invariant)
      {
        ReportActivity(role, LocationInfo.From(lambda), "the invariant is an async lambda; an invariant is a synchronous Boolean condition");
      }
      else if (role == ActivityRole.Guard)
      {
        GuardError(LocationInfo.From(lambda), "the guard is an async lambda; a guard is a synchronous Boolean condition");
      }
      else if (role != ActivityRole.DoActivity)
      {
        Unreadable
        (
          LocationInfo.From(lambda),
          "the behavior is an async lambda; only a doActivity (.Do(...)) may be async. Entry, exit and effect behaviors run to " +
          "completion inside a step (UML 2.5.1 14.2.3.9.1); move long-running work into .Do(...)"
        );
      }

      if (role != ActivityRole.DoActivity)
      {
        return null;
      }
    }

    if (FindCapture(lambda) is string capture)
    {
      if (role == ActivityRole.Invariant)
      {
        ReportActivity
        (
          role,
          LocationInfo.From(lambda),
          $"the invariant lambda uses '{capture}' from outside the lambda. The generator copies an invariant into a static method " +
          "of the machine class, so it may use only its parameter (the context), static members and types; anything else is " +
          "state the machine does not own, and the invariant could not be shown to be pure"
        );
      }
      else if (role == ActivityRole.Guard)
      {
        GuardError
        (
          LocationInfo.From(lambda),
          $"the guard lambda uses '{capture}' from outside the lambda. The generator copies a guard into a static method " +
          "of the machine class, so it may use only its parameters (the context and the signal), static members and types; " +
          "anything else is state the machine does not own, and the guard could not be shown to be pure"
        );
      }
      else
      {
        Unreadable
        (
          LocationInfo.From(lambda),
          $"the behavior lambda uses '{capture}' from outside the lambda. The generator copies the lambda into a " +
          "static method of the machine class, so it may use only its parameters, static members and types."
        );
      }

      return null;
    }

    List<string> parameters = lambda switch
    {
      SimpleLambdaExpressionSyntax simple => [simple.Parameter.Identifier.Text],
      ParenthesizedLambdaExpressionSyntax parenthesized => parenthesized.ParameterList.Parameters
        .Select(static parameter => parameter.Identifier.Text)
        .ToList(),
      _ => [],
    };

    // Two or more `_` parameters are discards in a lambda but duplicate names in a method.
    if (parameters.Count(static name => name == "_") > 1)
    {
      for (int i = 0; i < parameters.Count; i++)
      {
        if (parameters[i] == "_")
        {
          parameters[i] = $"unused{i}";
        }
      }
    }

    bool isAsync = lambda.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword);
    return lambda.Block is BlockSyntax block
      ? new ActivityModel(ActivityForm.Lambda, null, new EquatableArray<string>(parameters.ToImmutableArray()), block.ToString(), IsExpressionBody: false) { IsAsync = isAsync }
      : new ActivityModel(ActivityForm.Lambda, null, new EquatableArray<string>(parameters.ToImmutableArray()), lambda.ExpressionBody!.ToString(), IsExpressionBody: true) { IsAsync = isAsync };
  }

  private ActivityModel? ReadMethodGroup(ExpressionSyntax argument, ActivityRole role)
  {
    SymbolInfo info = SemanticModel.GetSymbolInfo(argument, CancellationToken);
    IMethodSymbol? method = info.Symbol as IMethodSymbol
      ?? (info.CandidateSymbols.Length == 1 ? info.CandidateSymbols[0] as IMethodSymbol : null);
    string what = role switch
    {
      ActivityRole.Guard => "guard",
      ActivityRole.Invariant => "invariant",
      ActivityRole.DoActivity => "doActivity",
      _ => "behavior",
    };

    if (method is null || method.MethodKind != MethodKind.Ordinary)
    {
      ReportActivity
      (
        role,
        LocationInfo.From(argument),
        $"the {what} '{argument}' must be a static method or a non-capturing lambda, so the generator can call it directly"
      );
      return null;
    }

    if (!method.IsStatic)
    {
      ReportActivity(role, LocationInfo.From(argument), $"the {what} '{argument}' is an instance method; use a static method or a non-capturing lambda");
      return null;
    }

    string typeArguments = method.IsGenericMethod
      ? "<" + string.Join(", ", method.TypeArguments.Select(static type => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))) + ">"
      : string.Empty;
    string name = $"{method.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}.{method.Name}{typeArguments}";
    return new ActivityModel(ActivityForm.MethodGroup, name, default, null, IsExpressionBody: false);
  }

  private string? FindCapture(LambdaExpressionSyntax lambda)
  {
    TextSpan inside = lambda.Span;
    foreach (SyntaxNode node in lambda.Body.DescendantNodesAndSelf())
    {
      switch (node)
      {
        case ThisExpressionSyntax:
          return "this";
        case BaseExpressionSyntax:
          return "base";
        case IdentifierNameSyntax identifier:
          ISymbol? symbol = SemanticModel.GetSymbolInfo(identifier, CancellationToken).Symbol;
          if (IsCapture(symbol, identifier, inside))
          {
            return identifier.Identifier.ValueText;
          }

          break;
      }
    }

    return null;
  }

  private static bool IsCapture(ISymbol? symbol, IdentifierNameSyntax identifier, TextSpan inside)
  {
    // A named argument (`ParkChild(ctx, blocked: true)`) names the callee's parameter; it reads nothing (060-009).
    if (identifier.Parent is NameColonSyntax { Parent: ArgumentSyntax })
    {
      return false;
    }

    switch (symbol)
    {
      case ILocalSymbol or IParameterSymbol or IRangeVariableSymbol:
      case IMethodSymbol { MethodKind: MethodKind.LocalFunction }:
        return !symbol.DeclaringSyntaxReferences.Any(reference => inside.Contains(reference.Span));
      case IFieldSymbol or IPropertySymbol or IMethodSymbol or IEventSymbol when !symbol.IsStatic:
        return IsImplicitThis(identifier);
      default:
        return false;
    }
  }

  // An instance member named without a receiver (`Count`, `Run()`) binds through implicit `this`.
  // `x.Count`, `x?.Count` and `new X { Count = 1 }` name a member of another object.
  private static bool IsImplicitThis(IdentifierNameSyntax identifier) => identifier.Parent switch
  {
    MemberAccessExpressionSyntax memberAccess when memberAccess.Name == identifier => false,
    MemberBindingExpressionSyntax => false,
    AssignmentExpressionSyntax { Parent: InitializerExpressionSyntax } assignment when assignment.Left == identifier => false,
    NameColonSyntax or NameEqualsSyntax => false,
    _ => true,
  };

  private ImmutableArray<TriggerModel> BuildTriggers(bool[,] mayShareSubtype)
  {
    Compilation compilation = SemanticModel.Compilation;
    int count = TriggerTypes.Count;
    bool[,] converts = new bool[count, count];
    int[] ranks = new int[count];
    for (int from = 0; from < count; from++)
    {
      for (int to = 0; to < count; to++)
      {
        if (from != to && IsSignalCompatible(compilation, TriggerTypes[from], TriggerTypes[to]))
        {
          converts[from, to] = true;
          ranks[from]++;
        }
      }
    }

    HashSet<string> duplicateNames = new
    (
      TriggerTypes.GroupBy(static type => type.Name).Where(static group => group.Count() > 1).Select(static group => group.Key),
      StringComparer.Ordinal
    );

    // Specificity order: Rank descending, then Id (see TriggerModel).
    int[] order = Enumerable.Range(0, count).OrderByDescending(id => ranks[id]).ThenBy(static id => id).ToArray();
    ImmutableArray<TriggerModel>.Builder triggers = ImmutableArray.CreateBuilder<TriggerModel>(count);
    for (int id = 0; id < count; id++)
    {
      ImmutableArray<int>.Builder fallbacks = ImmutableArray.CreateBuilder<int>();
      for (int position = Array.IndexOf(order, id) + 1; position < order.Length; position++)
      {
        int other = order[position];
        if (converts[id, other] || mayShareSubtype[id, other])
        {
          fallbacks.Add(other);
        }
      }

      ITypeSymbol type = TriggerTypes[id];
      string simpleName = duplicateNames.Contains(type.Name) ? $"Signal{id}" : type.Name;
      triggers.Add
      (
        new TriggerModel
        (
          id,
          type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
          type.Name,
          $"{simpleName}SignalId",
          ranks[id],
          new EquatableArray<int>(fallbacks.ToImmutable())
        )
      );
    }

    return triggers.MoveToImmutable();
  }

  // Pairs of listed signal types that are incomparable (neither converts to the other) but can
  // still both match one signal, because a type can derive from or implement both. Single
  // inheritance rules this out for two classes, and a sealed class, record or struct has fixed
  // supertypes, so at least one side must be an interface and the other an interface or an
  // unsealed class.
  private bool[,] MayShareSubtype()
  {
    Compilation compilation = SemanticModel.Compilation;
    int count = TriggerTypes.Count;
    bool[,] result = new bool[count, count];
    for (int a = 0; a < count; a++)
    {
      for (int b = 0; b < count; b++)
      {
        ITypeSymbol left = TriggerTypes[a];
        ITypeSymbol right = TriggerTypes[b];
        result[a, b] = a != b
          && IsOpen(left)
          && IsOpen(right)
          && (left.TypeKind == TypeKind.Interface || right.TypeKind == TypeKind.Interface)
          && !IsSignalCompatible(compilation, left, right)
          && !IsSignalCompatible(compilation, right, left);
      }
    }

    return result;

    static bool IsOpen(ITypeSymbol type) =>
      type.TypeKind == TypeKind.Interface || type.TypeKind == TypeKind.Class && !type.IsSealed && !type.IsStatic;
  }

  // UML 2.5.1 14.2.3.9.2: one signal of a type compatible with two triggers of one state enables
  // both transitions. They conflict (14.2.3.9.3: both exit the same State) and have no priority
  // difference (14.2.3.9.4: priority comes only from state nesting), so UML picks one arbitrarily.
  // The parent draft makes that SM003 at build time where detectable (fail fast).
  private void ReportAmbiguousTriggers(List<TransitionModel> transitions, bool[,] mayShareSubtype)
  {
    for (int second = 0; second < transitions.Count; second++)
    {
      for (int first = 0; first < second; first++)
      {
        TransitionModel earlier = transitions[first];
        TransitionModel later = transitions[second];
        if (earlier.Source == later.Source && earlier.TriggerId >= 0 && later.TriggerId >= 0 && mayShareSubtype[earlier.TriggerId, later.TriggerId])
        {
          Diagnostics.Add
          (
            DiagnosticInfo.Create
            (
              RamaniDiagnostics.NondeterministicTransition,
              later.Location,
              MachineName,
              $"state '{later.Source}'",
              $"has transitions on {TriggerTypes[earlier.TriggerId].ToDisplayString()} and on {TriggerTypes[later.TriggerId].ToDisplayString()}, " +
              "and one signal can be both",
              "Handle a common signal type in one transition instead"
            )
          );
          break;
        }
      }
    }
  }

  // UML 2.5.1 14.2.3.9.2: a signal occurrence of the same or a compatible type matches the trigger.
  private static bool IsSignalCompatible(Compilation compilation, ITypeSymbol from, ITypeSymbol to)
  {
    Microsoft.CodeAnalysis.CSharp.Conversion conversion = ((CSharpCompilation)compilation).ClassifyConversion(from, to);
    return conversion.IsImplicit && !conversion.IsUserDefined && (conversion.IsReference || conversion.IsBoxing);
  }

  private void Unreadable(LocationInfo location, string message) =>
    Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.UnreadableChain, location, message));

  private void GuardError(LocationInfo location, string message) =>
    Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.ImpureGuard, location, MachineName, message));

  private void ReportActivity(ActivityRole role, LocationInfo location, string message)
  {
    if (role == ActivityRole.Invariant)
    {
      Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.ImpureInvariant, location, MachineName, message));
    }
    else if (role == ActivityRole.Guard)
    {
      GuardError(location, message);
    }
    else
    {
      Unreadable(location, message);
    }
  }

  private void IllFormed(LocationInfo location, string message) =>
    Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.IllFormedMachine, location, MachineName, message));

  private static string MethodName(InvocationExpressionSyntax call) => call.Expression switch
  {
    MemberAccessExpressionSyntax memberAccess => memberAccess.Name.ToString(),
    _ => call.Expression.ToString(),
  };

  // `On<Go>` -> `On`.
  private static string PlainMethodName(InvocationExpressionSyntax call) => call.Expression switch
  {
    MemberAccessExpressionSyntax { Name: GenericNameSyntax generic } => generic.Identifier.ValueText,
    MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
    _ => call.Expression.ToString(),
  };

  // From the method name to the end of the argument list: `.State(TaskPhase.Done)` points at
  // `State(TaskPhase.Done)`, not the whole receiver chain before it.
  private static LocationInfo CallLocation(InvocationExpressionSyntax call)
  {
    int start = call.Expression is MemberAccessExpressionSyntax memberAccess ? memberAccess.Name.SpanStart : call.SpanStart;
    return LocationInfo.From(Location.Create(call.SyntaxTree, TextSpan.FromBounds(start, call.Span.End)));
  }

  private sealed class PendingState
  {
    public PendingState(string? name, string? value, LocationInfo location)
    {
      Name = name;
      Value = value;
      Location = location;
    }

    public string? Name { get; }

    public string? Value { get; }

    public LocationInfo Location { get; }

    public bool HasEntry { get; set; }

    public bool HasExit { get; set; }

    public ActivityModel? Entry { get; set; }

    public ActivityModel? Exit { get; set; }

    public List<PendingTransition> Transitions { get; } = [];

    public int Order { get; set; }

    public bool IsConfiguredByLambda { get; set; }

    public string? Parent { get; set; }

    public bool IsUnderUnreadable { get; set; }

    public int SubstateCount { get; set; }

    public string? Initial { get; set; }

    public LocationInfo? InitialLocation { get; set; }

    public HistoryModel? History { get; set; }

    public bool HasUnreadableHistory { get; set; }

    public List<(ITypeSymbol Type, LocationInfo Location)> Deferred { get; } = [];

    public List<InvariantModel> Invariants { get; } = [];

    public bool HasDoActivity { get; set; }

    public DoActivityModel? DoActivity { get; set; }

    public string? SubmachineType { get; set; }

    public List<EntryReferenceModel> Entries { get; } = [];

    public List<PendingRegion> Regions { get; } = [];

    public int RegionIndex { get; set; }

    public static PendingState Unreadable(LocationInfo location) => new(null, null, location);
  }

  // 060-010: one `.Region(name, r => ...)` while its lambda is read.
  private sealed class PendingRegion
  {
    public PendingRegion(string? name, int index, LocationInfo location)
    {
      Name = name;
      Index = index;
      Location = location;
    }

    public string? Name { get; }

    public int Index { get; }

    public LocationInfo Location { get; }

    public string? Initial { get; set; }

    public LocationInfo? InitialLocation { get; set; }

    public int SubstateCount { get; set; }
  }

  private sealed class PendingPseudostate
  {
    public PendingPseudostate(string? name, string identifier, bool isChoice, LocationInfo location)
    {
      Name = name;
      Identifier = identifier;
      IsChoice = isChoice;
      Location = location;
    }

    public string? Name { get; }

    public string Identifier { get; }

    public bool IsChoice { get; }

    public string KindName => IsChoice ? "Choice" : "Junction";

    public LocationInfo Location { get; }

    public bool IsReadable { get; set; } = true;

    public List<BranchModel> Branches { get; } = [];
  }

  private sealed class PendingTransition
  {
    public PendingTransition(string source, ITypeSymbol? signalType, int triggerId, LocationInfo location)
    {
      Source = source;
      SignalType = signalType;
      TriggerId = triggerId;
      Location = location;
    }

    public string Source { get; }

    public ITypeSymbol? SignalType { get; }

    public string TriggerName =>
      ViaExitPoint is string exitPoint ? $"exit point '{exitPoint}'"
      : IsCompletion ? "completion"
      : FaultType is ITypeSymbol fault ? $"fault {fault.Name}"
      : SignalType!.Name;

    public string? ViaExitPoint { get; set; }

    public bool IsCompletion { get; set; }

    public ITypeSymbol? FaultType { get; set; }

    public bool IsViolation { get; set; }

    public int TriggerId { get; }

    public LocationInfo Location { get; }

    public bool IsReadable { get; set; } = true;

    public bool HasTarget { get; set; }

    public string? Target { get; set; }

    public TransitionTargetKind TargetKind { get; set; }

    public bool IsInternal { get; set; }

    public bool IsLocal { get; set; }

    public LocationInfo? TargetLocation { get; set; }

    public bool HasGuard { get; set; }

    public ActivityModel? Guard { get; set; }

    public bool IsElse { get; set; }

    public bool HasEffect { get; set; }

    public ActivityModel? Effect { get; set; }
  }
}

internal enum ActivityRole
{
  Behavior,
  Guard,
  Invariant,
  DoActivity,
}

internal sealed record InterpretedMachine
(
  string? InitialState,
  EquatableArray<StateModel> States,
  EquatableArray<TransitionModel> Transitions,
  EquatableArray<PseudostateModel> Pseudostates,
  EquatableArray<TriggerModel> Triggers,
  ImmutableArray<DiagnosticInfo> Diagnostics
)
{
  public EquatableArray<ConnectionPointModel> ConnectionPoints { get; init; }
}
