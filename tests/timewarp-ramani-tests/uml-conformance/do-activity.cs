#region Purpose
// UML 2.5.1 conformance: the doActivity (14.2.3.4.3, 14.2.3.4.6), its completion event (14.2.3.8.3)
// and run-to-completion with the event pump (14.2.3.9.1), on DoLogMachine, CompositeDoMachine and
// DoFaultMachine.
#endregion
#region Design
// One test per normative rule, named after the rule, citing the sub-clause. Ramani decisions (stale
// ends, the fault policy, host cancellation, restore, step failures on the pump) are marked
// "Ramani". The activity is ActivityProbe, so the test decides when each run ends. Waits use the
// machine's surface (SendAsync, WhenIdleAsync, Completion); where a test must know that an activity
// end is queued behind a blocked step, it polls the mailbox's QueuedCount through a test seam.
//
// DoActivity_Should_StartAfterTheEntryBehaviorCompletes:
// 14.2.3.4.3: "the doActivity Behavior commences execution when the State is entered but only after
// the State entry Behavior has completed."
//
// DoActivity_Should_ExecuteConcurrentlyWithItsState:
// 14.2.3.4.3: the doActivity "executes concurrently with the State": signals are handled while it runs.
//
// OngoingDoActivity_Should_BeAbortedBeforeTheExitBehavior:
// 14.2.3.4.6: "If there is an ongoing doActivity Behavior, it is aborted before the exit Behavior
// is executed." Ramani: abort is the activity's token, cancelled before Exit_ runs the exit behavior.
//
// SimpleStateWithDoActivity_Should_CompleteWhenTheDoActivityCompletes:
// 14.2.3.8.3: "In case of simple States, a completion event is generated when the associated entry
// and doActivity Behaviors have completed executing." Not on entry, as for a state without one.
//
// CompositeWithDoActivity_Should_WaitForTheDoActivityAfterItsRegionIsFinal:
// 14.2.3.8.3: a composite State completes when its Region has reached a FinalState and its entry
// and doActivity Behaviors have completed. Region first, activity second.
//
// CompositeWithDoActivity_Should_WaitForItsRegionAfterTheDoActivityCompletes:
// 14.2.3.8.3, the other order: the activity completes first, the region reaches its FinalState later.
//
// InternalTransition_Should_NotAbortTheDoActivity:
// 14.2.3.8.1: an internal transition "does not exit or enter" its State, so the doActivity keeps running.
//
// ExternalSelfTransition_Should_AbortAndRestartTheDoActivity:
// 14.2.3.8.1: an external self-transition exits and re-enters its State, so the doActivity is
// aborted and started again; Ramani gives the new run a new activation id.
//
// ActivityEnd_Should_WaitUntilTheRunningStepCompletes:
// 14.2.3.9.1: an event is dispatched only when the previous one is fully processed. A doActivity
// that ends while a step runs is handled after that step, never on its own thread.
//
// ActivityEnd_Should_BeDispatchedBeforePendingSignals:
// 14.2.3.8.3: "Completion events have dispatching priority": the activity's end is dispatched ahead
// of a signal that was queued before it.
//
// SignalSentByABehavior_Should_RunAfterItsStepBeforeQueuedSignals:
// 14.2.3.9.1 (Ramani): a signal a behavior sends during a step is not handled re-entrantly; it runs
// right after that step, before signals queued on the pump earlier.
//
// StaleActivityEnd_Should_BeDroppedAndCounted:
// Ramani: an activity end whose activation is not current (its state was exited) is dropped and counted.
//
// HostCancellation_Should_EndTheDoActivityWithoutAFault:
// Ramani (example.md): a host shutdown is not a fault. The activity ends with OperationCanceledException,
// nothing is posted, the state stays, and Completion is cancelled.
//
// Fault_Should_BeHandledByTheOwningStateFirst:
// Ramani fault policy (14.2.3.9.4 priority): a fault goes to the owning state's rows first, most
// specific exception type first.
//
// Fault_Should_FallThroughToTheContainer:
// Ramani fault policy: a false guard falls through; the container's rows come next (14.2.3.9.4).
//
// UnhandledFault_Should_FailTheMachineWithATypedException:
// Ramani fault policy (060-007 violation policy): no enabled fault row fails the machine with a typed
// exception on Completion. Configuration and history are restored while context and external effects remain.
//
// FailedStepSentWithSendAsync_Should_FaultTheCallerOnly:
// Ramani (MachineMailbox): a step that throws reaches the SendAsync caller, and the machine keeps running.
//
// FailedStepSentWithSend_Should_FailTheMachine:
// Ramani (MachineMailbox): a failed step nobody awaits fails the machine: Completion faults and the
// pump refuses later signals.
//
// ActivityEndAfterThePumpStopped_Should_BeIgnoredWithoutThrowing:
// Ramani (MachineMailbox): an activity end that arrives after the pump stopped is ignored. It does
// not throw into the activity's wrapper, which would post a fault for an end that was never queued.
//
// Restore_Should_RestartTheDoActivityWithoutTheEntryBehavior:
// 14.2.3.4.5 (Ramani): restore runs no entry behavior, but a restored state with a doActivity starts
// it again: the activity is execution, not configuration.
#endregion

