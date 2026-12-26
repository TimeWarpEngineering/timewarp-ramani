#region Purpose
// UML 2.5.1 conformance: deferred events (14.2.3.4.4 "Deferred Events", 14.5.9 deferrableTrigger,
// 14.2.3.9.1 discard rule) and Ramani's release and priority decisions, on DeferLogMachine,
// plus the review fixes on GuardedDeferMachine (a full queue refuses before a violation transition
// runs; a released signal survives a step that fails before it is committed, and is not run again
// when it fails after) and the step rows' accepted requests.
#endregion
#region Design
// One test per normative rule, named after the rule, citing the sub-clause. Ramani decisions that the
// spec leaves open (front-of-pool release, priority between a substate's transition and a composite's
// deferral, the queue bound, persistence) are tested too and marked "Ramani".
//
// DeferredEvent_Should_NotBeDispatchedWhileTheDeferringStateIsActive:
// 14.2.3.4.4 Deferred Events: "Event occurrences of those types will not be dispatched as long as
// that State remains active. Instead, these Event occurrences remain in the event pool."
//
// DeferredEvent_Should_StayDeferredWhileTheNewConfigurationDefersIt:
// 14.2.3.4.4: deferred "until a state configuration is reached where these Event types are no
// longer deferred". Busy defers it too, so it stays deferred, and re-deferring it is not a new step.
//
// DeferringStatesOwnTransition_Should_OverrideTheDeferral:
// 14.2.3.4.4 override option: a deferred type "used explicitly in a Trigger of a Transition whose
// source is the deferring State" is taken by that transition when it is enabled.
//
// CompositeDeferral_Should_HoldAcrossSubstateChanges:
// 14.2.3.4.4: "An Event may be deferred by a composite State ..., in which case it remains deferred
// as long as the composite State remains in the active configuration."
//
// SubstateTransition_Should_TakeASignalItsCompositeDefers:
// Ramani, from 14.2.3.9.4 firing priorities: a substate's transition has priority over its
// composite, so it takes a signal the composite defers.
//
// ContainerTransition_Should_NotTakeASignalItsSubstateDefers:
// Ramani, from 14.2.3.9.4 and 14.2.3.4.4: a container's transition does not take a signal an
// active substate defers ("will not be dispatched as long as that State remains active").
//
// NotDeferredUnhandledEvent_Should_BeDiscarded:
// 14.2.3.9.1: "If no Transition is enabled and the corresponding Event type is not in any of the
// deferrableTriggers lists of the active state configuration, the dispatched Event occurrence is
// discarded." A deferred signal released into such a configuration is discarded too.
//
// DeferredSignals_Should_SurviveSeveralStateChangesAndReplayInOrder:
// Acceptance: deferred signals survive several state changes and are replayed in order.
//
// ReleasedSignals_Should_BeDispatchedBeforeQueuedSignals:
// Ramani: released signals go back to the front of the pool, ahead of signals queued during the
// step (Taker's entry raises DeferJob(99)).
//
// FullDeferredQueue_Should_RefuseTheNextDeferral:
// Ramani: the deferred queue is bounded; one more deferral fails the step and changes nothing.
//
// StepRow_Should_HoldReleasedSignalsNotYetDispatched:
// Ramani (review M1): a step's row holds every accepted request, including released signals still
// waiting at the front of the pool behind the one just taken, oldest first.
//
// FullDeferredQueue_Should_RefuseBeforeAViolationTransitionRuns:
// Ramani (review M3): a full queue refuses the deferral before any behavior runs, so a violation
// transition that the step's start-of-step invariant check would fire does not run either.
//
// ReleasedSignal_Should_ReturnToTheDeferredQueueWhenItsStepFailsBeforeDispatch:
// Ramani (review M6): a released signal whose step fails before it is dispatched (an unhandled
// invariant at the start of the step) goes back to the deferred queue; it is never lost.
//
// ReleasedSignal_Should_NotRunAgainWhenItsEffectThrows:
// Ramani (review M9): a released signal is committed once its transition starts. When its effect
// throws, configuration rolls back but the committed signal is not parked again.
//
// ReleasedSignal_Should_NotBeDeliveredAgainWhenOnUnhandledThrows:
// Ramani (review M9): a released signal no active state takes or defers is discarded before
// OnUnhandled runs. A throwing hook does not park it, so the next Send does not deliver it again.
//
// DeferredQueue_Should_RoundTripThroughASnapshot:
// Ramani: the deferred queue is part of the snapshot; a restored machine releases it at its next step.
//
// Restore_Should_RefuseASignalNoStateDefers:
// Ramani: Restore refuses a deferred signal no state defers, before anything changes.
//
// MachineWithoutDeferral_Should_RefuseDeferredSignalsOnRestore:
// Ramani: a machine that defers nothing refuses a snapshot holding deferred signals.
//
// State_deferrableTrigger_Should_ListTheDeferredSignalTypes:
// 14.5.9 deferrableTrigger: Build lowers `.Defer<T>()` into the State's deferrable triggers.
#endregion

