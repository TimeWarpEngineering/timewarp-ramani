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
// 14.2.3.4.4: "An Event may be deferred by a composite State..., in which case it remains deferred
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
// throws, nothing rolls back, so it is not parked again and the next Send does not rerun the effect.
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

    public void OnStep(MachineStep step) => Steps.Add(step);
  }

  private static (DeferLogMachine Machine, DeferCtx Context, StepRecorder Steps) Started()
  {
    DeferLogMachine machine = new();
    DeferCtx context = new();
    context.Raise = signal => machine.Send(signal);
    StepRecorder steps = new();
    machine.StepObserver = steps;
    machine.Start(context);
    return (machine, context, steps);
  }

  public static async Task DeferredEvent_Should_NotBeDispatchedWhileTheDeferringStateIsActive()
  {
    (DeferLogMachine machine, DeferCtx context, StepRecorder steps) = Started();

    machine.Send(new DeferJob(1));

    machine.Configuration.ActiveStates.ShouldBe(["Idle"]);
    machine.Deferred.ShouldBe([new DeferJob(1)]);
    context.Log.ShouldBeEmpty();
    steps.Steps[^1].Outcome.ShouldBe(MachineStepOutcome.Deferred);
    steps.Steps[^1].Deferred.ShouldBe([new DeferJob(1)]);
    await Task.CompletedTask;
  }

  public static async Task DeferredEvent_Should_StayDeferredWhileTheNewConfigurationDefersIt()
  {
    (DeferLogMachine machine, DeferCtx context, StepRecorder steps) = Started();
    machine.Send(new DeferJob(1));
    int before = steps.Steps.Count;

    machine.Send(new DeferNext());

    machine.Configuration.ActiveStates.ShouldBe(["Busy"]);
    machine.Deferred.ShouldBe([new DeferJob(1)]);
    context.Log.ShouldBeEmpty();
    steps.Steps.Count.ShouldBe(before + 1);
    steps.Steps[^1].Signal.ShouldBeOfType<DeferNext>();
    await Task.CompletedTask;
  }

  public static async Task DeferringStatesOwnTransition_Should_OverrideTheDeferral()
  {
    (DeferLogMachine machine, DeferCtx context, _) = Started();
    machine.Send(new DeferNext());

    machine.Send(new DeferJob(2));
    machine.Deferred.ShouldBe([new DeferJob(2)]);

    context.AllowTake = true;
    machine.Send(new DeferJob(3));

    context.Log.ShouldBe(["override 3"]);
    machine.Deferred.ShouldBe([new DeferJob(2)]);
    await Task.CompletedTask;
  }

  public static async Task CompositeDeferral_Should_HoldAcrossSubstateChanges()
  {
    (DeferLogMachine machine, DeferCtx context, _) = Started();
    machine.Send(new DeferNext());
    machine.Send(new DeferNext());
    machine.Send(new DeferJob(1));

    machine.Send(new DeferNext());

    machine.Configuration.ActiveStates.ShouldBe(["Group", "Inner2"]);
    machine.Deferred.ShouldBe([new DeferJob(1)]);
    context.Log.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task SubstateTransition_Should_TakeASignalItsCompositeDefers()
  {
    (DeferLogMachine machine, DeferCtx context, _) = Started();
    machine.Send(new DeferNext());
    machine.Send(new DeferNext());
    machine.Send(new DeferNext());
    machine.Send(new DeferNext());
    context.Log.Clear();

    machine.Send(new DeferJob(5));

    machine.Configuration.ActiveStates.ShouldBe(["Group", "Taker"]);
    context.Log.ShouldBe(["taker 5"]);
    await Task.CompletedTask;
  }

  public static async Task ContainerTransition_Should_NotTakeASignalItsSubstateDefers()
  {
    (DeferLogMachine machine, DeferCtx context, _) = Started();
    for (int i = 0; i < 6; i++)
    {
      machine.Send(new DeferNext());
    }

    context.Log.Clear();
    machine.Configuration.ActiveStates.ShouldBe(["Outer", "Waiting"]);

    machine.Send(new DeferHold());

    machine.Configuration.ActiveStates.ShouldBe(["Outer", "Waiting"]);
    machine.Deferred.ShouldBe([new DeferHold()]);
    context.Log.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task NotDeferredUnhandledEvent_Should_BeDiscarded()
  {
    (DeferLogMachine machine, DeferCtx context, StepRecorder steps) = Started();
    for (int i = 0; i < 6; i++)
    {
      machine.Send(new DeferNext());
    }

    machine.Send(new DeferHold());
    context.Log.Clear();

    machine.Send(new DeferNext());

    machine.Configuration.ActiveStates.ShouldBe(["Done"]);
    machine.Deferred.ShouldBeEmpty();
    context.Log.ShouldBe(["discarded DeferHold in Done"]);
    steps.Steps[^1].Outcome.ShouldBe(MachineStepOutcome.Ignored);
    await Task.CompletedTask;
  }

  public static async Task DeferredSignals_Should_SurviveSeveralStateChangesAndReplayInOrder()
  {
    (DeferLogMachine machine, DeferCtx context, _) = Started();
    context.Raise = null;
    machine.Send(new DeferJob(1));
    machine.Send(new DeferJob(2));
    machine.Send(new DeferJob(3));

    machine.Send(new DeferNext());
    machine.Send(new DeferNext());
    machine.Send(new DeferNext());
    machine.Deferred.ShouldBe([new DeferJob(1), new DeferJob(2), new DeferJob(3)]);
    context.Log.ShouldBeEmpty();

    machine.Send(new DeferNext());

    machine.Configuration.ActiveStates.ShouldBe(["Group", "Taker"]);
    context.Log.ShouldBe(["taker 1", "taker 2", "taker 3"]);
    machine.Deferred.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task ReleasedSignals_Should_BeDispatchedBeforeQueuedSignals()
  {
    (DeferLogMachine machine, DeferCtx context, _) = Started();
    machine.Send(new DeferJob(1));
    machine.Send(new DeferNext());
    machine.Send(new DeferNext());
    machine.Send(new DeferNext());

    machine.Send(new DeferNext());

    context.Log.ShouldBe(["taker 1", "taker 99"]);
    await Task.CompletedTask;
  }

  public static async Task FullDeferredQueue_Should_RefuseTheNextDeferral()
  {
    (DeferLogMachine machine, _, _) = Started();
    for (int i = 0; i < MachineLimits.DeferredQueueCapacity; i++)
    {
      machine.Send(new DeferJob(i));
    }

    InvalidOperationException refusal = Should.Throw<InvalidOperationException>(() => machine.Send(new DeferJob(-1)));

    refusal.Message.ShouldContain("deferred queue is full");
    machine.Deferred.Count.ShouldBe(MachineLimits.DeferredQueueCapacity);
    machine.Configuration.ActiveStates.ShouldBe(["Idle"]);
    await Task.CompletedTask;
  }

  public static async Task StepRow_Should_HoldReleasedSignalsNotYetDispatched()
  {
    (DeferLogMachine machine, DeferCtx context, StepRecorder steps) = Started();
    context.Raise = null;
    machine.Send(new DeferJob(1));
    machine.Send(new DeferJob(2));
    machine.Send(new DeferJob(3));
    machine.Send(new DeferNext());
    machine.Send(new DeferNext());
    machine.Send(new DeferNext());
    int before = steps.Steps.Count;

    machine.Send(new DeferNext());

    MachineStep[] rows = steps.Steps.Skip(before).ToArray();
    rows.Select(static row => row.Signal).ShouldBe<ISignal?>([new DeferNext(), new DeferJob(1), new DeferJob(2), new DeferJob(3)]);
    rows[0].Deferred.ShouldBe([new DeferJob(1), new DeferJob(2), new DeferJob(3)]);
    rows[1].Deferred.ShouldBe([new DeferJob(2), new DeferJob(3)]);
    rows[2].Deferred.ShouldBe([new DeferJob(3)]);
    rows[3].Deferred.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task FullDeferredQueue_Should_RefuseBeforeAViolationTransitionRuns()
  {
    GuardedDeferMachine machine = new();
    GuardedDeferCtx context = new();
    machine.Start(context);
    machine.Send(new GuardedNext());
    machine.Send(new GuardedNext());
    for (int i = 0; i < MachineLimits.DeferredQueueCapacity; i++)
    {
      machine.Send(new GuardedJob(i));
    }

    context.HoldOk = false;

    InvalidOperationException refusal = Should.Throw<InvalidOperationException>(() => machine.Send(new GuardedJob(-1)));

    refusal.Message.ShouldContain("deferred queue is full");
    context.Log.ShouldBeEmpty();
    machine.Configuration.ActiveStates.ShouldBe(["Hold"]);
    machine.Deferred.Count.ShouldBe(MachineLimits.DeferredQueueCapacity);
    machine.Deferred.ShouldNotContain(new GuardedJob(-1));
    await Task.CompletedTask;
  }

  public static async Task ReleasedSignal_Should_ReturnToTheDeferredQueueWhenItsStepFailsBeforeDispatch()
  {
    MachineSnapshot snapshot = new(GuardedDeferMachine.DefinitionHash, new MachineConfiguration(["Wait"])) { Deferred = [new GuardedJob(1)] };
    GuardedDeferMachine machine = new();
    GuardedDeferCtx context = new() { WaitOk = false };
    machine.Restore(snapshot, context);

    Should.Throw<MachineInvariantViolatedException>(() => machine.Send(new GuardedNext()));

    machine.Deferred.ShouldBe([new GuardedJob(1)]);
    context.WaitOk = true;
    machine.Send(new GuardedNext());
    context.Log.ShouldBe(["job 1"]);
    machine.Configuration.ActiveStates.ShouldBe(["Work"]);
    machine.Deferred.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task ReleasedSignal_Should_NotRunAgainWhenItsEffectThrows()
  {
    MachineSnapshot snapshot = new(GuardedDeferMachine.DefinitionHash, new MachineConfiguration(["Wait"])) { Deferred = [new GuardedJob(1)] };
    GuardedDeferMachine machine = new();
    GuardedDeferCtx context = new() { ThrowOnJob = true };
    machine.Restore(snapshot, context);

    Should.Throw<InvalidOperationException>(() => machine.Send(new GuardedNext())).Message.ShouldBe("job 1 failed");

    machine.Deferred.ShouldBeEmpty();
    machine.Configuration.ActiveStates.ShouldBe(["Work"]);
    context.ThrowOnJob = false;
    machine.Send(new GuardedNext());
    context.Log.ShouldBe(["job 1"]);
    machine.Configuration.ActiveStates.ShouldBe(["Hold"]);
    await Task.CompletedTask;
  }

  public static async Task ReleasedSignal_Should_NotBeDeliveredAgainWhenOnUnhandledThrows()
  {
    MachineSnapshot snapshot = new(DeferLogMachine.DefinitionHash, new MachineConfiguration(["Ready"])) { Deferred = [new DeferHold()] };
    DeferLogMachine machine = new();
    DeferCtx context = new() { ThrowOnUnhandled = true };
    machine.Restore(snapshot, context);

    Should.Throw<InvalidOperationException>(() => machine.Send(new DeferNext())).Message.ShouldBe("unhandled hook failed");

    machine.Deferred.ShouldBeEmpty();
    context.ThrowOnUnhandled = false;
    machine.Send(new DeferNext());
    context.Log.ShouldBe(["discarded DeferHold in Ready"]);
    machine.Configuration.ActiveStates.ShouldBe(["Outer", "Waiting"]);
    await Task.CompletedTask;
  }

  public static async Task DeferredQueue_Should_RoundTripThroughASnapshot()
  {
    (DeferLogMachine first, _, _) = Started();
    first.Send(new DeferJob(7));
    first.Send(new DeferNext());
    first.Send(new DeferNext());
    first.Send(new DeferNext());
    MachineSnapshot snapshot = new(DeferLogMachine.DefinitionHash, first.Configuration) { Deferred = first.Deferred };

    DeferLogMachine second = new();
    DeferCtx context = new();
    second.Restore(snapshot, context);
    second.Deferred.ShouldBe([new DeferJob(7)]);
    second.Send(new DeferNext());

    context.Log.ShouldBe(["taker 7"]);
    await Task.CompletedTask;
  }

  public static async Task Restore_Should_RefuseASignalNoStateDefers()
  {
    MachineSnapshot snapshot = new(DeferLogMachine.DefinitionHash, new MachineConfiguration(["Idle"])) { Deferred = [new DeferNext()] };
    DeferLogMachine machine = new();

    MachineConfigurationNotValidException refusal = Should.Throw<MachineConfigurationNotValidException>(() => machine.Restore(snapshot, new DeferCtx()));

    refusal.Message.ShouldContain("DeferNext");
    machine.IsStarted.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task MachineWithoutDeferral_Should_RefuseDeferredSignalsOnRestore()
  {
    MachineSnapshot snapshot = new(CompletionLogMachine.DefinitionHash, new MachineConfiguration(["Start"])) { Deferred = [new CompletionGo()] };
    CompletionLogMachine machine = new();

    Should.Throw<MachineConfigurationNotValidException>(() => machine.Restore(snapshot, new CompletionCtx()))
      .Message.ShouldContain("defers no signal");
    await Task.CompletedTask;
  }

  public static async Task State_deferrableTrigger_Should_ListTheDeferredSignalTypes()
  {
    Region top = DeferLogMachine.Definition().Regions[0];
    State idle = top.Subvertices.OfType<State>().Single(state => state.Name == "Idle");

    idle.DeferrableTriggers.Select(static trigger => trigger.SignalType).ShouldBe([typeof(DeferJob)]);
    await Task.CompletedTask;
  }
}