using RamaniExamples;

namespace RamaniUmlConformance;

[TestTag("Uml")]
public class DoActivity_Given_
{
  private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

  [ModuleInitializer]
  internal static void Register() => RegisterTests<DoActivity_Given_>();

  private sealed class StepLog : IMachineStepObserver
  {
    private readonly List<string> Steps = [];

    public void OnStep(MachineStep machineStep)
    {
      lock (Steps)
      {
        Steps.Add(machineStep.Signal is null ? "Started" : $"{machineStep.Signal.GetType().Name}:{machineStep.MachineStepOutcome}");
      }
    }

    public string[] Snapshot()
    {
      lock (Steps)
      {
        return Steps.ToArray();
      }
    }
  }

  private static (DoLogMachine Machine, DoLogCtx Context, StepLog Steps) Started(CancellationToken hostCancellationToken = default)
  {
    DoLogCtx contextDoLogCtx = new();
    StepLog stepsStepLog = new();
    DoLogMachine doLogMachine = new() { MachineStepObserver = stepsStepLog, HostCancellation = hostCancellationToken };
    contextDoLogCtx.DoLogMachine = doLogMachine;
    contextDoLogCtx.Raise = doLogMachine.Send;
    doLogMachine.Start(contextDoLogCtx);
    return (doLogMachine, contextDoLogCtx, stepsStepLog);
  }

  private static async Task UntilAsync(Func<bool> condition)
  {
    DateTime deadline = DateTime.UtcNow + Timeout;
    while (!condition())
    {
      DateTime.UtcNow.ShouldBeLessThan(deadline, "condition not reached");
      await Task.Delay(5);
    }
  }

  public static async Task DoActivity_Should_StartAfterTheEntryBehaviorCompletes()
  {
    (_, DoLogCtx contextDoLogCtx, _) = Started();

    ProbeRun probeRun = await contextDoLogCtx.ActivityProbe.RunAsync(0);

    probeRun.LogAtStart.ShouldBe(["entry Working"]);
  }

  public static async Task DoActivity_Should_ExecuteConcurrentlyWithItsState()
  {
    (DoLogMachine doLogMachine, DoLogCtx contextDoLogCtx, _) = Started();
    ProbeRun probeRun = await contextDoLogCtx.ActivityProbe.RunAsync(0);

    await doLogMachine.SendAsync(new DoPing()).WaitAsync(Timeout);
    await doLogMachine.SendAsync(new DoPing()).WaitAsync(Timeout);

    probeRun.ResultTaskCompletionSource.Task.IsCompleted.ShouldBeFalse();
    contextDoLogCtx.SyncLog.Snapshot().ShouldBe(["entry Working", "ping", "ping"]);
    doLogMachine.State.ShouldBe(DoLog.Working);
  }

