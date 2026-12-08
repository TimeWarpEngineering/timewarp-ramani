#region Purpose
// Reads transitions: On, OnCompletion, the GoTo targets, Internal, When, Else and Effect, and
// completes each transition when the next call starts another.
#endregion

#region Design
// ReportOpenTransition:
// SM023 for a transition still open when the lambda's chain ends, or when a later `.On` in the same
// configure block starts another: Build throws, because the open one was never added.
//
// DispatchOnCompletion:
// `.OnCompletion()` starts a completion transition: no trigger (TriggerId -1).
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed partial class MachineInterpreter
{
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
}
