#region Purpose
// The step Send and SendAsync return is the step the observer already received, including a refusal
// reason, an ignored signal, a deferral, a send from a behavior, and a step that throws. A SendAsync
// a behavior queued in a step that then throws faults, and the machine keeps running.
#endregion

using RamaniExamples;

namespace RamaniMachineTests;

[TestTag("Machine")]
public class SendStep_Given_
{
  private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

  [ModuleInitializer]
  internal static void Register() => RegisterTests<SendStep_Given_>();

  private sealed class Recorder : IMachineStepObserver
  {
    public List<MachineStep> Steps { get; } = [];

    public void OnStep(MachineStep step) => Steps.Add(step);
  }

  public static async Task SyncSend_Should_ReturnTheObserversStep()
  {
    GateLogMachine machine = new();
    Recorder recorder = new();
    machine.StepObserver = recorder;
    machine.Start(new RefusalLog());

    GateGo signal = new();
    MachineStep? step = machine.Send(signal);

    step.ShouldNotBeNull();
    step.Outcome.ShouldBe(MachineStepOutcome.Taken);
    step.Signal.ShouldBeSameAs(signal);
    step.Reason.ShouldBeNull();
    step.ShouldBeSameAs(recorder.Steps[^1]);
    await Task.CompletedTask;
  }