  public static async Task OngoingDoActivity_Should_BeAbortedBeforeTheExitBehavior()
  {
    (DoLogMachine doLogMachine, DoLogCtx contextDoLogCtx, _) = Started();
    ProbeRun probeRun = await contextDoLogCtx.ActivityProbe.RunAsync(0);

    await doLogMachine.SendAsync(new DoLeave()).WaitAsync(Timeout);
    await doLogMachine.WhenIdleAsync().WaitAsync(Timeout);

    doLogMachine.State.ShouldBe(DoLog.Left);
    contextDoLogCtx.WasAbortedAtExit.ShouldBe(true);
    probeRun.UnwoundTaskCompletionSource.Task.IsCompleted.ShouldBeTrue("WhenIdleAsync waits for an exited state's activity to unwind");
  }

  public static async Task SimpleStateWithDoActivity_Should_CompleteWhenTheDoActivityCompletes()
  {
    (DoLogMachine doLogMachine, DoLogCtx contextDoLogCtx, StepLog stepsStepLog) = Started();
    ProbeRun probeRun = await contextDoLogCtx.ActivityProbe.RunAsync(0);
    doLogMachine.State.ShouldBe(DoLog.Working);

    probeRun.ResultTaskCompletionSource.SetResult(42);
    await doLogMachine.Completion.WaitAsync(Timeout);

    doLogMachine.State.ShouldBe(DoLog.Finished);
    contextDoLogCtx.SyncLog.Snapshot().ShouldBe(["entry Working", "exit Working", "completion Working result 42"]);
    stepsStepLog.Snapshot().ShouldBe(["Started", "DoActivityCompleted:Taken"]);
  }

  public static async Task CompositeWithDoActivity_Should_WaitForTheDoActivityAfterItsRegionIsFinal()
  {
    CompositeDoCtx contextCompositeDoCtx = new();
    CompositeDoMachine compositeDoMachine = new();
    compositeDoMachine.Start(contextCompositeDoCtx);
    ProbeRun probeRun = await contextCompositeDoCtx.ActivityProbe.RunAsync(0);

    await compositeDoMachine.SendAsync(new BoxNext()).WaitAsync(Timeout);
    compositeDoMachine.MachineConfiguration.ActiveStates.ShouldBe(["Box", "BoxEnd"]);

    probeRun.ResultTaskCompletionSource.SetResult(1);
    await compositeDoMachine.Completion.WaitAsync(Timeout);
    compositeDoMachine.State.ShouldBe(CompositeDo.After);
    contextCompositeDoCtx.SyncLog.Snapshot().ShouldBe(["entry Box", "entry BoxA", "completion Box"]);
  }

  public static async Task CompositeWithDoActivity_Should_WaitForItsRegionAfterTheDoActivityCompletes()
  {
    CompositeDoCtx contextCompositeDoCtx = new();
    CompositeDoMachine compositeDoMachine = new();
    compositeDoMachine.Start(contextCompositeDoCtx);
    ProbeRun probeRun = await contextCompositeDoCtx.ActivityProbe.RunAsync(0);

    probeRun.ResultTaskCompletionSource.SetResult(1);
    await probeRun.UnwoundTaskCompletionSource.Task.WaitAsync(Timeout);
    await UntilAsync(() => compositeDoMachine.Completion.IsCompleted || compositeDoMachine.MachineConfiguration.ActiveStates.Contains("BoxA"));
    await compositeDoMachine.WhenIdleAsync().WaitAsync(Timeout);
    compositeDoMachine.MachineConfiguration.ActiveStates.ShouldBe(["Box", "BoxA"]);

    await compositeDoMachine.SendAsync(new BoxNext()).WaitAsync(Timeout);
    await compositeDoMachine.Completion.WaitAsync(Timeout);
    compositeDoMachine.State.ShouldBe(CompositeDo.After);
  }

