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

    public void OnStep(MachineStep machineStep) => Steps.Add(machineStep);
  }

  public static async Task SyncSend_Should_ReturnTheObserversStep()
  {
    GateLogMachine gateLogMachine = new();
    Recorder recorder = new();
    gateLogMachine.MachineStepObserver = recorder;
    gateLogMachine.Start(new RefusalLog());

    GateGo signalGateGo = new();
    MachineStep? machineStep = gateLogMachine.Send(signalGateGo);

    machineStep.ShouldNotBeNull();
    machineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Taken);
    machineStep.Signal.ShouldBeSameAs(signalGateGo);
    machineStep.Reason.ShouldBeNull();
    machineStep.ShouldBeSameAs(recorder.Steps[^1]);
    await Task.CompletedTask;
  }

  public static async Task RefusedSend_Should_ReturnTheReasonAndRaiseSignalRefused()
  {
    GateLogMachine gateLogMachine = new();
    Recorder recorder = new();
    gateLogMachine.MachineStepObserver = recorder;
    List<string> reasons = [];
    gateLogMachine.SignalRefused += refusedSignal => reasons.Add(refusedSignal.Reason);
    gateLogMachine.Start(new RefusalLog());

    MachineStep? machineStep = gateLogMachine.Send(new GateStop());

    machineStep.ShouldNotBeNull();
    machineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    machineStep.Reason.ShouldBe("not running");
    machineStep.ShouldBeSameAs(recorder.Steps[^1]);
    reasons.ShouldBe(["not running"]);
    gateLogMachine.Unhandled.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task RefuseOthers_Should_ReturnTheFactoryReason()
  {
    GateLogMachine gateLogMachine = new();
    gateLogMachine.Start(new RefusalLog());
    gateLogMachine.Send(new GateGo());

    MachineStep? machineStep = gateLogMachine.Send(new GatePing());

    machineStep.ShouldNotBeNull();
    machineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    machineStep.Reason.ShouldBe("busy: ping");
    await Task.CompletedTask;
  }

  public static async Task IgnoredSend_Should_ReturnIgnored()
  {
    GateLogMachine gateLogMachine = new();
    gateLogMachine.Start(new RefusalLog());

    MachineStep? machineStep = gateLogMachine.Send(new GatePing());

    machineStep.ShouldNotBeNull();
    machineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Ignored);
    machineStep.Reason.ShouldBeNull();
    gateLogMachine.Unhandled.ShouldBe(["GatePing in Idle"]);
    await Task.CompletedTask;
  }

  public static async Task DeferredSend_Should_ReturnDeferred()
  {
    DeferLogMachine deferLogMachine = new();
    Recorder recorder = new();
    deferLogMachine.MachineStepObserver = recorder;
    deferLogMachine.Start(new DeferCtx());

    DeferJob signalDeferJob = new(1);
    MachineStep? machineStep = deferLogMachine.Send(signalDeferJob);

    machineStep.ShouldNotBeNull();
    machineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Deferred);
    machineStep.Signal.ShouldBeSameAs(signalDeferJob);
    machineStep.ShouldBeSameAs(recorder.Steps[^1]);
    await Task.CompletedTask;
  }

  public static async Task SendFromABehavior_Should_ReturnNullAndReportTheQueuedStep()
  {
    StepLogMachine stepLogMachine = new();
    Recorder recorder = new();
    stepLogMachine.MachineStepObserver = recorder;
    StepLog stepLog = new() { StepLogMachine = stepLogMachine, SendGoOnEnterB = true };
    stepLogMachine.Start(stepLog);

    MachineStep? outerMachineStep = stepLogMachine.Send(new Go());

    stepLog.SentFromEntryMachineStep.ShouldBeNull();
    outerMachineStep.ShouldNotBeNull();
    outerMachineStep.ShouldBeSameAs(recorder.Steps[1]);
    outerMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Taken);
    outerMachineStep.MachineConfiguration.ActiveStates.ShouldBe(["B"]);
    recorder.Steps[2].MachineStepOutcome.ShouldBe(MachineStepOutcome.Taken);
    recorder.Steps[2].MachineConfiguration.ActiveStates.ShouldBe(["C"]);
    stepLogMachine.State.ShouldBe(Step.C);
    await Task.CompletedTask;
  }

  public static async Task ThrowingStep_Should_PropagateAndLeaveTheMachineRunning()
  {
    StepLogMachine stepLogMachine = new();
    Recorder recorder = new();
    stepLogMachine.MachineStepObserver = recorder;
    StepLog stepLog = new() { StepLogMachine = stepLogMachine };
    stepLogMachine.Start(stepLog);
    stepLogMachine.Send(new Go());
    int reported = recorder.Steps.Count;

    Should.Throw<InvalidOperationException>(() => stepLogMachine.Send(new Fail())).Message.ShouldBe("effect failed");

    recorder.Steps.Count.ShouldBe(reported);
    stepLogMachine.IsStarted.ShouldBeTrue();
    MachineStep? nextMachineStep = stepLogMachine.Send(new Go());
    nextMachineStep.ShouldNotBeNull();
    nextMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Taken);
    stepLogMachine.State.ShouldBe(Step.C);
    await Task.CompletedTask;
  }

  public static async Task OrthogonalSend_Should_ReturnTheObserversStep()
  {
    RefusalOrthoMachine refusalOrthoMachine = new();
    Recorder recorder = new();
    refusalOrthoMachine.MachineStepObserver = recorder;
    refusalOrthoMachine.Start(new RefusalLog());

    SplitGo signalSplitGo = new();
    MachineStep? machineStep = refusalOrthoMachine.Send(signalSplitGo);

    machineStep.ShouldNotBeNull();
    machineStep.Signal.ShouldBeSameAs(signalSplitGo);
    machineStep.ShouldBeSameAs(recorder.Steps[^1]);
    await Task.CompletedTask;
  }

  public static async Task SubmachineHostSend_Should_ReturnTheObserversStep()
  {
    HostLogMachine hostLogMachine = new();
    Recorder recorder = new();
    hostLogMachine.MachineStepObserver = recorder;
    hostLogMachine.Start(new SubCtx());

    SubGo signalSubGo = new();
    MachineStep? machineStep = hostLogMachine.Send(signalSubGo);

    machineStep.ShouldNotBeNull();
    machineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Taken);
    machineStep.Signal.ShouldBeSameAs(signalSubGo);
    machineStep.ShouldBeSameAs(recorder.Steps[^1]);
    await Task.CompletedTask;
  }

  public static async Task SendAsync_Should_ReturnTheObserversStep()
  {
    (DoLogMachine doLogMachine, DoLogCtx contextDoLogCtx, Recorder recorder) = await Working();

    DoPing signalDoPing = new();
    MachineStep machineStep = await doLogMachine.SendAsync(signalDoPing).WaitAsync(Timeout);

    machineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Taken);
    machineStep.Signal.ShouldBeSameAs(signalDoPing);
    machineStep.ShouldBeSameAs(recorder.Steps[^1]);
  }

  public static async Task SendAsync_Refused_Should_ReturnTheReason()
  {
    (DoLogMachine doLogMachine, _, _) = await Working();

    MachineStep machineStep = await doLogMachine.SendAsync(new DoMiss()).WaitAsync(Timeout);

    machineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    machineStep.Reason.ShouldBe("not while working");
  }

  public static async Task SendAsync_Ignored_Should_ReturnIgnored()
  {
    (DoLogMachine doLogMachine, _, _) = await Working();

    MachineStep machineStep = await doLogMachine.SendAsync(new Again()).WaitAsync(Timeout);

    machineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Ignored);
    machineStep.Reason.ShouldBeNull();
  }

  public static async Task SendAsyncFromABehavior_Should_CompleteWithTheQueuedStep()
  {
    (DoLogMachine doLogMachine, DoLogCtx contextDoLogCtx, Recorder recorder) = await Working();
    contextDoLogCtx.Raise = signal =>
    {
      contextDoLogCtx.Raised = doLogMachine.SendAsync(signal);
    };

    await doLogMachine.SendAsync(new DoRaise()).WaitAsync(Timeout);

    (contextDoLogCtx.Raised is not null).ShouldBeTrue();
    contextDoLogCtx.Raised!.IsCompletedSuccessfully.ShouldBeTrue();
    MachineStep raisedMachineStep = await contextDoLogCtx.Raised;
    raisedMachineStep.Signal.ShouldBeOfType<DoPing>();
    raisedMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Taken);
    raisedMachineStep.ShouldBeSameAs(recorder.Steps[^1]);
  }

  public static async Task SendAsync_ThrowingStep_Should_FaultTheCallerAndKeepRunning()
  {
    (DoLogMachine doLogMachine, DoLogCtx contextDoLogCtx, _) = await Working();

    InvalidOperationException failureInvalidOperationException = await Should.ThrowAsync<InvalidOperationException>(doLogMachine.SendAsync(new DoBoom()).WaitAsync(Timeout));
    failureInvalidOperationException.Message.ShouldBe("boom");

    MachineStep machineStep = await doLogMachine.SendAsync(new DoPing()).WaitAsync(Timeout);
    machineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Taken);
    contextDoLogCtx.SyncLog.Snapshot().ShouldContain("ping");
    doLogMachine.Completion.IsCompleted.ShouldBeFalse();
  }

  public static async Task SendAsync_QueuedByAThrowingEffect_Should_FaultThatWaiterAndKeepRunning()
  {
    (DoLogMachine doLogMachine, DoLogCtx contextDoLogCtx, _) = await Working();
    contextDoLogCtx.Raise = signal =>
    {
      contextDoLogCtx.Raised = doLogMachine.SendAsync(signal);
      throw new InvalidOperationException("boom");
    };

    InvalidOperationException failureInvalidOperationException = await Should.ThrowAsync<InvalidOperationException>(doLogMachine.SendAsync(new DoRaise()).WaitAsync(Timeout));
    failureInvalidOperationException.Message.ShouldBe("boom");

    Task<MachineStep> raised = contextDoLogCtx.Raised.ShouldNotBeNull();
    InvalidOperationException droppedInvalidOperationException = await Should.ThrowAsync<InvalidOperationException>(raised.WaitAsync(Timeout));
    droppedInvalidOperationException.Message.ShouldBe("Machine 'do-log' dropped this signal because the step that queued it failed.");

    MachineStep machineStep = await doLogMachine.SendAsync(new DoPing()).WaitAsync(Timeout);
    machineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Taken);
    doLogMachine.Completion.IsCompleted.ShouldBeFalse();
  }

  public static async Task PostAndWaitAsync_Should_ReturnTheStepAndFaultWithoutStopping()
  {
    MachineStep expectedMachineStep = new(new Go(), MachineStepOutcome.Taken, MachineConfiguration.EmptyMachineConfiguration);
    MachineStep laterMachineStep = new(new Again(), MachineStepOutcome.Ignored, MachineConfiguration.EmptyMachineConfiguration);
    int calls = 0;
    MachineMailbox machineMailbox = new("box", (_, _) =>
    {
      calls++;
      if (calls == 1)
      {
        return expectedMachineStep;
      }

      if (calls == 2)
      {
        throw new InvalidOperationException("boom");
      }

      return laterMachineStep;
    });

    MachineStep machineStep = await machineMailbox.PostAndWaitAsync(new Go()).WaitAsync(Timeout);
    machineStep.ShouldBeSameAs(expectedMachineStep);

    InvalidOperationException failureInvalidOperationException = await Should.ThrowAsync<InvalidOperationException>(machineMailbox.PostAndWaitAsync(new Go()).WaitAsync(Timeout));
    failureInvalidOperationException.Message.ShouldBe("boom");
    machineMailbox.Completion.IsCompleted.ShouldBeFalse();

    MachineStep secondMachineStep = await machineMailbox.PostAndWaitAsync(new Again()).WaitAsync(Timeout);
    secondMachineStep.ShouldBeSameAs(laterMachineStep);
  }

  private static async Task<(DoLogMachine Machine, DoLogCtx Context, Recorder Recorder)> Working()
  {
    DoLogCtx contextDoLogCtx = new();
    Recorder recorder = new();
    DoLogMachine doLogMachine = new() { MachineStepObserver = recorder };
    contextDoLogCtx.DoLogMachine = doLogMachine;
    doLogMachine.Start(contextDoLogCtx);
    await contextDoLogCtx.ActivityProbe.RunAsync(0).WaitAsync(Timeout);
    return (doLogMachine, contextDoLogCtx, recorder);
  }
}