  public static async Task RefusedSend_Should_ReturnTheReasonAndRaiseSignalRefused()
  {
    GateLogMachine machine = new();
    Recorder recorder = new();
    machine.StepObserver = recorder;
    List<string> reasons = [];
    machine.SignalRefused += refused => reasons.Add(refused.Reason);
    machine.Start(new RefusalLog());

    MachineStep? step = machine.Send(new GateStop());

    step.ShouldNotBeNull();
    step.Outcome.ShouldBe(MachineStepOutcome.Refused);
    step.Reason.ShouldBe("not running");
    step.ShouldBeSameAs(recorder.Steps[^1]);
    reasons.ShouldBe(["not running"]);
    machine.Unhandled.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task RefuseOthers_Should_ReturnTheFactoryReason()
  {
    GateLogMachine machine = new();
    machine.Start(new RefusalLog());
    machine.Send(new GateGo());

    MachineStep? step = machine.Send(new GatePing());

    step.ShouldNotBeNull();
    step.Outcome.ShouldBe(MachineStepOutcome.Refused);
    step.Reason.ShouldBe("busy: ping");
    await Task.CompletedTask;
  }

  public static async Task IgnoredSend_Should_ReturnIgnored()
  {
    GateLogMachine machine = new();
    machine.Start(new RefusalLog());

    MachineStep? step = machine.Send(new GatePing());

    step.ShouldNotBeNull();
    step.Outcome.ShouldBe(MachineStepOutcome.Ignored);
    step.Reason.ShouldBeNull();
    machine.Unhandled.ShouldBe(["GatePing in Idle"]);
    await Task.CompletedTask;
  }

  public static async Task DeferredSend_Should_ReturnDeferred()
  {
    DeferLogMachine machine = new();
    Recorder recorder = new();
    machine.StepObserver = recorder;
    machine.Start(new DeferCtx());

    DeferJob signal = new(1);
    MachineStep? step = machine.Send(signal);

    step.ShouldNotBeNull();
    step.Outcome.ShouldBe(MachineStepOutcome.Deferred);
    step.Signal.ShouldBeSameAs(signal);
    step.ShouldBeSameAs(recorder.Steps[^1]);
    await Task.CompletedTask;
  }

  public static async Task SendFromABehavior_Should_ReturnNullAndReportTheQueuedStep()
  {
    StepLogMachine machine = new();
    Recorder recorder = new();
    machine.StepObserver = recorder;
    StepLog log = new() { Machine = machine, SendGoOnEnterB = true };
    machine.Start(log);

    MachineStep? outer = machine.Send(new Go());

    log.SentFromEntry.ShouldBeNull();
    outer.ShouldNotBeNull();
    outer.ShouldBeSameAs(recorder.Steps[1]);
    outer.Outcome.ShouldBe(MachineStepOutcome.Taken);
    outer.Configuration.ActiveStates.ShouldBe(["B"]);
    recorder.Steps[2].Outcome.ShouldBe(MachineStepOutcome.Taken);
    recorder.Steps[2].Configuration.ActiveStates.ShouldBe(["C"]);
    machine.State.ShouldBe(Step.C);
    await Task.CompletedTask;
  }

  public static async Task ThrowingStep_Should_PropagateAndLeaveTheMachineRunning()
  {
    StepLogMachine machine = new();
    Recorder recorder = new();
    machine.StepObserver = recorder;
    StepLog log = new() { Machine = machine };
    machine.Start(log);
    machine.Send(new Go());
    int reported = recorder.Steps.Count;

    Should.Throw<InvalidOperationException>(() => machine.Send(new Fail())).Message.ShouldBe("effect failed");

    recorder.Steps.Count.ShouldBe(reported);
    machine.IsStarted.ShouldBeTrue();
    MachineStep? next = machine.Send(new Go());
    next.ShouldNotBeNull();
    next.Outcome.ShouldBe(MachineStepOutcome.Taken);
    machine.State.ShouldBe(Step.C);
    await Task.CompletedTask;
  }

  public static async Task OrthogonalSend_Should_ReturnTheObserversStep()
  {
    RefusalOrthoMachine machine = new();
    Recorder recorder = new();
    machine.StepObserver = recorder;
    machine.Start(new RefusalLog());

    SplitGo signal = new();
    MachineStep? step = machine.Send(signal);

    step.ShouldNotBeNull();
    step.Signal.ShouldBeSameAs(signal);
    step.ShouldBeSameAs(recorder.Steps[^1]);
    await Task.CompletedTask;
  }

  public static async Task SubmachineHostSend_Should_ReturnTheObserversStep()
  {
    HostLogMachine machine = new();
    Recorder recorder = new();
    machine.StepObserver = recorder;
    machine.Start(new SubCtx());

    SubGo signal = new();
    MachineStep? step = machine.Send(signal);

    step.ShouldNotBeNull();
    step.Outcome.ShouldBe(MachineStepOutcome.Taken);
    step.Signal.ShouldBeSameAs(signal);
    step.ShouldBeSameAs(recorder.Steps[^1]);
    await Task.CompletedTask;
  }

  public static async Task SendAsync_Should_ReturnTheObserversStep()
  {
    (DoLogMachine machine, DoLogCtx context, Recorder recorder) = await Working();

    DoPing signal = new();
    MachineStep step = await machine.SendAsync(signal).WaitAsync(Timeout);

    step.Outcome.ShouldBe(MachineStepOutcome.Taken);
    step.Signal.ShouldBeSameAs(signal);
    step.ShouldBeSameAs(recorder.Steps[^1]);
  }

  public static async Task SendAsync_Refused_Should_ReturnTheReason()
  {
    (DoLogMachine machine, _, _) = await Working();

    MachineStep step = await machine.SendAsync(new DoMiss()).WaitAsync(Timeout);

    step.Outcome.ShouldBe(MachineStepOutcome.Refused);
    step.Reason.ShouldBe("not while working");
  }

  public static async Task SendAsync_Ignored_Should_ReturnIgnored()
  {
    (DoLogMachine machine, _, _) = await Working();

    MachineStep step = await machine.SendAsync(new Again()).WaitAsync(Timeout);

    step.Outcome.ShouldBe(MachineStepOutcome.Ignored);
    step.Reason.ShouldBeNull();
  }

  public static async Task SendAsyncFromABehavior_Should_CompleteWithTheQueuedStep()
  {
    (DoLogMachine machine, DoLogCtx context, Recorder recorder) = await Working();
    context.Raise = signal =>
    {
      context.Raised = machine.SendAsync(signal);
    };

    await machine.SendAsync(new DoRaise()).WaitAsync(Timeout);

    (context.Raised is not null).ShouldBeTrue();
    context.Raised!.IsCompletedSuccessfully.ShouldBeTrue();
    MachineStep raised = await context.Raised;
    raised.Signal.ShouldBeOfType<DoPing>();
    raised.Outcome.ShouldBe(MachineStepOutcome.Taken);
    raised.ShouldBeSameAs(recorder.Steps[^1]);
  }

  public static async Task SendAsync_ThrowingStep_Should_FaultTheCallerAndKeepRunning()
  {
    (DoLogMachine machine, DoLogCtx context, _) = await Working();

    InvalidOperationException failure = await Should.ThrowAsync<InvalidOperationException>(machine.SendAsync(new DoBoom()).WaitAsync(Timeout));
    failure.Message.ShouldBe("boom");

    MachineStep step = await machine.SendAsync(new DoPing()).WaitAsync(Timeout);
    step.Outcome.ShouldBe(MachineStepOutcome.Taken);
    context.Log.Snapshot().ShouldContain("ping");
    machine.Completion.IsCompleted.ShouldBeFalse();
  }

  public static async Task SendAsync_QueuedByAThrowingEffect_Should_FaultThatWaiterAndKeepRunning()
  {
    (DoLogMachine machine, DoLogCtx context, _) = await Working();
    context.Raise = signal =>
    {
      context.Raised = machine.SendAsync(signal);
      throw new InvalidOperationException("boom");
    };

    InvalidOperationException failure = await Should.ThrowAsync<InvalidOperationException>(machine.SendAsync(new DoRaise()).WaitAsync(Timeout));
    failure.Message.ShouldBe("boom");

    Task<MachineStep> raised = context.Raised.ShouldNotBeNull();
    InvalidOperationException dropped = await Should.ThrowAsync<InvalidOperationException>(raised.WaitAsync(Timeout));
    dropped.Message.ShouldBe("Machine 'do-log' dropped this signal because the step that queued it failed.");

    MachineStep step = await machine.SendAsync(new DoPing()).WaitAsync(Timeout);
    step.Outcome.ShouldBe(MachineStepOutcome.Taken);
    machine.Completion.IsCompleted.ShouldBeFalse();
  }

  public static async Task PostAndWaitAsync_Should_ReturnTheStepAndFaultWithoutStopping()
  {
    MachineStep expected = new(new Go(), MachineStepOutcome.Taken, MachineConfiguration.Empty);
    MachineStep later = new(new Again(), MachineStepOutcome.Ignored, MachineConfiguration.Empty);
    int calls = 0;
    MachineMailbox mailbox = new("box", (_, _) =>
    {
      calls++;
      if (calls == 1)
      {
        return expected;
      }

      if (calls == 2)
      {
        throw new InvalidOperationException("boom");
      }

      return later;
    });

    MachineStep step = await mailbox.PostAndWaitAsync(new Go()).WaitAsync(Timeout);
    step.ShouldBeSameAs(expected);

    InvalidOperationException failure = await Should.ThrowAsync<InvalidOperationException>(mailbox.PostAndWaitAsync(new Go()).WaitAsync(Timeout));
    failure.Message.ShouldBe("boom");
    mailbox.Completion.IsCompleted.ShouldBeFalse();

    MachineStep second = await mailbox.PostAndWaitAsync(new Again()).WaitAsync(Timeout);
    second.ShouldBeSameAs(later);
  }

  private static async Task<(DoLogMachine Machine, DoLogCtx Context, Recorder Recorder)> Working()
  {
    DoLogCtx context = new();
    Recorder recorder = new();
    DoLogMachine machine = new() { StepObserver = recorder };
    context.Machine = machine;
    machine.Start(context);
    await context.Probe.RunAsync(0).WaitAsync(Timeout);
    return (machine, context, recorder);
  }
}