  public static async Task InternalTransition_Should_NotAbortTheDoActivity()
  {
    (DoLogMachine doLogMachine, DoLogCtx contextDoLogCtx, _) = Started();
    ProbeRun probeRun = await contextDoLogCtx.ActivityProbe.RunAsync(0);
    long activation = doLogMachine.WorkingActivationId;

    await doLogMachine.SendAsync(new DoPing()).WaitAsync(Timeout);

    probeRun.CancellationToken.IsCancellationRequested.ShouldBeFalse();
    doLogMachine.WorkingActivationId.ShouldBe(activation);
  }

  public static async Task ExternalSelfTransition_Should_AbortAndRestartTheDoActivity()
  {
    (DoLogMachine doLogMachine, DoLogCtx contextDoLogCtx, _) = Started();
    ProbeRun firstProbeRun = await contextDoLogCtx.ActivityProbe.RunAsync(0);
    long a1 = doLogMachine.WorkingActivationId;

    await doLogMachine.SendAsync(new DoRestart()).WaitAsync(Timeout);
    ProbeRun secondProbeRun = await contextDoLogCtx.ActivityProbe.RunAsync(1);

    firstProbeRun.CancellationToken.IsCancellationRequested.ShouldBeTrue();
    secondProbeRun.CancellationToken.IsCancellationRequested.ShouldBeFalse();
    doLogMachine.WorkingActivationId.ShouldNotBe(a1);
    contextDoLogCtx.SyncLog.Snapshot().ShouldBe(["entry Working", "exit Working", "entry Working"]);
  }

  public static async Task ActivityEnd_Should_WaitUntilTheRunningStepCompletes()
  {
    (DoLogMachine doLogMachine, DoLogCtx contextDoLogCtx, StepLog stepsStepLog) = Started();
    ProbeRun probeRun = await contextDoLogCtx.ActivityProbe.RunAsync(0);
    doLogMachine.Send(new DoHold());
    await contextDoLogCtx.HoldingTaskCompletionSource.Task.WaitAsync(Timeout);

    probeRun.ResultTaskCompletionSource.SetResult(7);
    await UntilAsync(() => doLogMachine.QueuedItems == 1);
    doLogMachine.State.ShouldBe(DoLog.Working);
    contextDoLogCtx.SyncLog.Snapshot().ShouldBe(["entry Working", "hold"]);

    contextDoLogCtx.ReleaseManualResetEventSlim.Set();
    await doLogMachine.Completion.WaitAsync(Timeout);
    stepsStepLog.Snapshot().ShouldBe(["Started", "DoHold:Taken", "DoActivityCompleted:Taken"]);
  }

  public static async Task ActivityEnd_Should_BeDispatchedBeforePendingSignals()
  {
    (DoLogMachine doLogMachine, DoLogCtx contextDoLogCtx, StepLog stepsStepLog) = Started();
    ProbeRun probeRun = await contextDoLogCtx.ActivityProbe.RunAsync(0);
    doLogMachine.Send(new DoHold());
    await contextDoLogCtx.HoldingTaskCompletionSource.Task.WaitAsync(Timeout);
    doLogMachine.Send(new DoLeave());

    probeRun.ResultTaskCompletionSource.SetResult(7);
    await UntilAsync(() => doLogMachine.QueuedItems == 2);
    contextDoLogCtx.ReleaseManualResetEventSlim.Set();
    await doLogMachine.Completion.WaitAsync(Timeout);
    await doLogMachine.WhenIdleAsync().WaitAsync(Timeout);

    doLogMachine.State.ShouldBe(DoLog.Finished);
    stepsStepLog.Snapshot().ShouldBe(["Started", "DoHold:Taken", "DoActivityCompleted:Taken", "DoLeave:Ignored"]);
  }

