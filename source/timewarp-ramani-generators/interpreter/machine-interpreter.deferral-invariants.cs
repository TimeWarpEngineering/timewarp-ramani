#region Purpose
// Reads the deferrals, invariants and violation rows of a state, and the end-of-chain
// dead-deferral check.
#endregion
#region Design
// Phase 4: `.Defer<T>()` (a concrete signal type per state; a second one of a type is
// SM023), `.Invariant(condition, name)` (the condition read like a guard but reported as SM020; the
// name a constant, unique in the state, else SM023), `.OnViolation()` (a transition on
// InvariantViolated, IsViolation; an internal, local, choice, junction or exit point target is SM023) and
// `.OnCompletion()` (a transition with no trigger, TriggerId -1, read through the fifth builder type,
// CompletionTransitionBuilder). Like SM005, calls that do not bind name the UML rule: `.On<T>()` on a
// completion builder and a two-parameter completion guard are SM015, `.Invariant` after a
// machine-level Initial or Final or on a choice or junction builder is SM019. SM014 (a deferral that
// an always-enabled transition group of the same state on that type or a supertype makes dead) needs
// signal-type conversions, so it is reported here at the end of the chain.
//
// ReportUnraisedViolations:
// Warn once per source when neither the state nor its descendants declare an invariant.
// Skip incomplete models because an unreadable invariant would make a live handler look dead.
//
// DispatchOnViolation:
// `.OnViolation()` is a transition on InvariantViolated, raised by the machine itself.
//
// DispatchDefer:
// `.Defer<TSignal>()`. A second deferral of one type in a state is SM023 (Build throws).
//
// DispatchInvariant:
// `.Invariant(condition, name)`. The condition is read like a guard (SM020 otherwise) and
// the name is a compile-time constant; a second invariant with one name in a state is SM023.
//
// InvariantHostOf:
// SM019: `.Invariant` after a machine-level Initial or Final, or on a choice or junction builder,
// does not bind. Returns what the invariant was attached to, or null for any other unbound call.
//
// ReportDeadDeferrals:
// SM014: a deferral that can never take effect. Dispatch fires an enabled transition of a
// state before it consults the state's deferral (StateBuilder Design), so a state that defers D and
// has a transition group on D, or on a type D converts to, that is always enabled (an unguarded row
// or an Else row) never defers D. An Else into a junction counts too: a junction is emitted only when
// it is exhaustive (an else branch or a constant-true branch, else SM006), so its Select always
// succeeds. Guarded rows only: the deferral is the fallback when every guard is false, which is legal
// (14.2.3.4.4 override option).
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed partial class MachineInterpreter
{
  private void DispatchOnViolation(IMethodSymbol methodSymbol, LocationInfo locationInfo)
  {
    ReportOpenTransition();
    PendingState pendingState = CurrentPendingState ?? PendingState.Unreadable(locationInfo);
    ITypeSymbol signalTypeSymbol = ((INamedTypeSymbol)methodSymbol.ReturnType).TypeArguments[2];
    int triggerId = TriggerTypes.FindIndex(existingTypeSymbol => SymbolEqualityComparer.Default.Equals(existingTypeSymbol, signalTypeSymbol));
    if (triggerId < 0)
    {
      triggerId = TriggerTypes.Count;
      TriggerTypes.Add(signalTypeSymbol);
    }

    CurrentPendingTransition = new PendingTransition(pendingState.Name ?? string.Empty, signalTypeSymbol, triggerId, locationInfo)
    {
      IsReadable = pendingState.Name is not null,
      IsViolation = true,
    };
  }

  private void ReportUnraisedViolations(Dictionary<string, StateModel> byName, List<TransitionModel> transitions)
  {
    if (Diagnostics.Any(static diagnosticInfo => RamaniDiagnostics.SeverityOf(diagnosticInfo) == DiagnosticSeverity.Error))
    {
      return;
    }

    HashSet<string> checkedSources = new(StringComparer.Ordinal);
    foreach (TransitionModel transitionModel in transitions)
    {
      if (!transitionModel.IsViolation || !checkedSources.Add(transitionModel.Source))
      {
        continue;
      }

      bool canViolate = byName.Values.Any
      (
        stateModel => stateModel.InvariantsEquatableArray.Length > 0 && (stateModel.Name == transitionModel.Source || IsInside(byName, stateModel.Name, transitionModel.Source))
      );
      if (!canViolate)
      {
        Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.ViolationNeverRaisedDiagnosticDescriptor, transitionModel.LocationInfo, MachineName, transitionModel.Source));
      }
    }
  }

  private void DispatchDefer(IMethodSymbol methodSymbol, LocationInfo locationInfo)
  {
    PendingState pendingState = CurrentPendingState ?? PendingState.Unreadable(locationInfo);
    ITypeSymbol signalTypeSymbol = methodSymbol.TypeArguments[0];
    if (signalTypeSymbol is ITypeParameterSymbol or IErrorTypeSymbol)
    {
      Unreadable(locationInfo, $"the signal type '{signalTypeSymbol.ToDisplayString()}' of Defer<TSignal>() must be a concrete type");
      return;
    }

    if (pendingState.Deferred.Any(deferred => SymbolEqualityComparer.Default.Equals(deferred.Type, signalTypeSymbol)))
    {
      IllFormed(locationInfo, $"state '{pendingState.Name}' already defers {signalTypeSymbol.Name} (UML 2.5.1 14.5.9 deferrableTrigger: each trigger is listed once)");
      return;
    }

    if (pendingState.Refusals.Any(refusal => SymbolEqualityComparer.Default.Equals(refusal.Type, signalTypeSymbol)))
    {
      IllFormed(locationInfo, $"state '{pendingState.Name}' refuses {signalTypeSymbol.Name} and cannot also defer it (a deferred signal is kept, a refused one is consumed; Build throws)");
      return;
    }

    pendingState.Deferred.Add((signalTypeSymbol, locationInfo));
  }

  private void DispatchInvariant(InvocationExpressionSyntax callInvocationExpressionSyntax, LocationInfo locationInfo)
  {
    PendingState pendingState = CurrentPendingState ?? PendingState.Unreadable(locationInfo);
    SeparatedSyntaxList<ArgumentSyntax> argumentsSeparatedSyntaxList = callInvocationExpressionSyntax.ArgumentList.Arguments;
    if (argumentsSeparatedSyntaxList.Count != 2)
    {
      Unreadable(locationInfo, "'Invariant' needs a condition and a name");
      return;
    }

    ActivityModel? conditionActivityModel = ReadActivity(argumentsSeparatedSyntaxList[0].Expression, ActivityRole.Invariant);
    string? name = SemanticModel.GetConstantValue(argumentsSeparatedSyntaxList[1].Expression, CancellationToken) is { HasValue: true, Value: string text } && text.Length > 0
      ? text
      : null;
    if (name is null)
    {
      Unreadable(LocationInfo.From(argumentsSeparatedSyntaxList[1].Expression), $"the invariant name '{argumentsSeparatedSyntaxList[1].Expression}' must be a non-empty compile-time constant string");
      return;
    }

    if (pendingState.Invariants.Any(existingInvariantModel => existingInvariantModel.Name == name))
    {
      IllFormed(locationInfo, $"state '{pendingState.Name}' already has an invariant named '{name}' (invariant names are unique in a state, so a violation names one)");
      return;
    }

    if (conditionActivityModel is not null)
    {
      pendingState.Invariants.Add(new InvariantModel(name, conditionActivityModel, locationInfo));
    }
  }

  private string? InvariantHostOf(InvocationExpressionSyntax callInvocationExpressionSyntax, string? previousCall)
  {
    if (ReceiverIsBuilder(callInvocationExpressionSyntax, PseudostateBuilderName))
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

  private void ReportDeadDeferrals(List<TransitionModel> transitions)
  {
    Compilation compilation = SemanticModel.Compilation;
    foreach (KeyValuePair<string, List<(ITypeSymbol Type, LocationInfo Location)>> keyValuePair in DeferredTypesByState)
    {
      foreach ((ITypeSymbol deferredTypeSymbol, LocationInfo locationInfo) in keyValuePair.Value)
      {
        TransitionModel? alwaysTransitionModel = transitions.FirstOrDefault
        (
          transitionModel => transitionModel.Source == keyValuePair.Key
            && transitionModel.IsSignalRow
            && (transitionModel.IsUnguarded || transitionModel.IsElse)
            && (SymbolEqualityComparer.Default.Equals(TriggerTypes[transitionModel.TriggerId], deferredTypeSymbol)
              || IsSignalCompatible(compilation, deferredTypeSymbol, TriggerTypes[transitionModel.TriggerId]))
        );
        if (alwaysTransitionModel is not null)
        {
          string handled = TriggerTypes[alwaysTransitionModel.TriggerId].Name;
          string how = alwaysTransitionModel.IsElse ? "an Else transition" : "an unguarded transition";
          Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.DeadDeferralDiagnosticDescriptor, locationInfo, MachineName, keyValuePair.Key, deferredTypeSymbol.Name, how, handled));
        }
      }
    }
  }
}
