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
// SM005 (initial transition with a guard or trigger, 14.5.6.7 outgoing_from_initial): the builder
// gives the initial transition no When, Else or On, so such a chain does not compile. The
// interpreter still reads it, because the generator runs on code that does not compile yet, and
// reports SM005 with the UML rule instead of leaving the author with a bare CS1061. Every call after
// a call that does not bind at all is on an unknown receiver, so the interpreter stops there (one
// root-cause diagnostic, not one per later call).
//
// Partial files (task 005): dispatch, states, regions, pseudostates, transitions, triggers, arguments,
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
// Symbol, only candidates. Builder methods are overloaded only by arity (`State(id)` and
// `State(id, configure)`), so the one candidate that takes the call's argument count is it.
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
// MachineRefuseOthers:
// The machine-wide RefuseOthers reason factory and where it is declared, or null.
#endregion

using Microsoft.CodeAnalysis.Text;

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
    ReportDeadRefusals(transitions);
    ReportUndecidedPairs(byName, transitions);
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
      MachineRefuseOthers = MachineRefuseOthers,
      MachineRefuseOthersLocation = MachineRefuseOthersLocation,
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

  private bool ReceiverIsBuilder(InvocationExpressionSyntax call, string builderName) =>
    MachineChainLocator.ReceiverOf(call) is ExpressionSyntax receiver
    && SemanticModel.GetTypeInfo(receiver, CancellationToken).Type is INamedTypeSymbol type
    && type.Name == builderName
    && type.ContainingNamespace?.ToDisplayString() == RamaniNamespace;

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

  private static string PlainMethodName(InvocationExpressionSyntax call) => call.Expression switch
  {
    MemberAccessExpressionSyntax { Name: GenericNameSyntax generic } => generic.Identifier.ValueText,
    MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
    _ => call.Expression.ToString(),
  };

  private static LocationInfo CallLocation(InvocationExpressionSyntax call)
  {
    int start = call.Expression is MemberAccessExpressionSyntax memberAccess ? memberAccess.Name.SpanStart : call.SpanStart;
    return LocationInfo.From(Location.Create(call.SyntaxTree, TextSpan.FromBounds(start, call.Span.End)));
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

  public ActivityModel? MachineRefuseOthers { get; init; }

  public LocationInfo? MachineRefuseOthersLocation { get; init; }
}
