#region Purpose
// Reads the refusals of a state and the machine's exhaustiveness opt-in, and runs the
// end-of-chain checks: dead refusals (SM030) and undecided (state, signal) pairs (SM027, SM028, SM029).
#endregion
#region Design
// Task 008. `.Refuse<T>(reason)`: a concrete signal type and either a non-empty compile-time constant
// reason or a static method or non-capturing lambda of (context) returning the reason (task 034;
// SM012 otherwise). A second refusal of one type in a state, or a refusal of a type the state
// defers, is SM023 (Build throws). `.RefuseOthers(reason)`: a static method or a non-capturing lambda
// of (context, signal) returning the reason, read like a behavior; a second one in a state is SM023.
// `.Exhaustive()` and `.Signals<T1, ...>()` are machine builder calls; Signals adds its type
// arguments to the declared universe. The decisions (what decides a pair, which states are checked,
// the inferred universe and its blind spot) are in StateMachineBuilder's task 008 Design
// (TimeWarp.Ramani, state-machine-builder.exhaustive.cs); this file implements them.
//
// Diagnostics, one per state (not one per pair), listing the undecided signal types:
//   SM027 Error    the machine is `.Exhaustive()` and a state does not decide a signal of its universe.
//   SM028 Warning  the same condition without `.Exhaustive()`: legal UML (the signal is ignored), but
//                  possibly a forgotten pair. A host that accepts discards sets it to none in .editorconfig.
//   SM029 Info     in an exhaustive machine, a RefuseOthers decides every remaining pair of its state
//                  (and of the states inside it) with one generic reason, so the proof no longer
//                  catches a pair forgotten there.
//   SM030 Warning  a refusal behind an always-enabled transition group of its state on the same type or
//                  a supertype never takes effect (the SM014 rule for deferrals).
//
// Task 012: the machine builder's `.RefuseOthers(reason)` is read like the state-level one (a static
// method or a non-capturing lambda, here of (context, state, signal)); a second one is SM023. It decides
// every pair of every state (IsDecided), so SM027 and SM028 never fire, and in an exhaustive machine
// SM029 reports it once, saying the proof is the machine-wide fallback, not per-state decisions. SM031
// (a hook it makes dead) is reported by the locator, which has the machine type's symbol.
//
// IsConstantRefuse:
// The string overload is the constant reason. Any other Refuse<T> parameter is the context factory.
//
// DispatchMachineRefuseOthers:
// The machine-wide default refusal (TimeWarp.Ramani's state-machine-builder.refusals.cs).
//
// RefusalModelsOf:
// Declaration order, with each refusal's Rank among the state's refused types (see RefusalModel).
//
// ReportDeadRefusals:
// SM030: dispatch tries a state's transitions before its refusals, so an always-enabled group on the
// refused type or a supertype makes the refusal dead (the SM014 rule).
//
// ReportUndecidedPairs:
// SM027 / SM028 / SM029.
//
// SignalUniverse:
// The inferred universe (signal rows, deferrals, refusals) plus the declared one, without the
// machine's own records (InvariantViolated, DoActivityCompleted, DoActivityFaulted).
//
// IsDecided:
// A pair is decided when the state or a container has an always-enabled group, a deferral, an
// explicit refusal on the signal's type or a supertype, or a RefuseOthers; or when the machine has a
// machine-wide RefuseOthers, which decides every pair.
//
// IsAlwaysEnabledFor:
// An unguarded or Else signal row on the type or a supertype of it (a junction target included: a
// junction is emitted only when it is exhaustive, SM006).
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed partial class MachineInterpreter
{
  private readonly List<(ITypeSymbol Type, LocationInfo Location)> DeclaredSignals = [];
  private readonly Dictionary<string, PendingState> RefusalsByState = new(StringComparer.Ordinal);
  private bool IsExhaustiveMachine;
  private bool HasMachineRefuseOthers;
  private ActivityModel? MachineRefuseOthersActivityModel;
  private LocationInfo? MachineRefuseOthersLocationInfo;

  private void DispatchRefuse(InvocationExpressionSyntax callInvocationExpressionSyntax, IMethodSymbol methodSymbol, LocationInfo locationInfo)
  {
    PendingState pendingState = CurrentPendingState ?? PendingState.Unreadable(locationInfo);
    ITypeSymbol signalTypeSymbol = methodSymbol.TypeArguments[0];
    if (signalTypeSymbol is ITypeParameterSymbol or IErrorTypeSymbol)
    {
      Unreadable(locationInfo, $"the signal type '{signalTypeSymbol.ToDisplayString()}' of Refuse<TSignal>(reason) must be a concrete type");
      return;
    }

    if (pendingState.Refusals.Any(refusal => SymbolEqualityComparer.Default.Equals(refusal.Type, signalTypeSymbol)))
    {
      IllFormed(locationInfo, $"state '{pendingState.Name}' already refuses {signalTypeSymbol.Name} (a state lists each refused signal type once; Build throws)");
      return;
    }

    if (pendingState.Deferred.Any(deferred => SymbolEqualityComparer.Default.Equals(deferred.Type, signalTypeSymbol)))
    {
      IllFormed(locationInfo, $"state '{pendingState.Name}' defers {signalTypeSymbol.Name} and cannot also refuse it (a deferred signal is kept, a refused one is consumed; Build throws)");
      return;
    }

    SeparatedSyntaxList<ArgumentSyntax> argumentsSeparatedSyntaxList = callInvocationExpressionSyntax.ArgumentList.Arguments;
    if (IsConstantRefuse(methodSymbol))
    {
      string? reason = argumentsSeparatedSyntaxList.Count == 1
        && SemanticModel.GetConstantValue(argumentsSeparatedSyntaxList[0].Expression, CancellationToken) is { HasValue: true, Value: string text }
        && text.Length > 0
          ? text
          : null;
      if (reason is null)
      {
        Unreadable(argumentsSeparatedSyntaxList.Count == 1 ? LocationInfo.From(argumentsSeparatedSyntaxList[0].Expression) : locationInfo, "the reason of Refuse<TSignal>(reason) must be a non-empty compile-time constant string");
        return;
      }

      pendingState.Refusals.Add((signalTypeSymbol, reason, null, locationInfo));
      return;
    }

    if (argumentsSeparatedSyntaxList.Count != 1)
    {
      Unreadable(locationInfo, "'Refuse<TSignal>' needs a reason factory");
      return;
    }

    ActivityModel? factoryActivityModel = ReadActivity(argumentsSeparatedSyntaxList[0].Expression, ActivityRole.Behavior);
    if (factoryActivityModel is null)
    {
      return;
    }

    pendingState.Refusals.Add((signalTypeSymbol, null, factoryActivityModel, locationInfo));
  }

  private static bool IsConstantRefuse(IMethodSymbol methodSymbol) =>
    methodSymbol.Parameters.Length == 1 && methodSymbol.Parameters[0].Type.SpecialType == SpecialType.System_String;

  private void DispatchRefuseOthers(InvocationExpressionSyntax callInvocationExpressionSyntax, LocationInfo locationInfo)
  {
    PendingState pendingState = CurrentPendingState ?? PendingState.Unreadable(locationInfo);
    if (callInvocationExpressionSyntax.ArgumentList.Arguments.Count != 1)
    {
      Unreadable(locationInfo, "'RefuseOthers' needs a reason factory");
      return;
    }

    if (pendingState.HasRefuseOthers)
    {
      IllFormed(locationInfo, $"state '{pendingState.Name}' already declares RefuseOthers (a state has one default refusal; Build throws)");
      return;
    }

    pendingState.HasRefuseOthers = true;
    pendingState.RefuseOthersActivityModel = ReadActivity(callInvocationExpressionSyntax.ArgumentList.Arguments[0].Expression, ActivityRole.Behavior);
    pendingState.RefuseOthersLocationInfo = locationInfo;
  }

  private void DispatchMachineRefuseOthers(InvocationExpressionSyntax callInvocationExpressionSyntax, LocationInfo locationInfo)
  {
    if (callInvocationExpressionSyntax.ArgumentList.Arguments.Count != 1)
    {
      Unreadable(locationInfo, "'RefuseOthers' needs a reason factory");
      return;
    }

    if (HasMachineRefuseOthers)
    {
      IllFormed(locationInfo, "the machine already declares a machine-wide RefuseOthers (a machine has one default refusal; the call throws)");
      return;
    }

    HasMachineRefuseOthers = true;
    MachineRefuseOthersActivityModel = ReadActivity(callInvocationExpressionSyntax.ArgumentList.Arguments[0].Expression, ActivityRole.Behavior);
    MachineRefuseOthersLocationInfo = locationInfo;
  }

  private void DispatchSignals(IMethodSymbol methodSymbol, LocationInfo locationInfo)
  {
    foreach (ITypeSymbol typeSymbol in methodSymbol.TypeArguments)
    {
      if (typeSymbol is ITypeParameterSymbol or IErrorTypeSymbol)
      {
        Unreadable(locationInfo, $"the signal type '{typeSymbol.ToDisplayString()}' of Signals<...>() must be a concrete type");
        continue;
      }

      DeclaredSignals.Add((typeSymbol, locationInfo));
    }
  }

  private EquatableArray<RefusalModel> RefusalModelsOf(PendingState pendingState)
  {
    Compilation compilation = SemanticModel.Compilation;
    ImmutableArray<RefusalModel>.Builder modelsBuilder = ImmutableArray.CreateBuilder<RefusalModel>(pendingState.Refusals.Count);
    foreach ((ITypeSymbol typeSymbol, string? reason, ActivityModel? factoryActivityModel, LocationInfo locationInfo) in pendingState.Refusals)
    {
      int rank = pendingState.Refusals.Count(other => !SymbolEqualityComparer.Default.Equals(other.Type, typeSymbol) && IsSignalCompatible(compilation, typeSymbol, other.Type));
      modelsBuilder.Add(new RefusalModel(typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat), typeSymbol.Name, reason, rank, locationInfo, factoryActivityModel));
    }

    return new EquatableArray<RefusalModel>(modelsBuilder.MoveToImmutable());
  }

  private void ReportDeadRefusals(List<TransitionModel> transitions)
  {
    foreach (KeyValuePair<string, PendingState> keyValuePair in RefusalsByState)
    {
      foreach ((ITypeSymbol refusedTypeSymbol, string? _, ActivityModel? _, LocationInfo locationInfo) in keyValuePair.Value.Refusals)
      {
        TransitionModel? alwaysTransitionModel = transitions.FirstOrDefault(transitionModel => transitionModel.Source == keyValuePair.Key && IsAlwaysEnabledFor(transitionModel, refusedTypeSymbol));
        if (alwaysTransitionModel is not null)
        {
          string how = alwaysTransitionModel.IsElse ? "an Else transition" : "an unguarded transition";
          Diagnostics.Add(DiagnosticInfo.Create(RefusalDiagnostics.DeadRefusalDiagnosticDescriptor, locationInfo, MachineName, keyValuePair.Key, refusedTypeSymbol.Name, how, TriggerTypes[alwaysTransitionModel.TriggerId].Name));
        }
      }
    }
  }

  private void ReportUndecidedPairs(Dictionary<string, StateModel> byName, List<TransitionModel> transitions)
  {
    List<ITypeSymbol> universe = SignalUniverse(transitions);
    if (universe.Count == 0)
    {
      return;
    }

    foreach (StateModel stateModel in byName.Values)
    {
      if (stateModel.IsFinal || stateModel.IsComposite)
      {
        continue;
      }

      string[] undecided = universe
        .Where(signalTypeSymbol => !IsDecided(byName, transitions, stateModel, signalTypeSymbol))
        .Select(static signalTypeSymbol => signalTypeSymbol.Name)
        .ToArray();
      if (undecided.Length == 0)
      {
        continue;
      }

      Diagnostics.Add
      (
        DiagnosticInfo.Create
        (
          IsExhaustiveMachine ? RefusalDiagnostics.UndecidedPairInExhaustiveMachineDiagnosticDescriptor : RefusalDiagnostics.UndecidedPairDiagnosticDescriptor,
          stateModel.LocationInfo,
          MachineName,
          stateModel.Name,
          string.Join(", ", undecided)
        )
      );
    }

    if (!IsExhaustiveMachine)
    {
      return;
    }

    foreach (KeyValuePair<string, PendingState> keyValuePair in RefusalsByState)
    {
      if (keyValuePair.Value.RefuseOthersLocationInfo is LocationInfo locationInfo)
      {
        Diagnostics.Add
        (
          DiagnosticInfo.Create
          (
            RefusalDiagnostics.RefuseOthersWeakensProofDiagnosticDescriptor,
            locationInfo,
            MachineName,
            $"state '{keyValuePair.Key}'",
            ".Exhaustive() no longer catches a pair forgotten in that state or in the states inside it"
          )
        );
      }
    }

    if (MachineRefuseOthersLocationInfo is LocationInfo machineWideLocationInfo)
    {
      Diagnostics.Add
      (
        DiagnosticInfo.Create
        (
          RefusalDiagnostics.RefuseOthersWeakensProofDiagnosticDescriptor,
          machineWideLocationInfo,
          MachineName,
          "the machine (machine-wide)",
          ".Exhaustive() is satisfied for every state by this machine-wide fallback, not by per-state decisions: it proves " +
          "nothing per (state, signal) pair, and a pair forgotten in any state is refused instead of reported"
        )
      );
    }
  }

  private List<ITypeSymbol> SignalUniverse(List<TransitionModel> transitions)
  {
    List<ITypeSymbol> universe = [];
    IEnumerable<ITypeSymbol> mentioned = transitions
      .Where(static transitionModel => transitionModel.IsSignalRow && transitionModel.TriggerId >= 0)
      .Select(transitionModel => TriggerTypes[transitionModel.TriggerId])
      .Concat(DeferredTypesByState.Values.SelectMany(static deferred => deferred.Select(static entry => entry.Type)))
      .Concat(RefusalsByState.Values.SelectMany(static pendingState => pendingState.Refusals.Select(static refusal => refusal.Type)))
      .Concat(DeclaredSignals.Select(static declared => declared.Type));
    foreach (ITypeSymbol typeSymbol in mentioned)
    {
      bool isRecord = typeSymbol.ContainingNamespace?.ToDisplayString() == RamaniNamespace
        && typeSymbol.Name is "InvariantViolated" or "DoActivityCompleted" or "DoActivityFaulted";
      if (!isRecord && !universe.Any(existingTypeSymbol => SymbolEqualityComparer.Default.Equals(existingTypeSymbol, typeSymbol)))
      {
        universe.Add(typeSymbol);
      }
    }

    return universe;
  }

  private bool IsDecided(Dictionary<string, StateModel> byName, List<TransitionModel> transitions, StateModel stateModel, ITypeSymbol signalTypeSymbol)
  {
    if (HasMachineRefuseOthers)
    {
      return true;
    }

    Compilation compilation = SemanticModel.Compilation;
    for (StateModel? levelStateModel = stateModel; levelStateModel is not null; levelStateModel = levelStateModel.Parent is string parent && byName.TryGetValue(parent, out StateModel? containerStateModel) ? containerStateModel : null)
    {
      string name = levelStateModel.Name;
      if (RefusalsByState.TryGetValue(name, out PendingState? pendingState)
        && (pendingState.HasRefuseOthers || pendingState.Refusals.Any(refusal => Matches(compilation, signalTypeSymbol, refusal.Type))))
      {
        return true;
      }

      if (DeferredTypesByState.TryGetValue(name, out List<(ITypeSymbol Type, LocationInfo Location)>? deferred)
        && deferred.Any(entry => Matches(compilation, signalTypeSymbol, entry.Type)))
      {
        return true;
      }

      if (transitions.Any(transitionModel => transitionModel.Source == name && IsAlwaysEnabledFor(transitionModel, signalTypeSymbol)))
      {
        return true;
      }
    }

    return false;
  }

  private bool IsAlwaysEnabledFor(TransitionModel transitionModel, ITypeSymbol signalTypeSymbol) =>
    transitionModel.IsSignalRow
    && transitionModel.TriggerId >= 0
    && (transitionModel.IsUnguarded || transitionModel.IsElse)
    && Matches(SemanticModel.Compilation, signalTypeSymbol, TriggerTypes[transitionModel.TriggerId]);

  private static bool Matches(Compilation compilation, ITypeSymbol signalTypeSymbol, ITypeSymbol listedTypeSymbol) =>
    SymbolEqualityComparer.Default.Equals(signalTypeSymbol, listedTypeSymbol) || IsSignalCompatible(compilation, signalTypeSymbol, listedTypeSymbol);
}
