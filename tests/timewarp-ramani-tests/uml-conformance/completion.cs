#region Purpose
// UML 2.5.1 conformance: completion transitions and completion events (14.2.3.8.3), FinalState
// completing its region (14.2.3.6), on CompletionLogMachine and CompletionLoopMachine.
#endregion
#region Design
// One test per normative rule, named after the rule, citing the sub-clause. Ramani decisions (one
// reported step per dispatched signal, the completion step limit) are marked "Ramani".
//
// SimpleState_Should_CompleteAfterItsEntryBehavior:
// 14.2.3.8.3: "In case of simple States, a completion event is generated when the associated entry
// and doActivity Behaviors have completed executing. If no such Behaviors are defined, the
// completion event is generated upon entry into the State."
//
// CompletionEvent_Should_BeDispatchedAheadOfPendingEvents:
// 14.2.3.8.3: "Completion events have dispatching priority. That is, they are dispatched ahead of
// any pending Event occurrences in the event pool." CompletionPing, raised by Auto's entry, is
// dispatched in Guarded, after Auto's completion transition.
//
// GuardedCompletion_Should_DiscardTheEventWhenTheGuardIsFalse:
// 14.2.3.8.3 NOTE "A completion Transition may also have a guard": with the guard false the
// completion event enables no transition and is discarded; it is not kept for later.
//
// CompletionEvent_Should_FireOnlyCompletionTransitions:
// 14.2.3.8.3: a completion transition "has an implicit trigger"; signals never fire it, and the
// completion event fires only completion transitions (Guarded's CompletionGo row is not taken).
//
// Composite_Should_CompleteWhenItsRegionEntersAFinalState:
// 14.2.3.6: "a Transition to a FinalState represents the completion of the behaviors of the Region
// containing the FinalState"; 14.2.3.8.3: a composite State completes when its Regions have
// reached a FinalState, and its completion transition fires.
//
// TopRegionFinalState_Should_CompleteTheMachine:
// 14.2.3.8.3: "Completion of all top level Regions in a StateMachine corresponds to a completion of
// the Behavior of the StateMachine."
//
// CompletionChain_Should_BeReportedAsOneStep:
// Ramani: completion transitions run inside the step of the signal that enabled them, so one step
// is reported per dispatched signal and its configuration has no completion pending.
//
// CompletionCycle_Should_FailInsteadOfHanging:
// Ramani, from 14.2.3.9.1 (a step terminates on a stable configuration): completion transitions
// that never reach one fail the step instead of hanging.
//
// CompletionTransition_Should_HaveNoTrigger:
// 14.2.3.8.3: a completion transition has no trigger. Build lowers `.OnCompletion()` to a
// Transition with no Triggers from a State.
#endregion

using RamaniExamples;

namespace RamaniUmlConformance;

