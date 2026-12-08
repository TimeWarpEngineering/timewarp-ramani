#region Purpose
// Reads the refusals of a state and the machine's exhaustiveness opt-in (task 008), and runs the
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
// SM027 / SM028 / SM029 (task 008).
//
// SignalUniverse:
// The inferred universe (signal rows, deferrals, refusals) plus the declared one, without the
// machine's own records (InvariantViolated, DoActivityCompleted, DoActivityFaulted).
//
// IsDecided:
// A pair is decided when the state or a container has an always-enabled group, a deferral, an
// explicit refusal on the signal's type or a supertype, or a RefuseOthers; or when the machine has a
// machine-wide RefuseOthers (task 012), which decides every pair.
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
  private ActivityModel? MachineRefuseOthers;
  private LocationInfo? MachineRefuseOthersLocation;

  private void DispatchRefuse(InvocationExpressionSyntax call, IMethodSymbol method, LocationInfo location)
  {
    PendingState state = CurrentState ?? PendingState.Unreadable(location);
    ITypeSymbol signalType = method.TypeArguments[0];
    if (signalType is ITypeParameterSymbol or IErrorTypeSymbol)
    {
      Unreadable(location, $"the signal type '{signalType.ToDisplayString()}' of Refuse<TSignal>(reason) must be a concrete type");
      return;
    }

    if (state.Refusals.Any(refusal => SymbolEqualityComparer.Default.Equals(refusal.Type, signalType)))
    {
      IllFormed(location, $"state '{state.Name}' already refuses {signalType.Name} (a state lists each refused signal type once; Build throws)");
      return;
    }

    if (state.Deferred.Any(deferred => SymbolEqualityComparer.Default.Equals(deferred.Type, signalType)))
    {
      IllFormed(location, $"state '{state.Name}' defers {signalType.Name} and cannot also refuse it (a deferred signal is kept, a refused one is consumed; Build throws)");
      return;
    }

    SeparatedSyntaxList<ArgumentSyntax> arguments = call.ArgumentList.Arguments;
    if (IsConstantRefuse(method))
    {
      string? reason = arguments.Count == 1
        && SemanticModel.GetConstantValue(arguments[0].Expression, CancellationToken) is { HasValue: true, Value: string text }
        && text.Length > 0
          ? text
          : null;
      if (reason is null)
      {
        Unreadable(arguments.Count == 1 ? LocationInfo.From(arguments[0].Expression) : location, "the reason of Refuse<TSignal>(reason) must be a non-empty compile-time constant string");
        return;
      }

      state.Refusals.Add((signalType, reason, null, location));
      return;
    }

    if (arguments.Count != 1)
    {
      Unreadable(location, "'Refuse<TSignal>' needs a reason factory");
      return;
    }

    ActivityModel? factory = ReadActivity(arguments[0].Expression, ActivityRole.Behavior);
    if (factory is null)
    {
      return;
    }

    state.Refusals.Add((signalType, null, factory, location));
  }

  private static bool IsConstantRefuse(IMethodSymbol method) =>
    method.Parameters.Length == 1 && method.Parameters[0].Type.SpecialType == SpecialType.System_String;

  private void DispatchRefuseOthers(InvocationExpressionSyntax call, LocationInfo location)
  {
    PendingState state = CurrentState ?? PendingState.Unreadable(location);
    if (call.ArgumentList.Arguments.Count != 1)
    {
      Unreadable(location, "'RefuseOthers' needs a reason factory");
      return;
    }

    if (state.HasRefuseOthers)
    {
      IllFormed(location, $"state '{state.Name}' already declares RefuseOthers (a state has one default refusal; Build throws)");
      return;
    }

    state.HasRefuseOthers = true;
    state.RefuseOthers = ReadActivity(call.ArgumentList.Arguments[0].Expression, ActivityRole.Behavior);
    state.RefuseOthersLocation = location;
  }

  private void DispatchMachineRefuseOthers(InvocationExpressionSyntax call, LocationInfo location)
  {
    if (call.ArgumentList.Arguments.Count != 1)
    {
      Unreadable(location, "'RefuseOthers' needs a reason factory");
      return;
    }

    if (HasMachineRefuseOthers)
    {
      IllFormed(location, "the machine already declares a machine-wide RefuseOthers (a machine has one default refusal; the call throws)");
      return;
    }

    HasMachineRefuseOthers = true;
    MachineRefuseOthers = ReadActivity(call.ArgumentList.Arguments[0].Expression, ActivityRole.Behavior);
    MachineRefuseOthersLocation = location;
  }

  private void DispatchSignals(IMethodSymbol method, LocationInfo location)
  {
    foreach (ITypeSymbol type in method.TypeArguments)
    {
      if (type is ITypeParameterSymbol or IErrorTypeSymbol)
      {
        Unreadable(location, $"the signal type '{type.ToDisplayString()}' of Signals<...>() must be a concrete type");
        continue;
      }

      DeclaredSignals.Add((type, location));
    }
  }

  private EquatableArray<RefusalModel> RefusalModelsOf(PendingState state)
  {
    Compilation compilation = SemanticModel.Compilation;
    ImmutableArray<RefusalModel>.Builder models = ImmutableArray.CreateBuilder<RefusalModel>(state.Refusals.Count);
    foreach ((ITypeSymbol type, string? reason, ActivityModel? factory, LocationInfo location) in state.Refusals)
    {
      int rank = state.Refusals.Count(other => !SymbolEqualityComparer.Default.Equals(other.Type, type) && IsSignalCompatible(compilation, type, other.Type));
      models.Add(new RefusalModel(type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat), type.Name, reason, rank, location, factory));
    }

    return new EquatableArray<RefusalModel>(models.MoveToImmutable());
  }

  private void ReportDeadRefusals(List<TransitionModel> transitions)
  {
    foreach (KeyValuePair<string, PendingState> entry in RefusalsByState)
    {
      foreach ((ITypeSymbol refused, string? _, ActivityModel? _, LocationInfo location) in entry.Value.Refusals)
      {
        TransitionModel? always = transitions.FirstOrDefault(transition => transition.Source == entry.Key && IsAlwaysEnabledFor(transition, refused));
        if (always is not null)
        {
          string how = always.IsElse ? "an Else transition" : "an unguarded transition";
          Diagnostics.Add(DiagnosticInfo.Create(RefusalDiagnostics.DeadRefusal, location, MachineName, entry.Key, refused.Name, how, TriggerTypes[always.TriggerId].Name));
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

    foreach (StateModel state in byName.Values)
    {
      if (state.IsFinal || state.IsComposite)
      {
        continue;
      }

      string[] undecided = universe
        .Where(signal => !IsDecided(byName, transitions, state, signal))
        .Select(static signal => signal.Name)
        .ToArray();
      if (undecided.Length == 0)
      {
        continue;
      }

      Diagnostics.Add
      (
        DiagnosticInfo.Create
        (
          IsExhaustiveMachine ? RefusalDiagnostics.UndecidedPairInExhaustiveMachine : RefusalDiagnostics.UndecidedPair,
          state.Location,
          MachineName,
          state.Name,
          string.Join(", ", undecided)
        )
      );
    }

    if (!IsExhaustiveMachine)
    {
      return;
    }

    foreach (KeyValuePair<string, PendingState> entry in RefusalsByState)
    {
      if (entry.Value.RefuseOthersLocation is LocationInfo location)
      {
        Diagnostics.Add
        (
          DiagnosticInfo.Create
          (
            RefusalDiagnostics.RefuseOthersWeakensProof,
            location,
            MachineName,
            $"state '{entry.Key}'",
            ".Exhaustive() no longer catches a pair forgotten in that state or in the states inside it"
          )
        );
      }
    }

    if (MachineRefuseOthersLocation is LocationInfo machineWide)
    {
      Diagnostics.Add
      (
        DiagnosticInfo.Create
        (
          RefusalDiagnostics.RefuseOthersWeakensProof,
          machineWide,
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
      .Where(static transition => transition.IsSignalRow && transition.TriggerId >= 0)
      .Select(transition => TriggerTypes[transition.TriggerId])
      .Concat(DeferredTypesByState.Values.SelectMany(static deferred => deferred.Select(static entry => entry.Type)))
      .Concat(RefusalsByState.Values.SelectMany(static state => state.Refusals.Select(static refusal => refusal.Type)))
      .Concat(DeclaredSignals.Select(static declared => declared.Type));
    foreach (ITypeSymbol type in mentioned)
    {
      bool isRecord = type.ContainingNamespace?.ToDisplayString() == RamaniNamespace
        && type.Name is "InvariantViolated" or "DoActivityCompleted" or "DoActivityFaulted";
      if (!isRecord && !universe.Any(existing => SymbolEqualityComparer.Default.Equals(existing, type)))
      {
        universe.Add(type);
      }
    }

    return universe;
  }

  private bool IsDecided(Dictionary<string, StateModel> byName, List<TransitionModel> transitions, StateModel state, ITypeSymbol signal)
  {
    if (HasMachineRefuseOthers)
    {
      return true;
    }

    Compilation compilation = SemanticModel.Compilation;
    for (StateModel? level = state; level is not null; level = level.Parent is string parent && byName.TryGetValue(parent, out StateModel? container) ? container : null)
    {
      string name = level.Name;
      if (RefusalsByState.TryGetValue(name, out PendingState? pending)
        && (pending.HasRefuseOthers || pending.Refusals.Any(refusal => Matches(compilation, signal, refusal.Type))))
      {
        return true;
      }

      if (DeferredTypesByState.TryGetValue(name, out List<(ITypeSymbol Type, LocationInfo Location)>? deferred)
        && deferred.Any(entry => Matches(compilation, signal, entry.Type)))
      {
        return true;
      }

      if (transitions.Any(transition => transition.Source == name && IsAlwaysEnabledFor(transition, signal)))
      {
        return true;
      }
    }

    return false;
  }

  private bool IsAlwaysEnabledFor(TransitionModel transition, ITypeSymbol signal) =>
    transition.IsSignalRow
    && transition.TriggerId >= 0
    && (transition.IsUnguarded || transition.IsElse)
    && Matches(SemanticModel.Compilation, signal, TriggerTypes[transition.TriggerId]);

  private static bool Matches(Compilation compilation, ITypeSymbol signal, ITypeSymbol listed) =>
    SymbolEqualityComparer.Default.Equals(signal, listed) || IsSignalCompatible(compilation, signal, listed);
}
