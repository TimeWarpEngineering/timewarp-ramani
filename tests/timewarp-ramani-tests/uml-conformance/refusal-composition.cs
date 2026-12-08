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

    public void OnStep(MachineStep step) => Steps.Add(step);

    public MachineStep Last => Steps[^1];
  }

  private static (RefusalDeferMachine Machine, Recorder Recorder) FullDeferQueue()
  {
    RefusalDeferMachine machine = new();
    Recorder recorder = new();
    machine.StepObserver = recorder;
    machine.SignalRefused += refused => recorder.Events.Add($"refused {refused.Signal.GetType().Name}: {refused.Reason}");
    machine.Start(new RefusalLog());
    for (int i = 0; i < MachineLimits.DeferredQueueCapacity; i++)
    {
      machine.Send(new RdBase(i));
    }

    machine.Deferred.Count.ShouldBe(MachineLimits.DeferredQueueCapacity);
    return (machine, recorder);
  }

  public static async Task Substate_refusal_under_a_container_deferral_Should_BeRefusedWhenTheDeferredQueueIsFull()
  {
    (RefusalDeferMachine machine, Recorder recorder) = FullDeferQueue();

    machine.Send(new RdHold());

    recorder.Last.Outcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.Last.Reason.ShouldBe("inner refuses hold");
    recorder.Events.ShouldBe(["refused RdHold: inner refuses hold"]);
    machine.Deferred.Count.ShouldBe(MachineLimits.DeferredQueueCapacity);
    await Task.CompletedTask;
  }

  public static async Task Refused_subtype_of_a_deferred_type_Should_BeRefusedWhenTheDeferredQueueIsFull()
  {
    (RefusalDeferMachine machine, Recorder recorder) = FullDeferQueue();

    machine.Send(new RdDerived(-1));

    recorder.Last.Outcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.Last.Reason.ShouldBe("derived refused");
    Should.Throw<InvalidOperationException>(() => machine.Send(new RdBase(-1))).Message.ShouldContain("deferred queue is full");
    machine.Deferred.Count.ShouldBe(MachineLimits.DeferredQueueCapacity);
    await Task.CompletedTask;
  }

  public static async Task Orthogonal_refusal_beside_a_deferral_Should_BeRefusedWhenTheDeferredQueueIsFull()
  {
    RefusalOrthoDeferMachine machine = new();
    Recorder recorder = new();
    machine.StepObserver = recorder;
    machine.Start(new RefusalLog());
    for (int i = 0; i < MachineLimits.DeferredQueueCapacity; i++)
    {
      machine.Send(new OdHold(i));
    }

    machine.Send(new OdStop());

    recorder.Last.Outcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.Last.Reason.ShouldBe("b says stop is not legal");
    Should.Throw<InvalidOperationException>(() => machine.Send(new OdHold(-1))).Message.ShouldContain("deferred queue is full");
    machine.Deferred.Count.ShouldBe(MachineLimits.DeferredQueueCapacity);
    await Task.CompletedTask;
  }

  private static (RsHostMachine Machine, RefusalLog Log, Recorder Recorder) Hosting()
  {
    RsHostMachine machine = new();
    RefusalLog log = new();
    Recorder recorder = new();
    machine.StepObserver = recorder;
    machine.SignalIgnored += ignored => recorder.Events.Add($"ignored {ignored.Signal.GetType().Name}");
    machine.SignalRefused += refused => recorder.Events.Add($"refused {refused.Signal.GetType().Name}: {refused.Reason}");
    machine.Start(log);
    machine.Send(new RsEnter());
    machine.State.ShouldBe(RsHost.Hosting);
    return (machine, log, recorder);
  }

  public static async Task Submachine_refusal_Should_ShadowTheSubmachineStatesTransitionAndBeReportedOnce()
  {
    (RsHostMachine machine, RefusalLog log, Recorder recorder) = Hosting();

    machine.Send(new RsKnock());

    recorder.Last.Outcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.Last.Reason.ShouldBe("inner refuses knock");
    recorder.Events.ShouldBe(["refused RsKnock: inner refuses knock"]);
    machine.State.ShouldBe(RsHost.Hosting);
    log.Entries.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Submachine_refusal_Should_BeRefusedNotIgnoredWhenTheContainingStateHasNoRow()
  {
    (RsHostMachine machine, _, Recorder recorder) = Hosting();

    machine.Send(new RsTap());

    recorder.Last.Outcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.Last.Reason.ShouldBe("inner refuses tap");

    machine.Send(new RsPing());

    recorder.Last.Outcome.ShouldBe(MachineStepOutcome.Ignored);
    recorder.Last.Reason.ShouldBeNull();
    recorder.Events.ShouldBe(["refused RsTap: inner refuses tap", "ignored RsPing"]);
    machine.State.ShouldBe(RsHost.Hosting);
    await Task.CompletedTask;
  }
}
