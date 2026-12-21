#region Purpose
// Task 008 review round 1 conformance: refusals combined with deferral (14.2.3.4.4) under a full
// deferred queue (M1, M2), and a refusal inside a submachine (14.2.3.4.7) reported by the containing
// machine (M3).
#endregion
#region Design
// The machines are in refusal-composition-machines.cs. A full deferred queue makes Step ask WouldDefer
// before it dispatches; WouldDefer must answer as Dispatch does, so a signal Dispatch refuses is
// Refused, not a DeferredQueueFull throw.
//
// Substate_refusal_under_a_container_deferral_Should_BeRefusedWhenTheDeferredQueueIsFull:
// UML 2.5.1 14.2.3.4.4 (deferrableTrigger) with 14.2.3.9.4 (a substate first): the substate's explicit
// refusal decides before the container's deferral, so with the deferred queue full the signal is
// Refused, as Dispatch would answer, and the queue is unchanged (review M2, inner/outer pair).
//
// Refused_subtype_of_a_deferred_type_Should_BeRefusedWhenTheDeferredQueueIsFull:
// UML 2.5.1 14.2.3.9.2 (a subtype matches a supertype's trigger) with 14.2.3.4.4: a state that defers
// RdBase and refuses RdDerived refuses an RdDerived before it would defer it, also with the deferred
// queue full (review M2, derived/base pair). An RdBase still finds the queue full.
//
// Orthogonal_refusal_beside_a_deferral_Should_BeRefusedWhenTheDeferredQueueIsFull:
// UML 2.5.1 14.2.3.9.4 (one transition per region) with 14.2.3.4.4: an orthogonal machine that both
// defers and refuses compiles (review M1) and, with the deferred queue full, a signal one region
// refuses and no region defers is Refused; one a region defers still finds the queue full.
//
// Submachine_refusal_Should_ShadowTheSubmachineStatesTransitionAndBeReportedOnce:
// UML 2.5.1 14.2.3.4.7 (the submachine sees the signal first) with 14.2.3.9.4: a refusal inside the
// submachine consumes the signal the way a substate's refusal does, so the submachine state's own
// transition on that signal does not fire. The containing machine reports Refused with the
// submachine's reason and raises SignalRefused once (review M3, parent transition).
//
// Submachine_refusal_Should_BeRefusedNotIgnoredWhenTheContainingStateHasNoRow:
// Review M3, parent with no row: a refusal inside the submachine is Refused for the containing
// machine, not Ignored, and carries the reason. A signal neither machine decides is still Ignored once
// (UML 2.5.1 14.2.3.9.1).
#endregion

using RamaniExamples;

namespace RamaniUmlConformance;

