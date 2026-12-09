#region Purpose
// Dispatches one builder call of the chain, by the builder type and method it binds to, to its
// model-building step, and reports the calls that are ill formed where they stand.
#endregion

#region Design
// Dispatch:
// SM015 and SM019 name the UML rule for calls that do not bind, like SM005.
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed partial class MachineInterpreter
{
  private void Dispatch(InvocationExpressionSyntax callInvocationExpressionSyntax)
  {
    LocationInfo locationInfo = CallLocation(callInvocationExpressionSyntax);
    string name = MethodName(callInvocationExpressionSyntax);
    string? previousCall = PreviousCall;
    PreviousCall = null;
    IMethodSymbol? resolvedMethodSymbol = ResolveCall(callInvocationExpressionSyntax);
    if (resolvedMethodSymbol is null && PlainMethodName(callInvocationExpressionSyntax) == "History" && ReceiverIsBuilder(callInvocationExpressionSyntax, MachineBuilderName))
    {
      Diagnostics.Add
      (
        DiagnosticInfo.Create
        (
          RamaniDiagnostics.HistoryOutsideCompositeDiagnosticDescriptor,
          locationInfo,
          MachineName,
          "the top region of the machine"
        )
      );
      IsStopped = true;
      return;
    }

    if (resolvedMethodSymbol is null && PlainMethodName(callInvocationExpressionSyntax) == "On" && ReceiverIsBuilder(callInvocationExpressionSyntax, CompletionTransitionBuilderName))
    {
      Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.CompletionWithTriggerDiagnosticDescriptor, locationInfo, MachineName, name));
      IsStopped = true;
      return;
    }

    if (resolvedMethodSymbol is null && PlainMethodName(callInvocationExpressionSyntax) == "Invariant" && InvariantHostOf(callInvocationExpressionSyntax, previousCall) is string host)
    {
      Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.InvariantOnPseudostateOrFinalDiagnosticDescriptor, locationInfo, MachineName, host));
      IsStopped = true;
      return;
    }

    if (resolvedMethodSymbol is null && previousCall == $"{StateBuilderName}.Initial" && PlainMethodName(callInvocationExpressionSyntax) is "When" or "Else")
    {
      Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.InitialWithGuardOrTriggerDiagnosticDescriptor, locationInfo, MachineName, "guard", name));
      IsStopped = true;
      return;
    }

    if (resolvedMethodSymbol is null && previousCall == $"{MachineBuilderName}.Initial" && PlainMethodName(callInvocationExpressionSyntax) is "When" or "Else" or "On")
    {
      bool isTrigger = PlainMethodName(callInvocationExpressionSyntax) == "On";
      Diagnostics.Add
      (
        DiagnosticInfo.Create
        (
          RamaniDiagnostics.InitialWithGuardOrTriggerDiagnosticDescriptor,
          locationInfo,
          MachineName,
          isTrigger ? "trigger" : "guard",
          name
        )
      );
      IsStopped = true;
      return;
    }

    if (resolvedMethodSymbol is not IMethodSymbol methodSymbol
      || methodSymbol.ReducedFrom is not null
      || methodSymbol.IsExtensionMethod
      || methodSymbol.ContainingType?.ContainingNamespace?.ToDisplayString() != RamaniNamespace)
    {
      Unreadable
      (
        locationInfo,
        $"'{name}' is not a Ramani builder call. The generator reads only Initial, State, Final, History, Choice, Junction, " +
        "Entry, Exit, Do, Defer, Refuse, RefuseOthers, Exhaustive, Signals, Invariant, On, OnCompletion, OnViolation, OnFault, When, Else, Internal, GoTo, GoToLocal, GoToHistory, " +
        "GoToChoice, GoToJunction, Effect, Done, Submachine, EntryPoint, ExitPoint, ViaEntry, ViaExit, ExitVia and Region in a Machine.Named(...)...Build() chain."
      );
      IsStopped = resolvedMethodSymbol is null;
      return;
    }

    PreviousCall = $"{methodSymbol.ContainingType.Name}.{methodSymbol.Name}";
    if (methodSymbol.ContainingType.Name == StateBuilderName && CurrentPendingState is { SubmachineType: not null } submachinePendingState && RejectedOnSubmachine(methodSymbol.Name) is string rejected)
    {
      IllFormed(locationInfo, $"submachine state '{submachinePendingState.Name}' cannot declare {rejected} (Build throws)");
      return;
    }

    switch (methodSymbol.ContainingType.Name, methodSymbol.Name)
    {
      case (MachineBuilderName, "Submachine"):
        DispatchLambdaState(callInvocationExpressionSyntax, locationInfo, parentPendingState: null, methodSymbol.TypeArguments[0]);
        break;
      case (StateBuilderName, "Submachine"):
        DispatchLambdaState(callInvocationExpressionSyntax, locationInfo, CurrentPendingState, methodSymbol.TypeArguments[0]);
        break;
      case (MachineBuilderName, "EntryPoint"):
        DispatchConnectionPoint(callInvocationExpressionSyntax, locationInfo, isEntry: true);
        break;
      case (MachineBuilderName, "ExitPoint"):
        DispatchConnectionPoint(callInvocationExpressionSyntax, locationInfo, isEntry: false);
        break;
      case (StateBuilderName, "ViaEntry"):
        DispatchViaEntry(callInvocationExpressionSyntax, locationInfo);
        break;
      case (StateBuilderName, "ViaExit"):
        DispatchViaExit(callInvocationExpressionSyntax, locationInfo);
        break;
      case (TransitionBuilderName, "ExitVia"):
      case (CompletionTransitionBuilderName, "ExitVia"):
        DispatchGoToPseudostate(callInvocationExpressionSyntax, locationInfo, TransitionTargetKind.ExitPoint);
        break;
      case (ExitTransitionBuilderName, "GoTo"):
        DispatchGoTo(callInvocationExpressionSyntax, locationInfo);
        break;
      case (ExitTransitionBuilderName, "GoToHistory"):
        DispatchGoToHistory(callInvocationExpressionSyntax, locationInfo);
        break;
      case (ExitTransitionBuilderName, "When"):
        DispatchWhen(callInvocationExpressionSyntax, locationInfo);
        break;
      case (ExitTransitionBuilderName, "Else"):
        DispatchElse(locationInfo);
        break;
      case (ExitTransitionBuilderName, "Effect"):
        DispatchEffect(callInvocationExpressionSyntax, locationInfo);
        break;
      case (MachineBuilderName, "Initial"):
        DispatchInitial(callInvocationExpressionSyntax, locationInfo);
        break;
      case (MachineBuilderName, "State") when methodSymbol.Parameters.Length == 2:
        DispatchLambdaState(callInvocationExpressionSyntax, locationInfo, parentPendingState: null);
        break;
      case (MachineBuilderName, "State"):
        DispatchState(callInvocationExpressionSyntax, locationInfo);
        break;
      case (StateBuilderName, "State"):
        DispatchLambdaState(callInvocationExpressionSyntax, locationInfo, CurrentPendingState);
        break;
      case (StateBuilderName, "Initial"):
        DispatchRegionInitial(callInvocationExpressionSyntax, locationInfo);
        break;
      case (StateBuilderName, "Region"):
        DispatchNamedRegion(callInvocationExpressionSyntax, locationInfo);
        break;
      case (RegionBuilderName, "Initial"):
        DispatchNamedRegionInitial(callInvocationExpressionSyntax, locationInfo);
        break;
      case (RegionBuilderName, "State"):
        DispatchLambdaState(callInvocationExpressionSyntax, locationInfo, CurrentPendingState, regionIndex: CurrentPendingRegion?.Index ?? 0, pendingRegion: CurrentPendingRegion);
        break;
      case (RegionBuilderName, "Final"):
        DispatchNamedRegionFinal(callInvocationExpressionSyntax, locationInfo);
        break;
      case (StateBuilderName, "Final"):
        DispatchRegionFinal(callInvocationExpressionSyntax, locationInfo);
        break;
      case (StateBuilderName, "History"):
        DispatchHistory(callInvocationExpressionSyntax, locationInfo);
        break;
      case (MachineBuilderName, "Final"):
        DispatchFinal(callInvocationExpressionSyntax, locationInfo);
        break;
      case (MachineBuilderName, "Choice"):
        DispatchPseudostate(callInvocationExpressionSyntax, locationInfo, isChoice: true);
        break;
      case (MachineBuilderName, "Junction"):
        DispatchPseudostate(callInvocationExpressionSyntax, locationInfo, isChoice: false);
        break;
      case (PseudostateBuilderName, "When"):
        DispatchBranch(callInvocationExpressionSyntax, locationInfo, isElse: false);
        break;
      case (PseudostateBuilderName, "Else"):
        DispatchBranch(callInvocationExpressionSyntax, locationInfo, isElse: true);
        break;
      case (PseudostateBuilderName, "Done"):
        DispatchPseudostateDone();
        break;
      case (StateBuilderName, "Entry"):
        DispatchEntryOrExit(callInvocationExpressionSyntax, locationInfo, isEntry: true);
        break;
      case (StateBuilderName, "Exit"):
        DispatchEntryOrExit(callInvocationExpressionSyntax, locationInfo, isEntry: false);
        break;
      case (StateBuilderName, "On"):
        DispatchOn(methodSymbol, locationInfo);
        break;
      case (StateBuilderName, "OnViolation"):
        DispatchOnViolation(methodSymbol, locationInfo);
        break;
      case (StateBuilderName, "OnCompletion"):
        DispatchOnCompletion(locationInfo);
        break;
      case (StateBuilderName, "Do"):
        DispatchDo(callInvocationExpressionSyntax, methodSymbol, locationInfo);
        break;
      case (StateBuilderName, "OnFault"):
        DispatchOnFault(methodSymbol, locationInfo);
        break;
      case (StateBuilderName, "Defer"):
        DispatchDefer(methodSymbol, locationInfo);
        break;
      case (StateBuilderName, "Refuse"):
        DispatchRefuse(callInvocationExpressionSyntax, methodSymbol, locationInfo);
        break;
      case (StateBuilderName, "RefuseOthers"):
        DispatchRefuseOthers(callInvocationExpressionSyntax, locationInfo);
        break;
      case (MachineBuilderName, "RefuseOthers"):
        DispatchMachineRefuseOthers(callInvocationExpressionSyntax, locationInfo);
        break;
      case (MachineBuilderName, "Exhaustive"):
        IsExhaustiveMachine = true;
        break;
      case (MachineBuilderName, "Signals"):
        DispatchSignals(methodSymbol, locationInfo);
        break;
      case (StateBuilderName, "Invariant"):
        DispatchInvariant(callInvocationExpressionSyntax, locationInfo);
        break;
      case (CompletionTransitionBuilderName, "GoTo"):
        DispatchGoTo(callInvocationExpressionSyntax, locationInfo);
        break;
      case (CompletionTransitionBuilderName, "GoToLocal"):
        DispatchGoTo(callInvocationExpressionSyntax, locationInfo, isLocal: true);
        break;
      case (CompletionTransitionBuilderName, "GoToHistory"):
        DispatchGoToHistory(callInvocationExpressionSyntax, locationInfo);
        break;
      case (CompletionTransitionBuilderName, "When"):
        DispatchWhen(callInvocationExpressionSyntax, locationInfo);
        break;
      case (CompletionTransitionBuilderName, "Else"):
        DispatchElse(locationInfo);
        break;
      case (CompletionTransitionBuilderName, "Effect"):
        DispatchEffect(callInvocationExpressionSyntax, locationInfo);
        break;
      case (CompletionTransitionBuilderName, "Done"):
        DispatchTransitionDone(locationInfo);
        break;
      case (StateBuilderName, "Done") when CurrentPendingState is { IsConfiguredByLambda: true }:
        IllFormed
        (
          locationInfo,
          $"state '{CurrentPendingState.Name}' is configured by a lambda and is completed when the lambda returns; remove .Done() " +
          "(Build throws: the state would be added a second time, at the machine level)"
        );
        IsStopped = true;
        break;
      case (StateBuilderName, "Done"):
        DispatchStateDone();
        break;
      case (TransitionBuilderName, "GoTo"):
        DispatchGoTo(callInvocationExpressionSyntax, locationInfo);
        break;
      case (TransitionBuilderName, "GoToLocal"):
        DispatchGoTo(callInvocationExpressionSyntax, locationInfo, isLocal: true);
        break;
      case (TransitionBuilderName, "GoToHistory"):
        DispatchGoToHistory(callInvocationExpressionSyntax, locationInfo);
        break;
      case (TransitionBuilderName, "Internal"):
        DispatchInternal(locationInfo);
        break;
      case (TransitionBuilderName, "GoToChoice"):
        DispatchGoToPseudostate(callInvocationExpressionSyntax, locationInfo, TransitionTargetKind.Choice);
        break;
      case (TransitionBuilderName, "GoToJunction"):
        DispatchGoToPseudostate(callInvocationExpressionSyntax, locationInfo, TransitionTargetKind.Junction);
        break;
      case (TransitionBuilderName, "When"):
        DispatchWhen(callInvocationExpressionSyntax, locationInfo);
        break;
      case (TransitionBuilderName, "Else"):
        DispatchElse(locationInfo);
        break;
      case (TransitionBuilderName, "Effect"):
        DispatchEffect(callInvocationExpressionSyntax, locationInfo);
        break;
      case (TransitionBuilderName, "Done"):
        DispatchTransitionDone(locationInfo);
        break;
      default:
        Unreadable(locationInfo, $"'{methodSymbol.ContainingType.Name}.{methodSymbol.Name}' is not part of the Ramani surface this generator reads");
        break;
    }
  }
}