using RamaniExamples;

namespace RamaniUmlConformance;

[TestTag("Uml")]
public class Deferral_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Deferral_Given_>();

  private sealed class StepRecorder : IMachineStepObserver
  {
    public List<MachineStep> Steps { get; } = [];

    public void OnStep(MachineStep machineStep) => Steps.Add(machineStep);
  }

  private static (DeferLogMachine Machine, DeferCtx Context, StepRecorder Steps) Started()
  {
    DeferLogMachine deferLogMachine = new();
    DeferCtx contextDeferCtx = new();
    contextDeferCtx.Raise = signal => deferLogMachine.Send(signal);
    StepRecorder stepsStepRecorder = new();
    deferLogMachine.MachineStepObserver = stepsStepRecorder;
    deferLogMachine.Start(contextDeferCtx);
    return (deferLogMachine, contextDeferCtx, stepsStepRecorder);
  }

  public static async Task DeferredEvent_Should_NotBeDispatchedWhileTheDeferringStateIsActive()
  {
    (DeferLogMachine deferLogMachine, DeferCtx contextDeferCtx, StepRecorder stepsStepRecorder) = Started();

    deferLogMachine.Send(new DeferJob(1));

    deferLogMachine.MachineConfiguration.ActiveStates.ShouldBe(["Idle"]);
    deferLogMachine.Deferred.ShouldBe([new DeferJob(1)]);
    contextDeferCtx.Log.ShouldBeEmpty();
    stepsStepRecorder.Steps[^1].MachineStepOutcome.ShouldBe(MachineStepOutcome.Deferred);
    stepsStepRecorder.Steps[^1].Deferred.ShouldBe([new DeferJob(1)]);
    await Task.CompletedTask;
  }

  public static async Task DeferredEvent_Should_StayDeferredWhileTheNewConfigurationDefersIt()
  {
    (DeferLogMachine deferLogMachine, DeferCtx contextDeferCtx, StepRecorder stepsStepRecorder) = Started();
    deferLogMachine.Send(new DeferJob(1));
    int before = stepsStepRecorder.Steps.Count;

    deferLogMachine.Send(new DeferNext());

    deferLogMachine.MachineConfiguration.ActiveStates.ShouldBe(["Busy"]);
    deferLogMachine.Deferred.ShouldBe([new DeferJob(1)]);
    contextDeferCtx.Log.ShouldBeEmpty();
    stepsStepRecorder.Steps.Count.ShouldBe(before + 1);
    stepsStepRecorder.Steps[^1].Signal.ShouldBeOfType<DeferNext>();
    await Task.CompletedTask;
  }

  public static async Task DeferringStatesOwnTransition_Should_OverrideTheDeferral()
  {
    (DeferLogMachine deferLogMachine, DeferCtx contextDeferCtx, _) = Started();
    deferLogMachine.Send(new DeferNext());

    deferLogMachine.Send(new DeferJob(2));
    deferLogMachine.Deferred.ShouldBe([new DeferJob(2)]);

    contextDeferCtx.AllowTake = true;
    deferLogMachine.Send(new DeferJob(3));

    contextDeferCtx.Log.ShouldBe(["override 3"]);
    deferLogMachine.Deferred.ShouldBe([new DeferJob(2)]);
    await Task.CompletedTask;
  }

  public static async Task CompositeDeferral_Should_HoldAcrossSubstateChanges()
  {
    (DeferLogMachine deferLogMachine, DeferCtx contextDeferCtx, _) = Started();
    deferLogMachine.Send(new DeferNext());
    deferLogMachine.Send(new DeferNext());
    deferLogMachine.Send(new DeferJob(1));

    deferLogMachine.Send(new DeferNext());

    deferLogMachine.MachineConfiguration.ActiveStates.ShouldBe(["Group", "Inner2"]);
    deferLogMachine.Deferred.ShouldBe([new DeferJob(1)]);
    contextDeferCtx.Log.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task SubstateTransition_Should_TakeASignalItsCompositeDefers()
  {
    (DeferLogMachine deferLogMachine, DeferCtx contextDeferCtx, _) = Started();
    deferLogMachine.Send(new DeferNext());
    deferLogMachine.Send(new DeferNext());
    deferLogMachine.Send(new DeferNext());
    deferLogMachine.Send(new DeferNext());
    contextDeferCtx.Log.Clear();

    deferLogMachine.Send(new DeferJob(5));

    deferLogMachine.MachineConfiguration.ActiveStates.ShouldBe(["Group", "Taker"]);
    contextDeferCtx.Log.ShouldBe(["taker 5"]);
    await Task.CompletedTask;
  }

  public static async Task ContainerTransition_Should_NotTakeASignalItsSubstateDefers()
  {
    (DeferLogMachine deferLogMachine, DeferCtx contextDeferCtx, _) = Started();
    for (int i = 0; i < 6; i++)
    {
      deferLogMachine.Send(new DeferNext());
    }

    contextDeferCtx.Log.Clear();
    deferLogMachine.MachineConfiguration.ActiveStates.ShouldBe(["Outer", "Waiting"]);

    deferLogMachine.Send(new DeferHold());

    deferLogMachine.MachineConfiguration.ActiveStates.ShouldBe(["Outer", "Waiting"]);
    deferLogMachine.Deferred.ShouldBe([new DeferHold()]);
    contextDeferCtx.Log.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task NotDeferredUnhandledEvent_Should_BeDiscarded()
  {
    (DeferLogMachine deferLogMachine, DeferCtx contextDeferCtx, StepRecorder stepsStepRecorder) = Started();
    for (int i = 0; i < 6; i++)
    {
      deferLogMachine.Send(new DeferNext());
    }

    deferLogMachine.Send(new DeferHold());
    contextDeferCtx.Log.Clear();

    deferLogMachine.Send(new DeferNext());

    deferLogMachine.MachineConfiguration.ActiveStates.ShouldBe(["Done"]);
    deferLogMachine.Deferred.ShouldBeEmpty();
    contextDeferCtx.Log.ShouldBe(["discarded DeferHold in Done"]);
    stepsStepRecorder.Steps[^1].MachineStepOutcome.ShouldBe(MachineStepOutcome.Ignored);
    await Task.CompletedTask;
  }

  public static async Task DeferredSignals_Should_SurviveSeveralStateChangesAndReplayInOrder()
  {
    (DeferLogMachine deferLogMachine, DeferCtx contextDeferCtx, _) = Started();
    contextDeferCtx.Raise = null;
    deferLogMachine.Send(new DeferJob(1));
    deferLogMachine.Send(new DeferJob(2));
    deferLogMachine.Send(new DeferJob(3));

    deferLogMachine.Send(new DeferNext());
    deferLogMachine.Send(new DeferNext());
    deferLogMachine.Send(new DeferNext());
    deferLogMachine.Deferred.ShouldBe([new DeferJob(1), new DeferJob(2), new DeferJob(3)]);
    contextDeferCtx.Log.ShouldBeEmpty();

    deferLogMachine.Send(new DeferNext());

    deferLogMachine.MachineConfiguration.ActiveStates.ShouldBe(["Group", "Taker"]);
    contextDeferCtx.Log.ShouldBe(["taker 1", "taker 2", "taker 3"]);
    deferLogMachine.Deferred.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task ReleasedSignals_Should_BeDispatchedBeforeQueuedSignals()
  {
    (DeferLogMachine deferLogMachine, DeferCtx contextDeferCtx, _) = Started();
    deferLogMachine.Send(new DeferJob(1));
    deferLogMachine.Send(new DeferNext());
    deferLogMachine.Send(new DeferNext());
    deferLogMachine.Send(new DeferNext());

    deferLogMachine.Send(new DeferNext());

    contextDeferCtx.Log.ShouldBe(["taker 1", "taker 99"]);
    await Task.CompletedTask;
  }

  public static async Task FullDeferredQueue_Should_RefuseTheNextDeferral()
  {
    (DeferLogMachine deferLogMachine, _, _) = Started();
    for (int i = 0; i < MachineLimits.DeferredQueueCapacity; i++)
    {
      deferLogMachine.Send(new DeferJob(i));
    }

    InvalidOperationException refusalInvalidOperationException = Should.Throw<InvalidOperationException>(() => deferLogMachine.Send(new DeferJob(-1)));

    refusalInvalidOperationException.Message.ShouldContain("deferred queue is full");
    deferLogMachine.Deferred.Count.ShouldBe(MachineLimits.DeferredQueueCapacity);
    deferLogMachine.MachineConfiguration.ActiveStates.ShouldBe(["Idle"]);
    await Task.CompletedTask;
  }

  public static async Task StepRow_Should_HoldReleasedSignalsNotYetDispatched()
  {
    (DeferLogMachine deferLogMachine, DeferCtx contextDeferCtx, StepRecorder stepsStepRecorder) = Started();
    contextDeferCtx.Raise = null;
    deferLogMachine.Send(new DeferJob(1));
    deferLogMachine.Send(new DeferJob(2));
    deferLogMachine.Send(new DeferJob(3));
    deferLogMachine.Send(new DeferNext());
    deferLogMachine.Send(new DeferNext());
    deferLogMachine.Send(new DeferNext());
    int before = stepsStepRecorder.Steps.Count;

    deferLogMachine.Send(new DeferNext());

    MachineStep[] rows = stepsStepRecorder.Steps.Skip(before).ToArray();
    rows.Select(static rowMachineStep => rowMachineStep.Signal).ShouldBe<ISignal?>([new DeferNext(), new DeferJob(1), new DeferJob(2), new DeferJob(3)]);
    rows[0].Deferred.ShouldBe([new DeferJob(1), new DeferJob(2), new DeferJob(3)]);
    rows[1].Deferred.ShouldBe([new DeferJob(2), new DeferJob(3)]);
    rows[2].Deferred.ShouldBe([new DeferJob(3)]);
    rows[3].Deferred.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task FullDeferredQueue_Should_RefuseBeforeAViolationTransitionRuns()
  {
    GuardedDeferMachine guardedDeferMachine = new();
    GuardedDeferCtx contextGuardedDeferCtx = new();
    guardedDeferMachine.Start(contextGuardedDeferCtx);
    guardedDeferMachine.Send(new GuardedNext());
    guardedDeferMachine.Send(new GuardedNext());
    for (int i = 0; i < MachineLimits.DeferredQueueCapacity; i++)
    {
      guardedDeferMachine.Send(new GuardedJob(i));
    }

    contextGuardedDeferCtx.HoldOk = false;

    InvalidOperationException refusalInvalidOperationException = Should.Throw<InvalidOperationException>(() => guardedDeferMachine.Send(new GuardedJob(-1)));

    refusalInvalidOperationException.Message.ShouldContain("deferred queue is full");
    contextGuardedDeferCtx.Log.ShouldBeEmpty();
    guardedDeferMachine.MachineConfiguration.ActiveStates.ShouldBe(["Hold"]);
    guardedDeferMachine.Deferred.Count.ShouldBe(MachineLimits.DeferredQueueCapacity);
    guardedDeferMachine.Deferred.ShouldNotContain(new GuardedJob(-1));
    await Task.CompletedTask;
  }

  public static async Task ReleasedSignal_Should_ReturnToTheDeferredQueueWhenItsStepFailsBeforeDispatch()
  {
    MachineSnapshot machineSnapshot = new(GuardedDeferMachine.DefinitionHash, new MachineConfiguration(["Wait"])) { Deferred = [new GuardedJob(1)] };
    GuardedDeferMachine guardedDeferMachine = new();
    GuardedDeferCtx contextGuardedDeferCtx = new() { WaitOk = false };
    guardedDeferMachine.Restore(machineSnapshot, contextGuardedDeferCtx);

    Should.Throw<MachineInvariantViolatedException>(() => guardedDeferMachine.Send(new GuardedNext()));

    guardedDeferMachine.Deferred.ShouldBe([new GuardedJob(1)]);
    contextGuardedDeferCtx.WaitOk = true;
    guardedDeferMachine.Send(new DoMiss())!.MachineStepOutcome.ShouldBe(MachineStepOutcome.Ignored);
    contextGuardedDeferCtx.Log.ShouldBe(["job 1"]);
    guardedDeferMachine.MachineConfiguration.ActiveStates.ShouldBe(["Work"]);
    guardedDeferMachine.Deferred.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task ReleasedSignal_Should_NotRunAgainWhenItsEffectThrows()
  {
    MachineSnapshot machineSnapshot = new(GuardedDeferMachine.DefinitionHash, new MachineConfiguration(["Wait"])) { Deferred = [new GuardedJob(1)] };
    GuardedDeferMachine guardedDeferMachine = new();
    GuardedDeferCtx contextGuardedDeferCtx = new() { ThrowOnJob = true };
    guardedDeferMachine.Restore(machineSnapshot, contextGuardedDeferCtx);

    InvalidOperationException failureInvalidOperationException = Should.Throw<InvalidOperationException>(() => guardedDeferMachine.Send(new GuardedNext()));
    failureInvalidOperationException.Message.ShouldBe("job 1 failed");
    failureInvalidOperationException.Data["ReleasedSignal"].ShouldBe(new GuardedJob(1));

    guardedDeferMachine.Deferred.ShouldBeEmpty();
    guardedDeferMachine.MachineConfiguration.ActiveStates.ShouldBe(["Work"]);
    contextGuardedDeferCtx.ThrowOnJob = false;
    guardedDeferMachine.Send(new GuardedNext())!.MachineStepOutcome.ShouldBe(MachineStepOutcome.Taken);
    contextGuardedDeferCtx.Log.ShouldBe(["job 1"]);
    guardedDeferMachine.MachineConfiguration.ActiveStates.ShouldBe(["Hold"]);
    await Task.CompletedTask;
  }

  public static async Task ReleasedSignal_Should_NotBeDeliveredAgainWhenOnUnhandledThrows()
  {
    MachineSnapshot machineSnapshot = new(DeferLogMachine.DefinitionHash, new MachineConfiguration(["Ready"])) { Deferred = [new DeferHold()] };
    DeferLogMachine deferLogMachine = new();
    DeferCtx contextDeferCtx = new() { ThrowOnUnhandled = true };
    deferLogMachine.Restore(machineSnapshot, contextDeferCtx);

    Should.Throw<InvalidOperationException>(() => deferLogMachine.Send(new DeferNext())).Message.ShouldBe("unhandled hook failed");

    deferLogMachine.Deferred.ShouldBeEmpty();
    contextDeferCtx.ThrowOnUnhandled = false;
    deferLogMachine.Send(new DoMiss())!.MachineStepOutcome.ShouldBe(MachineStepOutcome.Ignored);
    contextDeferCtx.Log.ShouldBe(["discarded DeferHold in Ready", "discarded DoMiss in Waiting"]);
    deferLogMachine.MachineConfiguration.ActiveStates.ShouldBe(["Outer", "Waiting"]);
    await Task.CompletedTask;
  }

  public static async Task DeferredQueue_Should_RoundTripThroughASnapshot()
  {
    (DeferLogMachine firstDeferLogMachine, _, _) = Started();
    firstDeferLogMachine.Send(new DeferJob(7));
    firstDeferLogMachine.Send(new DeferNext());
    firstDeferLogMachine.Send(new DeferNext());
    firstDeferLogMachine.Send(new DeferNext());
    MachineSnapshot machineSnapshot = new(DeferLogMachine.DefinitionHash, firstDeferLogMachine.MachineConfiguration) { Deferred = firstDeferLogMachine.Deferred };

    DeferLogMachine secondDeferLogMachine = new();
    DeferCtx contextDeferCtx = new();
    secondDeferLogMachine.Restore(machineSnapshot, contextDeferCtx);
    secondDeferLogMachine.Deferred.ShouldBe([new DeferJob(7)]);
    secondDeferLogMachine.Send(new DeferNext());

    contextDeferCtx.Log.ShouldBe(["taker 7"]);
    await Task.CompletedTask;
  }

  public static async Task Restore_Should_RefuseASignalNoStateDefers()
  {
    MachineSnapshot machineSnapshot = new(DeferLogMachine.DefinitionHash, new MachineConfiguration(["Idle"])) { Deferred = [new DeferNext()] };
    DeferLogMachine deferLogMachine = new();

    MachineConfigurationNotValidException refusalMachineConfigurationNotValidException = Should.Throw<MachineConfigurationNotValidException>(() => deferLogMachine.Restore(machineSnapshot, new DeferCtx()));

    refusalMachineConfigurationNotValidException.Message.ShouldContain("DeferNext");
    deferLogMachine.IsStarted.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task MachineWithoutDeferral_Should_RefuseDeferredSignalsOnRestore()
  {
    MachineSnapshot machineSnapshot = new(CompletionLogMachine.DefinitionHash, new MachineConfiguration(["Start"])) { Deferred = [new CompletionGo()] };
    CompletionLogMachine completionLogMachine = new();

    Should.Throw<MachineConfigurationNotValidException>(() => completionLogMachine.Restore(machineSnapshot, new CompletionCtx()))
      .Message.ShouldContain("defers no signal");
    await Task.CompletedTask;
  }

  public static async Task State_deferrableTrigger_Should_ListTheDeferredSignalTypes()
  {
    Region topRegion = DeferLogMachine.Definition().Regions[0];
    State idleState = topRegion.Subvertices.OfType<State>().Single(state => state.Name == "Idle");

    idleState.DeferrableTriggers.Select(static trigger => trigger.SignalType).ShouldBe([typeof(DeferJob)]);
    await Task.CompletedTask;
  }
}
