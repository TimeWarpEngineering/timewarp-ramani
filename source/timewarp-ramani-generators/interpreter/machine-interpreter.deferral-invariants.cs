#region Purpose
// Reads the deferrals, invariants and violation rows of a state, and the end-of-chain
// dead-deferral check.
#endregion
#region Design
// Phase 4: `.Defer<T>()` (a concrete signal type per state; a second one of a type is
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

    if (state.Refusals.Any(refusal => SymbolEqualityComparer.Default.Equals(refusal.Type, signalType)))
    {
      IllFormed(location, $"state '{state.Name}' refuses {signalType.Name} and cannot also defer it (a deferred signal is kept, a refused one is consumed; Build throws)");
      return;
    }

    state.Deferred.Add((signalType, location));
  }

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
}