  public static async Task SignalSentByABehavior_Should_RunAfterItsStepBeforeQueuedSignals()
  {
    (DoLogMachine doLogMachine, DoLogCtx contextDoLogCtx, _) = Started();
    await contextDoLogCtx.ActivityProbe.RunAsync(0);
    doLogMachine.Send(new DoHold());
    await contextDoLogCtx.HoldingTaskCompletionSource.Task.WaitAsync(Timeout);
    doLogMachine.Send(new DoRaise());
    doLogMachine.Send(new DoLeave());

    contextDoLogCtx.ReleaseManualResetEventSlim.Set();
    await doLogMachine.Completion.WaitAsync(Timeout);

    contextDoLogCtx.SyncLog.Snapshot().ShouldBe(["entry Working", "hold", "raised", "ping", "exit Working"]);
  }

  public static async Task StaleActivityEnd_Should_BeDroppedAndCounted()
  {
    DoLogCtx contextDoLogCtx = new();
    contextDoLogCtx.ActivityProbe.IgnoreCancellation = true;
    DoLogMachine doLogMachine = new();
    doLogMachine.Start(contextDoLogCtx);
    ProbeRun probeRun = await contextDoLogCtx.ActivityProbe.RunAsync(0);
    await doLogMachine.SendAsync(new DoLeave()).WaitAsync(Timeout);

    probeRun.ResultTaskCompletionSource.SetResult(5);
    await doLogMachine.WhenIdleAsync().WaitAsync(Timeout);

    doLogMachine.DroppedActivityEnds.ShouldBe(1);
    doLogMachine.State.ShouldBe(DoLog.Left);
    contextDoLogCtx.Result.ShouldBe(0, "a dropped end runs no result behavior");
  }

  public static async Task HostCancellation_Should_EndTheDoActivityWithoutAFault()
  {
    using CancellationTokenSource hostCancellationTokenSource = new();
    (DoLogMachine doLogMachine, DoLogCtx contextDoLogCtx, StepLog stepsStepLog) = Started(hostCancellationTokenSource.Token);
    ProbeRun probeRun = await contextDoLogCtx.ActivityProbe.RunAsync(0);

    await hostCancellationTokenSource.CancelAsync();
    await probeRun.UnwoundTaskCompletionSource.Task.WaitAsync(Timeout);
    await doLogMachine.WhenIdleAsync().WaitAsync(Timeout);
    await Task.Delay(50);

    doLogMachine.Completion.IsCanceled.ShouldBeTrue();
    doLogMachine.State.ShouldBe(DoLog.Working);
    doLogMachine.DroppedActivityEnds.ShouldBe(0);
    stepsStepLog.Snapshot().ShouldBe(["Started"]);
  }

  public static async Task Fault_Should_BeHandledByTheOwningStateFirst()
  {
    DoFaultCtx contextDoFaultCtx = new() { ToThrowException = new ArgumentNullException("path") };
    DoFaultMachine doFaultMachine = new();
    doFaultMachine.Start(contextDoFaultCtx);

    await doFaultMachine.Completion.WaitAsync(Timeout);

    doFaultMachine.State.ShouldBe(DoFault.ArgumentCaught);
    contextDoFaultCtx.SyncLog.Snapshot().ShouldBe(["Inner caught ArgumentNullException from Inner"]);
  }

  public static async Task Fault_Should_FallThroughToTheContainer()
  {
    DoFaultCtx contextDoFaultCtx = new() { ToThrowException = new InvalidOperationException("broken") };
    DoFaultMachine doFaultMachine = new();
    doFaultMachine.Start(contextDoFaultCtx);

    await doFaultMachine.Completion.WaitAsync(Timeout);

    doFaultMachine.State.ShouldBe(DoFault.Caught);
    contextDoFaultCtx.SyncLog.Snapshot().ShouldBe(["Outer caught InvalidOperationException from Inner"]);
  }