[TestTag("Uml")]
public class Completion_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Completion_Given_>();

  private sealed class StepRecorder : IMachineStepObserver
  {
    public List<MachineStep> Steps { get; } = [];

    public void OnStep(MachineStep machineStep) => Steps.Add(machineStep);
  }

  private static (CompletionLogMachine Machine, CompletionCtx Context, StepRecorder Steps) Started(bool allowGuarded = false)
  {
    CompletionLogMachine completionLogMachine = new();
    CompletionCtx contextCompletionCtx = new() { AllowGuarded = allowGuarded };
    contextCompletionCtx.Raise = signal => completionLogMachine.Send(signal);
    StepRecorder stepsStepRecorder = new();
    completionLogMachine.MachineStepObserver = stepsStepRecorder;
    completionLogMachine.Start(contextCompletionCtx);
    return (completionLogMachine, contextCompletionCtx, stepsStepRecorder);
  }

  public static async Task SimpleState_Should_CompleteAfterItsEntryBehavior()
  {
    (CompletionLogMachine completionLogMachine, CompletionCtx contextCompletionCtx, _) = Started();

    completionLogMachine.Send(new CompletionGo());

    contextCompletionCtx.Log.Take(3).ShouldBe(["entry Auto", "exit Auto", "completion Auto"]);
    completionLogMachine.MachineConfiguration.ActiveStates.ShouldBe(["Guarded"]);
    await Task.CompletedTask;
  }

  public static async Task CompletionEvent_Should_BeDispatchedAheadOfPendingEvents()
  {
    (CompletionLogMachine completionLogMachine, CompletionCtx contextCompletionCtx, _) = Started();

    completionLogMachine.Send(new CompletionGo());

    contextCompletionCtx.Log.ShouldBe(["entry Auto", "exit Auto", "completion Auto", "entry Guarded", "ping in Guarded"]);
    await Task.CompletedTask;
  }

  public static async Task GuardedCompletion_Should_DiscardTheEventWhenTheGuardIsFalse()
  {
    (CompletionLogMachine completionLogMachine, CompletionCtx contextCompletionCtx, _) = Started();
    completionLogMachine.Send(new CompletionGo());

    contextCompletionCtx.AllowGuarded = true;
    completionLogMachine.Send(new CompletionPing());

    completionLogMachine.MachineConfiguration.ActiveStates.ShouldBe(["Guarded"]);
    contextCompletionCtx.Log.ShouldNotContain("completion Guarded");
    await Task.CompletedTask;
  }

  public static async Task CompletionEvent_Should_FireOnlyCompletionTransitions()
  {
    (CompletionLogMachine completionLogMachine, CompletionCtx contextCompletionCtx, _) = Started(allowGuarded: true);

    completionLogMachine.Send(new CompletionGo());

    contextCompletionCtx.Log.ShouldContain("completion Guarded");
    completionLogMachine.MachineConfiguration.ActiveStates.ShouldBe(["Box", "BoxA"]);
    await Task.CompletedTask;
  }

  public static async Task Composite_Should_CompleteWhenItsRegionEntersAFinalState()
  {
    (CompletionLogMachine completionLogMachine, CompletionCtx contextCompletionCtx, _) = Started();
    completionLogMachine.Send(new CompletionGo());
    completionLogMachine.Send(new CompletionGo());
    contextCompletionCtx.Log.Clear();

    completionLogMachine.Send(new CompletionGo());

    contextCompletionCtx.Log.ShouldBe(["exit Box", "completion Box", "entry After"]);
    completionLogMachine.MachineConfiguration.ActiveStates.ShouldBe(["After"]);
    await Task.CompletedTask;
  }

  public static async Task TopRegionFinalState_Should_CompleteTheMachine()
  {
    (CompletionLogMachine completionLogMachine, _, _) = Started();
    for (int i = 0; i < 4; i++)
    {
      completionLogMachine.Send(new CompletionGo());
    }

    completionLogMachine.MachineConfiguration.ActiveStates.ShouldBe(["Stop"]);
    completionLogMachine.IsCompleted.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task CompletionChain_Should_BeReportedAsOneStep()
  {
    (CompletionLogMachine completionLogMachine, _, StepRecorder stepsStepRecorder) = Started();
    int before = stepsStepRecorder.Steps.Count;

    completionLogMachine.Send(new CompletionGo());

    stepsStepRecorder.Steps.Count.ShouldBe(before + 2);
    stepsStepRecorder.Steps[before].Signal.ShouldBeOfType<CompletionGo>();
    stepsStepRecorder.Steps[before].MachineConfiguration.ActiveStates.ShouldBe(["Guarded"]);
    stepsStepRecorder.Steps[before + 1].Signal.ShouldBeOfType<CompletionPing>();
    await Task.CompletedTask;
  }

  public static async Task CompletionCycle_Should_FailInsteadOfHanging()
  {
    CompletionLoopMachine completionLoopMachine = new();

    InvalidOperationException failureInvalidOperationException = Should.Throw<InvalidOperationException>(() => completionLoopMachine.Start(new CompletionCtx()));

    failureInvalidOperationException.Message.ShouldContain("stable configuration");
    await Task.CompletedTask;
  }

  public static async Task CompletionTransition_Should_HaveNoTrigger()
  {
    Region topRegion = CompletionLogMachine.Definition().Regions[0];
    Transition completionTransition = topRegion.Transitions.Single(transition => transition.SourceVertex.Name == "Auto");

    completionTransition.Triggers.ShouldBeEmpty();
    completionTransition.IsCompletion.ShouldBeTrue();
    await Task.CompletedTask;
  }
}
