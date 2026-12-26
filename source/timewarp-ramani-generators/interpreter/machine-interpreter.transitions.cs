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
    if (CurrentPendingTransition is not PendingTransition openPendingTransition)
    {
      return;
    }

    CurrentPendingTransition = null;
    IllFormed
    (
      openPendingTransition.LocationInfo,
      $"the transition on {openPendingTransition.TriggerName} in state '{openPendingTransition.Source}' is not completed with .Done(); " +
      "Build throws, because a transition without it is not part of the machine"
    );
  }

  private void DispatchOn(IMethodSymbol methodSymbol, LocationInfo locationInfo)
  {
    ReportOpenTransition();
    ITypeSymbol signalTypeSymbol = methodSymbol.TypeArguments[0];
    PendingState pendingState = CurrentPendingState ?? PendingState.Unreadable(locationInfo);
    if (signalTypeSymbol is ITypeParameterSymbol or IErrorTypeSymbol)
    {
      Unreadable(locationInfo, $"the signal type '{signalTypeSymbol.ToDisplayString()}' of On<TSignal>() must be a concrete type");
      CurrentPendingTransition = new PendingTransition(pendingState.Name ?? string.Empty, signalTypeSymbol, -1, locationInfo) { IsReadable = false };
      return;
    }

    if (signalTypeSymbol.ContainingNamespace?.ToDisplayString() == RamaniNamespace && signalTypeSymbol.Name is "DoActivityFaulted" or "DoActivityCompleted")
    {
      IllFormed
      (
        locationInfo,
        $"state '{pendingState.Name}' declares .On<{signalTypeSymbol.Name}>(); the pump's own records are not signals a transition takes. " +
        "Use .OnFault<TException>() for a doActivity that throws and .OnCompletion() for one that completes (Build throws)"
      );
      CurrentPendingTransition = new PendingTransition(pendingState.Name ?? string.Empty, signalTypeSymbol, -1, locationInfo) { IsReadable = false };
      return;
    }

    int triggerId = GetOrAddTriggerId(signalTypeSymbol);

    CurrentPendingTransition = new PendingTransition(pendingState.Name ?? string.Empty, signalTypeSymbol, triggerId, locationInfo)
    {
      IsReadable = pendingState.Name is not null,
      IsViolation = signalTypeSymbol is INamedTypeSymbol { MetadataName: "InvariantViolated", ContainingType: null }
        && signalTypeSymbol.ContainingNamespace?.ToDisplayString() == RamaniNamespace,
    };
  }

  private void DispatchOnCompletion(LocationInfo locationInfo)
  {
    ReportOpenTransition();
    PendingState pendingState = CurrentPendingState ?? PendingState.Unreadable(locationInfo);
    CurrentPendingTransition = new PendingTransition(pendingState.Name ?? string.Empty, signalTypeSymbol: null, triggerId: -1, locationInfo)
    {
      IsReadable = pendingState.Name is not null,
      IsCompletion = true,
    };
  }

  private void DispatchGoTo(InvocationExpressionSyntax callInvocationExpressionSyntax, LocationInfo locationInfo, bool isLocal = false)
  {
    if (CurrentPendingTransition is not PendingTransition pendingTransition)
    {
      return;
    }

    (string Name, string Value)? target = ReadState(callInvocationExpressionSyntax);
    if (IsSecondTarget(pendingTransition, locationInfo))
    {
      return;
    }

    pendingTransition.HasTarget = true;
    pendingTransition.Target = target?.Name;
    pendingTransition.TargetLocationInfo = locationInfo;
    pendingTransition.IsLocal = isLocal;
    pendingTransition.IsReadable &= target is not null;
  }

  private void DispatchGoToHistory(InvocationExpressionSyntax callInvocationExpressionSyntax, LocationInfo locationInfo)
  {
    if (CurrentPendingTransition is not PendingTransition pendingTransition)
    {
      return;
    }

    (string Name, string Value)? target = ReadState(callInvocationExpressionSyntax);
    if (IsSecondTarget(pendingTransition, locationInfo))
    {
      return;
    }

    pendingTransition.HasTarget = true;
    pendingTransition.Target = target?.Name;
    pendingTransition.TransitionTargetKind = TransitionTargetKind.History;
    pendingTransition.TargetLocationInfo = locationInfo;
    pendingTransition.IsReadable &= target is not null;
  }

  private void DispatchInternal(LocationInfo locationInfo)
  {
    if (CurrentPendingTransition is not PendingTransition pendingTransition || IsSecondTarget(pendingTransition, locationInfo))
    {
      return;
    }

    pendingTransition.HasTarget = true;
    pendingTransition.IsInternal = true;
    pendingTransition.Target = pendingTransition.Source;
    pendingTransition.TargetLocationInfo = locationInfo;
  }

  private int GetOrAddTriggerId(ITypeSymbol signalTypeSymbol)
  {
    int triggerId = TriggerTypes.FindIndex(existingTypeSymbol => SymbolEqualityComparer.Default.Equals(existingTypeSymbol, signalTypeSymbol));
    if (triggerId < 0)
    {
      triggerId = TriggerTypes.Count;
      TriggerTypes.Add(signalTypeSymbol);
    }

    return triggerId;
  }

  private void DispatchGoToPseudostate(InvocationExpressionSyntax callInvocationExpressionSyntax, LocationInfo locationInfo, TransitionTargetKind transitionTargetKind)
  {
    if (CurrentPendingTransition is not PendingTransition pendingTransition)
    {
      return;
    }

    string? name = ReadName(callInvocationExpressionSyntax, transitionTargetKind == TransitionTargetKind.ExitPoint ? "exit point name" : "pseudostate name");
    if (IsSecondTarget(pendingTransition, locationInfo))
    {
      return;
    }

    pendingTransition.HasTarget = true;
    pendingTransition.Target = name;
    pendingTransition.TransitionTargetKind = transitionTargetKind;
    pendingTransition.TargetLocationInfo = locationInfo;
    pendingTransition.IsReadable &= name is not null;
  }

  private bool IsSecondTarget(PendingTransition pendingTransition, LocationInfo locationInfo)
  {
    if (!pendingTransition.HasTarget)
    {
      return false;
    }

    string existing = pendingTransition.IsInternal ? "is internal" : $"already targets '{pendingTransition.Target}'";
    IllFormed
    (
      locationInfo,
      $"the transition on {pendingTransition.TriggerName} {existing} " +
      "(UML 2.5.1 14.2.3.8: a Transition has a single target Vertex)"
    );
    return true;
  }

  private void DispatchWhen(InvocationExpressionSyntax callInvocationExpressionSyntax, LocationInfo locationInfo)
  {
    if (CurrentPendingTransition is not PendingTransition pendingTransition)
    {
      return;
    }

    ExpressionSyntax? guardArgumentExpressionSyntax = ReadSingleArgument(callInvocationExpressionSyntax);
    if (pendingTransition.IsCompletion && guardArgumentExpressionSyntax is ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters.Count: > 1 })
    {
      Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.CompletionWithTriggerDiagnosticDescriptor, locationInfo, MachineName, $"When({guardArgumentExpressionSyntax})"));
      IsStopped = true;
      return;
    }

    ActivityModel? guardActivityModel = guardArgumentExpressionSyntax is ExpressionSyntax argumentExpressionSyntax ? ReadActivity(argumentExpressionSyntax, ActivityRole.Guard) : null;
    if (IsSecondGuard(pendingTransition, locationInfo))
    {
      return;
    }

    pendingTransition.HasGuard = true;
    pendingTransition.GuardActivityModel = guardActivityModel;
    pendingTransition.IsReadable &= guardActivityModel is not null;
  }

  private void DispatchElse(LocationInfo locationInfo)
  {
    if (CurrentPendingTransition is not PendingTransition pendingTransition || IsSecondGuard(pendingTransition, locationInfo))
    {
      return;
    }

    pendingTransition.HasGuard = true;
    pendingTransition.IsElse = true;
  }

  private bool IsSecondGuard(PendingTransition pendingTransition, LocationInfo locationInfo)
  {
    if (!pendingTransition.HasGuard)
    {
      return false;
    }

    IllFormed(locationInfo, $"the transition on {pendingTransition.TriggerName} already has a guard (UML 2.5.1 Figure 14.1 guard 0..1)");
    return true;
  }

  private void DispatchEffect(InvocationExpressionSyntax callInvocationExpressionSyntax, LocationInfo locationInfo)
  {
    if (CurrentPendingTransition is not PendingTransition pendingTransition)
    {
      return;
    }

    ActivityModel? effectActivityModel = ReadBehavior(callInvocationExpressionSyntax);
    if (pendingTransition.HasEffect)
    {
      IllFormed
      (
        locationInfo,
        $"the transition on {pendingTransition.TriggerName} already has an effect (UML 2.5.1 Figure 14.1 effect 0..1)"
      );
      return;
    }

    pendingTransition.HasEffect = true;
    pendingTransition.EffectActivityModel = effectActivityModel;
  }

  private void DispatchTransitionDone(LocationInfo locationInfo)
  {
    if (CurrentPendingTransition is not PendingTransition pendingTransition)
    {
      return;
    }

    CurrentPendingTransition = null;
    if (!pendingTransition.HasTarget)
    {
      IllFormed
      (
        locationInfo,
        $"the transition on {pendingTransition.TriggerName} has no target; call .GoTo(state), .GoToLocal(state), .GoToHistory(state), " +
        ".Internal(), .GoToChoice(name), .GoToJunction(name) or .ExitVia(name) (UML 2.5.1 14.2.3.8: a Transition terminates on a single target Vertex)"
      );
      return;
    }

    if (pendingTransition.TransitionTargetKind == TransitionTargetKind.ExitPoint && (pendingTransition.IsViolation || pendingTransition.FaultTypeSymbol is not null))
    {
      string kind = pendingTransition.IsViolation ? "violation" : "fault";
      IllFormed(locationInfo, $"the {kind} transition of state '{pendingTransition.Source}' cannot target an exit point with .ExitVia(name) (Build throws)");
      return;
    }

    if (pendingTransition.IsViolation && (pendingTransition.IsInternal || pendingTransition.IsLocal || pendingTransition.TransitionTargetKind is TransitionTargetKind.Choice or TransitionTargetKind.Junction))
    {
      IllFormed
      (
        locationInfo,
        $"the violation transition of state '{pendingTransition.Source}' must leave it with .GoTo(state) or .GoToHistory(state); internal, local, " +
        "choice and junction targets are not supported, because the state may not have been entered (Build throws)"
      );
      return;
    }

    if (pendingTransition.FaultTypeSymbol is not null && pendingTransition.IsElse)
    {
      IllFormed
      (
        locationInfo,
        $"the fault transition of state '{pendingTransition.Source}' on {pendingTransition.FaultTypeSymbol.Name} uses .Else(); declare the fallback " +
        "as a less specific .OnFault<TException>() or .OnFault() instead (Build throws)"
      );
      return;
    }

    if (pendingTransition.IsReadable)
    {
      CurrentPendingState?.Transitions.Add(pendingTransition);
    }
  }
}