  public static async Task UnhandledFault_Should_FailTheMachineWithATypedException()
  {
    DoFaultCtx contextDoFaultCtx = new() { ToThrowException = new ArgumentException("bad"), TakeArgument = false };
    DoFaultMachine doFaultMachine = new();
    doFaultMachine.Start(contextDoFaultCtx);

    MachineDoActivityFaultedException failureMachineDoActivityFaultedException = await Should.ThrowAsync<MachineDoActivityFaultedException>(doFaultMachine.Completion.WaitAsync(Timeout));

    failureMachineDoActivityFaultedException.State.ShouldBe("Inner");
    failureMachineDoActivityFaultedException.Message.ShouldContain("Configuration and history are restored. Context and external effects remain.");
    failureMachineDoActivityFaultedException.InnerException.ShouldBeOfType<ArgumentException>();
    doFaultMachine.MachineConfiguration.ActiveStates.ShouldBe(["Outer", "Inner"]);
    Should.Throw<InvalidOperationException>(() => doFaultMachine.Send(new BoxNext()));
  }

  public static async Task FailedStepSentWithSendAsync_Should_FaultTheCallerOnly()
  {
    (DoLogMachine doLogMachine, DoLogCtx contextDoLogCtx, _) = Started();
    ProbeRun probeRun = await contextDoLogCtx.ActivityProbe.RunAsync(0);

    InvalidOperationException failureInvalidOperationException = await Should.ThrowAsync<InvalidOperationException>(doLogMachine.SendAsync(new DoBoom()).WaitAsync(Timeout));
    failureInvalidOperationException.Message.ShouldBe("boom");

    await doLogMachine.SendAsync(new DoPing()).WaitAsync(Timeout);
    contextDoLogCtx.SyncLog.Snapshot().ShouldContain("ping");
    doLogMachine.Completion.IsCompleted.ShouldBeFalse();
    probeRun.CancellationToken.IsCancellationRequested.ShouldBeFalse();
    await doLogMachine.SendAsync(new DoLeave()).WaitAsync(Timeout);
  }

  public static async Task FailedStepSentWithSend_Should_FailTheMachine()
  {
    (DoLogMachine doLogMachine, DoLogCtx contextDoLogCtx, _) = Started();
    ProbeRun probeRun = await contextDoLogCtx.ActivityProbe.RunAsync(0);

    doLogMachine.Send(new DoBoom());

    InvalidOperationException failureInvalidOperationException = await Should.ThrowAsync<InvalidOperationException>(doLogMachine.Completion.WaitAsync(Timeout));
    failureInvalidOperationException.Message.ShouldBe("boom");
    probeRun.CancellationToken.IsCancellationRequested.ShouldBeTrue();
    await doLogMachine.WhenIdleAsync().WaitAsync(Timeout);
    probeRun.UnwoundTaskCompletionSource.Task.IsCompleted.ShouldBeTrue();
    Should.Throw<InvalidOperationException>(() => doLogMachine.Send(new DoPing()));
  }

  public static async Task ActivityEndAfterThePumpStopped_Should_BeIgnoredWithoutThrowing()
  {
    MachineMailbox machineMailbox = new("Stopped", static (_, _) => throw new InvalidOperationException("boom"));
    machineMailbox.Post(new DoActivityCompleted("Working", 1, null));
    await Should.ThrowAsync<InvalidOperationException>(machineMailbox.Completion.WaitAsync(Timeout));

    Should.NotThrow(() => machineMailbox.PostActivityEnd(new DoActivityCompleted("Working", 2, null)));
    Should.NotThrow(() => machineMailbox.PostActivityEnd(new DoActivityFaulted("Working", 2, new InvalidOperationException("late"))));
    machineMailbox.QueuedCount.ShouldBe(0);
    Should.Throw<InvalidOperationException>(() => machineMailbox.Post(new DoActivityCompleted("Working", 3, null)));
  }

  public static async Task RestoreFinalState_Should_CompleteBothRestoreForms()
  {
    DoLogMachine fromStateDoLogMachine = new();
    fromStateDoLogMachine.Restore(DoLog.Finished, new DoLogCtx());
    await fromStateDoLogMachine.Completion.WaitAsync(Timeout);

    DoLogMachine fromSnapshotDoLogMachine = new();
    fromSnapshotDoLogMachine.Restore(new MachineSnapshot(DoLogMachine.DefinitionHash, new MachineConfiguration(["Finished"])), new DoLogCtx());
    await fromSnapshotDoLogMachine.Completion.WaitAsync(Timeout);
  }

