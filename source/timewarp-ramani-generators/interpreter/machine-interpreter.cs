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
// PseudostateBuilder, CompletionTransitionBuilder, ExitTransitionBuilder and RegionBuilder).
//
// A call is recognized only when it binds to a member of one of those builder types.
// Extension methods on the builders, or anything else in the chain, are SM012 (fail fast, the
// parent draft rule: statements the interpreter does not recognize are errors).
//
// SM005 (initial transition with a guard or trigger, 14.5.6.7 outgoing_from_initial): the builder
// gives the initial transition no When, Else or On, so such a chain does not compile. The
// interpreter still reads it, because the generator runs on code that does not compile yet, and
// reports SM005 with the UML rule instead of leaving the author with a bare CS1061. Every call after
// a call that does not bind at all is on an unknown receiver, so the interpreter stops there (one
// root-cause diagnostic, not one per later call).
//
// Partial files: dispatch, states, regions, pseudostates, transitions, triggers, arguments,
// deferral-invariants, activities, submachines and pending are in machine-interpreter.<concern>.cs,
// each holding its part of this Design. Task 008 adds refusals (Refuse, RefuseOthers, Exhaustive,
// Signals and the pair-exhaustiveness check).
//
// Run:
// The rest of the chain is unread, so whole-chain checks (targets, pseudostates) would only
// report follow-on errors. The root-cause diagnostic is enough; nothing is emitted.
//
// ResolveCall:
// A behavior lambda may use members this generator emits (`log.Machine.Send(...)`), which do not
// exist yet while the generator runs. The lambda then fails to bind and the builder call has no
// Symbol, only candidates. Argument count distinguishes State(id) from State(id, configure).
// Both Refuse overloads take one argument, but only the delegate overload accepts a lambda.
//
// ReceiverIsBuilder:
// The receiver of an unbound call has a type when the chain before it binds.
//
// PlainMethodName:
// `On<Go>` -> `On`.
//
// CallLocation:
// From the method name to the end of the argument list: `.State(TaskPhase.Done)` points at
// `State(TaskPhase.Done)`, not the whole receiver chain before it.
//
// MachineRefuseOthersActivityModel:
// The machine-wide RefuseOthers reason factory and where it is declared, or null.
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed partial class MachineInterpreter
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
  private readonly INamedTypeSymbol StateTypeNamedTypeSymbol;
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
  private LocationInfo? InitialLocationInfo;
  private PendingState? CurrentPendingState;
  private PendingTransition? CurrentPendingTransition;
  private PendingPseudostate? CurrentPendingPseudostate;
  private PendingRegion? CurrentPendingRegion;
  private string? PreviousCall;
  private bool IsStopped;
  private int NextOrder;

  private MachineInterpreter
  (
    SemanticModel semanticModel,
    CancellationToken cancellationToken,
    string machineName,
    INamedTypeSymbol stateTypeNamedTypeSymbol
  )
  {
    SemanticModel = semanticModel;
    CancellationToken = cancellationToken;
    MachineName = machineName;
    StateTypeNamedTypeSymbol = stateTypeNamedTypeSymbol;
  }

  public static InterpretedMachine Interpret
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax namedInvocationExpressionSyntax,
    InvocationExpressionSyntax buildInvocationExpressionSyntax,
    string machineName,
    INamedTypeSymbol stateTypeNamedTypeSymbol,
    CancellationToken cancellationToken
  )
  {
    MachineInterpreter machineInterpreter = new(semanticModel, cancellationToken, machineName, stateTypeNamedTypeSymbol);
    return machineInterpreter.Run(namedInvocationExpressionSyntax, buildInvocationExpressionSyntax);
  }

  private InterpretedMachine Run(InvocationExpressionSyntax namedInvocationExpressionSyntax, InvocationExpressionSyntax buildInvocationExpressionSyntax)
  {
    foreach (InvocationExpressionSyntax callInvocationExpressionSyntax in ChainBetween(namedInvocationExpressionSyntax, buildInvocationExpressionSyntax))
    {
      CancellationToken.ThrowIfCancellationRequested();
      Dispatch(callInvocationExpressionSyntax);
      if (IsStopped)
      {
        return new InterpretedMachine(InitialState, default, default, default, default, Diagnostics.ToImmutableArray()) { ConnectionPointsEquatableArray = default };
      }
    }

    StateModel[] states = States.OrderBy(static state => state.Order).Select(static state => state.Model).ToArray();
    List<TransitionModel> transitions = [];
    HashSet<string> declared = new(states.Select(static stateModel => stateModel.Name), StringComparer.Ordinal);
    Dictionary<string, StateModel> byName = states.ToDictionary(static stateModel => stateModel.Name, StringComparer.Ordinal);
    if (InitialState is not null && !declared.Contains(InitialState))
    {
      IllFormed
      (
        InitialLocationInfo!,
        $"the initial pseudostate targets '{InitialState}', which is not a declared state " +
        "(UML 2.5.1 14.5.11.8 transition_vertices)"
      );
    }
    else if (InitialState is not null && byName[InitialState].Parent is string initialParent)
    {
      IllFormed
      (
        InitialLocationInfo!,
        $"the initial pseudostate targets '{InitialState}', which is a substate of '{initialParent}', not a state of the top region " +
        "(Ramani: the initial transition targets a direct substate of its own region, UML 2.5.1 14.2.3.4.5 default entry)"
      );
    }

    CheckRegions(byName);

    HashSet<string> entered = new(StringComparer.Ordinal);
    Dictionary<string, int> ordinals = new(StringComparer.Ordinal);
    foreach (PendingTransition pendingTransition in Transitions)
    {
      if (pendingTransition.Target is null)
      {
        continue;
      }

      if (pendingTransition.TransitionTargetKind == TransitionTargetKind.ExitPoint && !ConnectionPoints.Any(connectionPointModel => !connectionPointModel.IsEntry && connectionPointModel.Name == pendingTransition.Target))
      {
        IllFormed
        (
          pendingTransition.TargetLocationInfo!,
          $"the transition from '{pendingTransition.Source}' on {pendingTransition.TriggerName} targets exit point '{pendingTransition.Target}', which is not a declared " +
          "exit point; declare it with .ExitPoint(name) (UML 2.5.1 14.5.11.8 transition_vertices)"
        );
        continue;
      }

      if (pendingTransition.TransitionTargetKind is TransitionTargetKind.State or TransitionTargetKind.History && !declared.Contains(pendingTransition.Target))
      {
        IllFormed
        (
          pendingTransition.TargetLocationInfo!,
          $"the transition from '{pendingTransition.Source}' on {pendingTransition.TriggerName} targets '{pendingTransition.Target}', " +
          "which is not a declared state (UML 2.5.1 14.5.11.8 transition_vertices)"
        );
        continue;
      }

      if (pendingTransition.TransitionTargetKind == TransitionTargetKind.History && byName[pendingTransition.Target].HistoryModel is null)
      {
        IllFormed
        (
          pendingTransition.TargetLocationInfo!,
          $"the transition from '{pendingTransition.Source}' on {pendingTransition.TriggerName} targets the history of '{pendingTransition.Target}', which is not " +
          "a composite state with a .History(...) pseudostate (UML 2.5.1 14.5.11.8 transition_vertices, 14.2.3.7)"
        );
        continue;
      }

      if (pendingTransition.IsLocal && !IsInside(byName, pendingTransition.Target, pendingTransition.Source))
      {
        IllFormed
        (
          pendingTransition.TargetLocationInfo!,
          $"the local transition from '{pendingTransition.Source}' on {pendingTransition.TriggerName} targets '{pendingTransition.Target}', which is not a state " +
          $"inside '{pendingTransition.Source}' (UML 2.5.1 14.5.11.8 state_is_local: a local Transition has a composite source State and does not exit it)"
        );
        continue;
      }

      if (pendingTransition.TransitionTargetKind is TransitionTargetKind.Choice or TransitionTargetKind.Junction)
      {
        bool isChoice = pendingTransition.TransitionTargetKind == TransitionTargetKind.Choice;
        if (UnreadablePseudostates.Contains(pendingTransition.Target))
        {
          continue;
        }

        if (!Pseudostates.Any(pseudostateModel => pseudostateModel.Name == pendingTransition.Target && pseudostateModel.IsChoice == isChoice))
        {
          string kind = isChoice ? "choice" : "junction";
          IllFormed
          (
            pendingTransition.TargetLocationInfo!,
            $"the transition from '{pendingTransition.Source}' on {pendingTransition.TriggerName} targets {kind} '{pendingTransition.Target}', " +
            $"which is not a declared {kind} (UML 2.5.1 14.5.11.8 transition_vertices)"
          );
          continue;
        }

        entered.Add(pendingTransition.Target);
      }

      int ordinal = ordinals.TryGetValue(pendingTransition.Source, out int next) ? next : 0;
      ordinals[pendingTransition.Source] = ordinal + 1;
      transitions.Add
      (
        new TransitionModel
        (
          pendingTransition.Source,
          pendingTransition.Target,
          pendingTransition.TransitionTargetKind,
          pendingTransition.IsInternal,
          pendingTransition.TriggerId,
          pendingTransition.GuardActivityModel,
          pendingTransition.IsElse,
          pendingTransition.EffectActivityModel,
          pendingTransition.LocationInfo
        )
        {
          SourceOrdinal = ordinal,
          IsLocal = pendingTransition.IsLocal,
          IsCompletion = pendingTransition.IsCompletion,
          IsViolation = pendingTransition.IsViolation,
          FaultType = pendingTransition.FaultTypeSymbol?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
          FaultDepth = pendingTransition.FaultTypeSymbol is ITypeSymbol faultTypeSymbol ? FaultDepthOf(faultTypeSymbol) : 0,
          ViaExitPoint = pendingTransition.ViaExitPoint,
        }
      );
    }

    foreach (ConnectionPointModel pointConnectionPointModel in ConnectionPoints)
    {
      if (pointConnectionPointModel.Target is string target && !declared.Contains(target))
      {
        IllFormed
        (
          pointConnectionPointModel.LocationInfo,
          $"entry point '{pointConnectionPointModel.Name}' targets '{target}', which is not a declared state (UML 2.5.1 14.5.11.8 transition_vertices)"
        );
      }
    }

    CheckPseudostates(declared, entered);

    bool[,] mayShareSubtype = MayShareSubtype();
    ReportAmbiguousTriggers(transitions, mayShareSubtype);
    ReportDeadDeferrals(transitions);
    ReportDeadRefusals(transitions);
    ReportUndecidedPairs(byName, transitions);
    ReportUnraisedFaults(byName, transitions);
    ReportUnraisedViolations(byName, transitions);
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
      ConnectionPointsEquatableArray = new EquatableArray<ConnectionPointModel>(ConnectionPoints.ToImmutableArray()),
      MachineRefuseOthersActivityModel = MachineRefuseOthersActivityModel,
      MachineRefuseOthersLocationInfo = MachineRefuseOthersLocationInfo,
    };
  }

  private static List<InvocationExpressionSyntax> ChainBetween(InvocationExpressionSyntax namedInvocationExpressionSyntax, InvocationExpressionSyntax buildInvocationExpressionSyntax)
  {
    List<InvocationExpressionSyntax> calls = [];
    ExpressionSyntax? receiverExpressionSyntax = MachineChainLocator.ReceiverOf(buildInvocationExpressionSyntax);
    while (receiverExpressionSyntax is InvocationExpressionSyntax invocationExpressionSyntax && invocationExpressionSyntax != namedInvocationExpressionSyntax)
    {
      calls.Add(invocationExpressionSyntax);
      receiverExpressionSyntax = MachineChainLocator.ReceiverOf(invocationExpressionSyntax);
    }

    calls.Reverse();
    return calls;
  }

  private IMethodSymbol? ResolveCall(InvocationExpressionSyntax callInvocationExpressionSyntax)
  {
    SymbolInfo symbolInfo = SemanticModel.GetSymbolInfo(callInvocationExpressionSyntax, CancellationToken);
    if (symbolInfo.Symbol is IMethodSymbol methodSymbol)
    {
      return methodSymbol;
    }

    int count = callInvocationExpressionSyntax.ArgumentList.Arguments.Count;
    IMethodSymbol[] candidates = symbolInfo.CandidateSymbols
      .OfType<IMethodSymbol>()
      .Where(candidateMethodSymbol => candidateMethodSymbol.Parameters.Count(static parameterSymbol => !parameterSymbol.IsOptional) <= count && count <= candidateMethodSymbol.Parameters.Length)
      .ToArray();
    if (candidates.Length > 1 && count == 1 && callInvocationExpressionSyntax.ArgumentList.Arguments[0].Expression is LambdaExpressionSyntax)
    {
      candidates = candidates.Where(static candidateMethodSymbol => candidateMethodSymbol.Parameters[0].Type.TypeKind == TypeKind.Delegate).ToArray();
    }

    return candidates.Length == 1 ? candidates[0] : null;
  }

  private bool ReceiverIsBuilder(InvocationExpressionSyntax callInvocationExpressionSyntax, string builderName) =>
    MachineChainLocator.ReceiverOf(callInvocationExpressionSyntax) is ExpressionSyntax receiverExpressionSyntax
    && SemanticModel.GetTypeInfo(receiverExpressionSyntax, CancellationToken).Type is INamedTypeSymbol typeNamedTypeSymbol
    && typeNamedTypeSymbol.Name == builderName
    && typeNamedTypeSymbol.ContainingNamespace?.ToDisplayString() == RamaniNamespace;

  private void Unreadable(LocationInfo locationInfo, string message) =>
    Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.UnreadableChainDiagnosticDescriptor, locationInfo, message));

  private void GuardError(LocationInfo locationInfo, string message) =>
    Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.ImpureGuardDiagnosticDescriptor, locationInfo, MachineName, message));

  private void ReportActivity(ActivityRole activityRole, LocationInfo locationInfo, string message)
  {
    if (activityRole == ActivityRole.Invariant)
    {
      Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.ImpureInvariantDiagnosticDescriptor, locationInfo, MachineName, message));
    }
    else if (activityRole == ActivityRole.Guard)
    {
      GuardError(locationInfo, message);
    }
    else
    {
      Unreadable(locationInfo, message);
    }
  }

  private void IllFormed(LocationInfo locationInfo, string message) =>
    Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.IllFormedMachineDiagnosticDescriptor, locationInfo, MachineName, message));

  private static string MethodName(InvocationExpressionSyntax callInvocationExpressionSyntax) => callInvocationExpressionSyntax.Expression switch
  {
    MemberAccessExpressionSyntax memberAccessExpressionSyntax => memberAccessExpressionSyntax.Name.ToString(),
    _ => callInvocationExpressionSyntax.Expression.ToString(),
  };

  private static string PlainMethodName(InvocationExpressionSyntax callInvocationExpressionSyntax) => callInvocationExpressionSyntax.Expression switch
  {
    MemberAccessExpressionSyntax { Name: GenericNameSyntax genericNameSyntax } => genericNameSyntax.Identifier.ValueText,
    MemberAccessExpressionSyntax memberAccessExpressionSyntax => memberAccessExpressionSyntax.Name.Identifier.ValueText,
    _ => callInvocationExpressionSyntax.Expression.ToString(),
  };

  private static LocationInfo CallLocation(InvocationExpressionSyntax callInvocationExpressionSyntax)
  {
    int start = callInvocationExpressionSyntax.Expression is MemberAccessExpressionSyntax memberAccessExpressionSyntax ? memberAccessExpressionSyntax.Name.SpanStart : callInvocationExpressionSyntax.SpanStart;
    return LocationInfo.From(Location.Create(callInvocationExpressionSyntax.SyntaxTree, TextSpan.FromBounds(start, callInvocationExpressionSyntax.Span.End)));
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
  EquatableArray<StateModel> StatesEquatableArray,
  EquatableArray<TransitionModel> TransitionsEquatableArray,
  EquatableArray<PseudostateModel> PseudostatesEquatableArray,
  EquatableArray<TriggerModel> TriggersEquatableArray,
  ImmutableArray<DiagnosticInfo> Diagnostics
)
{
  public EquatableArray<ConnectionPointModel> ConnectionPointsEquatableArray { get; init; }

  public ActivityModel? MachineRefuseOthersActivityModel { get; init; }

  public LocationInfo? MachineRefuseOthersLocationInfo { get; init; }
}