[TestTag("Uml")]
public class RefusalComposition_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<RefusalComposition_Given_>();

  private sealed class Recorder : IMachineStepObserver
  {
    public List<MachineStep> Steps { get; } = [];

    public List<string> Events { get; } = [];

    public void OnStep(MachineStep machineStep) => Steps.Add(machineStep);

    public MachineStep LastMachineStep => Steps[^1];
  }

  private static (RefusalDeferMachine Machine, Recorder Recorder) FullDeferQueue()
  {
    RefusalDeferMachine refusalDeferMachine = new();
    Recorder recorder = new();
    refusalDeferMachine.MachineStepObserver = recorder;
    refusalDeferMachine.SignalRefused += refusedSignal => recorder.Events.Add($"refused {refusedSignal.Signal.GetType().Name}: {refusedSignal.Reason}");
    refusalDeferMachine.Start(new RefusalLog());
    for (int i = 0; i < MachineLimits.DeferredQueueCapacity; i++)
    {
      refusalDeferMachine.Send(new RdBase(i));
    }

    refusalDeferMachine.Deferred.Count.ShouldBe(MachineLimits.DeferredQueueCapacity);
    return (refusalDeferMachine, recorder);
  }

  public static async Task Substate_refusal_under_a_container_deferral_Should_BeRefusedWhenTheDeferredQueueIsFull()
  {
    (RefusalDeferMachine refusalDeferMachine, Recorder recorder) = FullDeferQueue();

    refusalDeferMachine.Send(new RdHold());

    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.LastMachineStep.Reason.ShouldBe("inner refuses hold");
    recorder.Events.ShouldBe(["refused RdHold: inner refuses hold"]);
    refusalDeferMachine.Deferred.Count.ShouldBe(MachineLimits.DeferredQueueCapacity);
    await Task.CompletedTask;
  }

  public static async Task Refused_subtype_of_a_deferred_type_Should_BeRefusedWhenTheDeferredQueueIsFull()
  {
    (RefusalDeferMachine refusalDeferMachine, Recorder recorder) = FullDeferQueue();

    refusalDeferMachine.Send(new RdDerived(-1));

    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.LastMachineStep.Reason.ShouldBe("derived refused");
    Should.Throw<InvalidOperationException>(() => refusalDeferMachine.Send(new RdBase(-1))).Message.ShouldContain("deferred queue is full");
    refusalDeferMachine.Deferred.Count.ShouldBe(MachineLimits.DeferredQueueCapacity);
    await Task.CompletedTask;
  }

  public static async Task Orthogonal_refusal_beside_a_deferral_Should_BeRefusedWhenTheDeferredQueueIsFull()
  {
    RefusalOrthoDeferMachine refusalOrthoDeferMachine = new();
    Recorder recorder = new();
    refusalOrthoDeferMachine.MachineStepObserver = recorder;
    refusalOrthoDeferMachine.Start(new RefusalLog());
    for (int i = 0; i < MachineLimits.DeferredQueueCapacity; i++)
    {
      refusalOrthoDeferMachine.Send(new OdHold(i));
    }

    refusalOrthoDeferMachine.Send(new OdStop());

    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.LastMachineStep.Reason.ShouldBe("b says stop is not legal");
    Should.Throw<InvalidOperationException>(() => refusalOrthoDeferMachine.Send(new OdHold(-1))).Message.ShouldContain("deferred queue is full");
    refusalOrthoDeferMachine.Deferred.Count.ShouldBe(MachineLimits.DeferredQueueCapacity);
    await Task.CompletedTask;
  }

  private static (RsHostMachine Machine, RefusalLog Log, Recorder Recorder) Hosting()
  {
    RsHostMachine rsHostMachine = new();
    RefusalLog refusalLog = new();
    Recorder recorder = new();
    rsHostMachine.MachineStepObserver = recorder;
    rsHostMachine.SignalIgnored += ignoredSignal => recorder.Events.Add($"ignored {ignoredSignal.Signal.GetType().Name}");
    rsHostMachine.SignalRefused += refusedSignal => recorder.Events.Add($"refused {refusedSignal.Signal.GetType().Name}: {refusedSignal.Reason}");
    rsHostMachine.Start(refusalLog);
    rsHostMachine.Send(new RsEnter());
    rsHostMachine.State.ShouldBe(RsHost.Hosting);
    return (rsHostMachine, refusalLog, recorder);
  }

  public static async Task Submachine_refusal_Should_ShadowTheSubmachineStatesTransitionAndBeReportedOnce()
  {
    (RsHostMachine rsHostMachine, RefusalLog refusalLog, Recorder recorder) = Hosting();

    rsHostMachine.Send(new RsKnock());

    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.LastMachineStep.Reason.ShouldBe("inner refuses knock");
    recorder.Events.ShouldBe(["refused RsKnock: inner refuses knock"]);
    rsHostMachine.State.ShouldBe(RsHost.Hosting);
    refusalLog.Entries.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Submachine_refusal_Should_BeRefusedNotIgnoredWhenTheContainingStateHasNoRow()
  {
    (RsHostMachine rsHostMachine, _, Recorder recorder) = Hosting();

    rsHostMachine.Send(new RsTap());

    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.LastMachineStep.Reason.ShouldBe("inner refuses tap");

    rsHostMachine.Send(new RsPing());

    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Ignored);
    recorder.LastMachineStep.Reason.ShouldBeNull();
    recorder.Events.ShouldBe(["refused RsTap: inner refuses tap", "ignored RsPing"]);
    rsHostMachine.State.ShouldBe(RsHost.Hosting);
    await Task.CompletedTask;
  }
}