  public static async Task Restore_Should_RestartTheDoActivityWithoutTheEntryBehavior()
  {
    DoLogCtx contextDoLogCtx = new();
    DoLogMachine doLogMachine = new();
    doLogMachine.Restore(new MachineSnapshot(DoLogMachine.DefinitionHash, new MachineConfiguration(["Working"])), contextDoLogCtx);

    ProbeRun probeRun = await contextDoLogCtx.ActivityProbe.RunAsync(0);

    probeRun.LogAtStart.ShouldBeEmpty();
    probeRun.ResultTaskCompletionSource.SetResult(3);
    await doLogMachine.Completion.WaitAsync(Timeout);
    doLogMachine.State.ShouldBe(DoLog.Finished);
    contextDoLogCtx.SyncLog.Snapshot().ShouldBe(["exit Working", "completion Working result 3"]);
  }

  public static async Task FailedCompletion_Should_NotRelaunchFinishedActivity()
  {
    (DoLogMachine doLogMachine, DoLogCtx contextDoLogCtx, _) = Started();
    contextDoLogCtx.FailCompletion = true;
    ProbeRun probeRun = await contextDoLogCtx.ActivityProbe.RunAsync(0);
    probeRun.ResultTaskCompletionSource.SetResult(42);
    InvalidOperationException failureInvalidOperationException = await Should.ThrowAsync<InvalidOperationException>(doLogMachine.Completion.WaitAsync(Timeout));
    failureInvalidOperationException.Message.ShouldBe("completion failed");
    doLogMachine.ActivityStartCount.ShouldBe(1L);
    doLogMachine.WorkingActivationId.ShouldBe(0L);
  }

  private static void QueueFailureThenPing(DoLogMachine doLogMachine, DoLogCtx doLogCtx)
  {
    doLogCtx.Raise = signal =>
    {
      doLogMachine.Send(new DoBoom());
      doLogCtx.Raised = doLogMachine.SendAsync(signal);
    };
  }

  public static async Task WaitedFailure_Should_DrainRetainedWaiters()
  {
    (DoLogMachine doLogMachine, DoLogCtx contextDoLogCtx, _) = Started();
    QueueFailureThenPing(doLogMachine, contextDoLogCtx);
    InvalidOperationException failureInvalidOperationException = await Should.ThrowAsync<InvalidOperationException>(doLogMachine.SendAsync(new DoRaise()).WaitAsync(Timeout));
    failureInvalidOperationException.Message.ShouldBe("boom");
    MachineStep machineStep = await contextDoLogCtx.Raised!.WaitAsync(Timeout);
    machineStep.Signal.ShouldBeOfType<DoPing>();
    contextDoLogCtx.SyncLog.Snapshot().ShouldContain("ping");
    await doLogMachine.SendAsync(new DoLeave()).WaitAsync(Timeout);
  }

  public static async Task PostedFailure_Should_FaultRetainedWaiters()
  {
    using CancellationTokenSource cancellationTokenSource = new();
    (DoLogMachine doLogMachine, DoLogCtx contextDoLogCtx, _) = Started(cancellationTokenSource.Token);
    QueueFailureThenPing(doLogMachine, contextDoLogCtx);
    doLogMachine.Send(new DoRaise());
    await Should.ThrowAsync<InvalidOperationException>(doLogMachine.Completion.WaitAsync(Timeout));
    InvalidOperationException stoppedInvalidOperationException = await Should.ThrowAsync<InvalidOperationException>(contextDoLogCtx.Raised!.WaitAsync(Timeout));
    stoppedInvalidOperationException.Message.ShouldContain("stopped after a step failed");
    contextDoLogCtx.SyncLog.Snapshot().ShouldNotContain("ping");
    await cancellationTokenSource.CancelAsync();
  }
}
