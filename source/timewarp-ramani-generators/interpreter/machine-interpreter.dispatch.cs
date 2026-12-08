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
        "Entry, Exit, Do, Defer, Refuse, RefuseOthers, Exhaustive, Signals, Invariant, On, OnCompletion, OnViolation, OnFault, When, Else, Internal, GoTo, GoToLocal, GoToHistory, " +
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
      case (StateBuilderName, "Refuse"):
        DispatchRefuse(call, method, location);
        break;
      case (StateBuilderName, "RefuseOthers"):
        DispatchRefuseOthers(call, location);
        break;
      case (MachineBuilderName, "RefuseOthers"):
        DispatchMachineRefuseOthers(call, location);
        break;
      case (MachineBuilderName, "Exhaustive"):
        IsExhaustiveMachine = true;
        break;
      case (MachineBuilderName, "Signals"):
        DispatchSignals(method, location);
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
}
