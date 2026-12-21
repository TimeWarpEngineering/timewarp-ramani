#region Purpose
// The 060-008 acceptance traces: every trace in example.md (T1-T6) runs against the generated
// OracleRunMachine (examples/oracle-run-machine.cs), plus the stress test that posts from several
// threads and checks that the machine never runs two steps at once.
#endregion
#region Design
// The doActivity is ScriptedLauncher: each launch waits until the test completes, fails or cancels
// it, so every trace is deterministic even though the activity runs on the thread pool. A trace
// waits for the pump with the machine's own surface: Completion (a final state is active),
// SendAsync (the signal's step has run) and WhenIdleAsync (nothing queued, no step running, every
// exited activity unwound). The context is read only after such a wait, so the pump has stopped
// writing it. Steps are collected by a thread-safe step observer, since steps run on pool threads.
//
// WaitForStepsAsync:
// Waits until the machine has reported at least `count` steps (Started included).
//
// T1_NormalCompletion_Should_PostTheCompletionAndReachDone:
// T1: the agent prints Done; the completion is posted, handled on the pump, and moves to Done.
//
// T2_StopWhileTheDoRuns_Should_AbortTheDoAndPostNothing:
// T2: StopRequested while the Do runs. Exit cancels the token (the pane abort), the cancelled launch
// unwinds with OperationCanceledException and posts nothing: a stop is not a failure.
//
// T2_StopWhileTheDoRunsRepeated_Should_NeverPostAnEnd:
// T2, repeated: exit disposes the activity's token source only after the activity unwound, so the
// wrapper's catch filter always reads a live token and an own-cancel never becomes a dropped fault.
//
// T2_LateResultAfterStop_Should_BeDropped:
// T2, step 4 alternative: a launch that ignores the cancel and still returns Done posts a completion
// for a1, which is no longer current. The pump drops it; Stopped stays.
//
// T3_MaxTurns_Should_TakeTheMostSpecificFaultRow:
// T3: the launcher throws OracleMaxTurnsException; the most specific OnFault row matches.
//
// T3_OtherFailure_Should_TakeTheGenericFaultRow:
// T3: any other exception takes the generic OnFault() row and ends with "failed"; a configuration
// error is the generic path plus a detail line.
//
// T3_CancellationNotRequestedByTheMachine_Should_BeAFault:
// T3: an OperationCanceledException the activity throws on its own (a timeout inside the launch,
// with the activation's token not cancelled) is a fault, not a stop.
//
// T4_StaleCompletionAfterHollowRetry_Should_BeDropped:
// T4: a hollow Done (one turn, HEAD unmoved) is an external self-transition: exit cancels a1, the
// effect sets Retried, entry starts launch 2 (log suffix -retry) as a2. A late duplicate completion
// for a1 (the stop-after-result case: result line, then process exit) is dropped and counted.
//
// T4_HollowTwice_Should_Fail:
// T4 / hollow rule: a second hollow answer fails the node.
//
// T5_Blocked_Should_ParkWithTheReason:
// T5: Blocked is a value, not an exception: ParkedBlocked records `## Blocked`.
//
// T5_PlaceholderBlocked_Should_RetryOnceThenFail:
// T5: a placeholder detail is hollow: one retry, then Failed.
//
// T6_LivenessDuringTheDo_Should_BeInternalAndKeepTheDoRunning:
// T6: liveness and heartbeat are signals handled while the Do runs. Internal transitions: the Do
// keeps running (its token is not cancelled), Exited warns once and does not change the state.
//
// ManyProducers_Should_NeverRunTwoStepsAtOnce:
// Acceptance: signals posted from several threads while doActivity ends arrive; the machine never
// runs two steps at once and handles every signal exactly once.
#endregion

using RamaniExamples;

namespace RamaniMachineTests;

[TestTag("Machine")]
public class OracleRunTrace_Given_
{
  private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

  [ModuleInitializer]
  internal static void Register() => RegisterTests<OracleRunTrace_Given_>();

  private sealed class StepLog : IMachineStepObserver
  {
    private readonly object Gate = new();
    private readonly List<MachineStep> Steps = [];
    private TaskCompletionSource? WaiterTaskCompletionSource;

    public void OnStep(MachineStep machineStep)
    {
      TaskCompletionSource? waiterTaskCompletionSource;
      lock (Gate)
      {
        Steps.Add(machineStep);
        waiterTaskCompletionSource = WaiterTaskCompletionSource;
        WaiterTaskCompletionSource = null;
      }

      waiterTaskCompletionSource?.TrySetResult();
    }

    public async Task WaitForStepsAsync(int count)
    {
      while (true)
      {
        Task wait;
        lock (Gate)
        {
          if (Steps.Count >= count)
          {
            return;
          }

          WaiterTaskCompletionSource ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
          wait = WaiterTaskCompletionSource.Task;
        }

        await wait.WaitAsync(Timeout);
      }
    }

    public string[] Signals()
    {
      lock (Gate)
      {
        return Steps.Select(static machineStep => machineStep.Signal is null ? "Started" : $"{machineStep.Signal.GetType().Name}:{machineStep.MachineStepOutcome}").ToArray();
      }
    }
  }

  private static (OracleRunMachine Machine, RunCtx Context, StepLog Steps) NewRun(bool ignoreCancellation = false)
  {
    RunCtx contextRunCtx = new() { ScriptedLauncher = new ScriptedLauncher { IgnoreCancellation = ignoreCancellation } };
    StepLog stepsStepLog = new();
    OracleRunMachine oracleRunMachine = new() { MachineStepObserver = stepsStepLog };
    TraceCoverageScope.Track(oracleRunMachine);
    oracleRunMachine.Start(contextRunCtx);
    return (oracleRunMachine, contextRunCtx, stepsStepLog);
  }

  public static async Task T1_NormalCompletion_Should_PostTheCompletionAndReachDone()
  {
    (OracleRunMachine oracleRunMachine, RunCtx contextRunCtx, StepLog stepsStepLog) = NewRun();
    OracleLaunch firstOracleLaunch = await contextRunCtx.ScriptedLauncher.LaunchAsync(0);
    firstOracleLaunch.LogId.ShouldBe("implement");

    firstOracleLaunch.Complete(new OracleDone(Turns: 12, HeadMoved: true));
    await oracleRunMachine.Completion.WaitAsync(Timeout);

    oracleRunMachine.State.ShouldBe(OracleState.Done);
    contextRunCtx.Log.ShouldBe(["start implement", "end", "ok"]);
    stepsStepLog.Signals().ShouldBe(["Started", "DoActivityCompleted:Taken"]);
    firstOracleLaunch.CancellationToken.IsCancellationRequested.ShouldBeTrue("exit cancels the activation's token, a no-op once the Do returned");
    oracleRunMachine.DroppedActivityEnds.ShouldBe(0);
  }

  public static async Task T2_StopWhileTheDoRuns_Should_AbortTheDoAndPostNothing()
  {
    (OracleRunMachine oracleRunMachine, RunCtx contextRunCtx, StepLog stepsStepLog) = NewRun();
    OracleLaunch firstOracleLaunch = await contextRunCtx.ScriptedLauncher.LaunchAsync(0);

    await oracleRunMachine.SendAsync(new StopRequested()).WaitAsync(Timeout);

    oracleRunMachine.State.ShouldBe(OracleState.Stopped);
    oracleRunMachine.IsCompleted.ShouldBeTrue();
    firstOracleLaunch.CancellationToken.IsCancellationRequested.ShouldBeTrue();
    await firstOracleLaunch.UnwoundTaskCompletionSource.Task.WaitAsync(Timeout);
    await oracleRunMachine.WhenIdleAsync().WaitAsync(Timeout);
    firstOracleLaunch.WasAborted.ShouldBeTrue();
    oracleRunMachine.DroppedActivityEnds.ShouldBe(0);
    stepsStepLog.Signals().ShouldBe(["Started", "StopRequested:Taken"]);
    contextRunCtx.Log.ShouldBe(["start implement", "end", "stopped"]);
    await oracleRunMachine.Completion.WaitAsync(Timeout);
  }

  public static async Task T2_StopWhileTheDoRunsRepeated_Should_NeverPostAnEnd()
  {
    for (int run = 0; run < 200; run++)
    {
      (OracleRunMachine oracleRunMachine, RunCtx contextRunCtx, _) = NewRun();
      OracleLaunch firstOracleLaunch = await contextRunCtx.ScriptedLauncher.LaunchAsync(0);

      await oracleRunMachine.SendAsync(new StopRequested()).WaitAsync(Timeout);
      await firstOracleLaunch.UnwoundTaskCompletionSource.Task.WaitAsync(Timeout);
      await oracleRunMachine.WhenIdleAsync().WaitAsync(Timeout);

      oracleRunMachine.DroppedActivityEnds.ShouldBe(0, $"run {run}");
    }
  }

  public static async Task T2_LateResultAfterStop_Should_BeDropped()
  {
    (OracleRunMachine oracleRunMachine, RunCtx contextRunCtx, StepLog stepsStepLog) = NewRun(ignoreCancellation: true);
    OracleLaunch firstOracleLaunch = await contextRunCtx.ScriptedLauncher.LaunchAsync(0);
    await oracleRunMachine.SendAsync(new StopRequested()).WaitAsync(Timeout);

    firstOracleLaunch.Complete(new OracleDone(12, true));
    await oracleRunMachine.WhenIdleAsync().WaitAsync(Timeout);

    oracleRunMachine.State.ShouldBe(OracleState.Stopped);
    oracleRunMachine.DroppedActivityEnds.ShouldBe(1);
    stepsStepLog.Signals().ShouldBe(["Started", "StopRequested:Taken"]);
    contextRunCtx.OracleOutcome.ShouldBeNull("a dropped end runs no result behavior");
  }

  public static async Task T3_MaxTurns_Should_TakeTheMostSpecificFaultRow()
  {
    (OracleRunMachine oracleRunMachine, RunCtx contextRunCtx, StepLog stepsStepLog) = NewRun();
    OracleLaunch firstOracleLaunch = await contextRunCtx.ScriptedLauncher.LaunchAsync(0);

    firstOracleLaunch.Fail(new OracleMaxTurnsException("max turns (50) reached"));
    await oracleRunMachine.Completion.WaitAsync(Timeout);

    oracleRunMachine.State.ShouldBe(OracleState.Failed);
    contextRunCtx.Log.ShouldBe(["start implement", "end", "max turns: max turns (50) reached"]);
    stepsStepLog.Signals().ShouldBe(["Started", "DoActivityFaulted:Taken"]);
  }

  public static async Task T3_OtherFailure_Should_TakeTheGenericFaultRow()
  {
    (OracleRunMachine oracleRunMachine, RunCtx contextRunCtx, _) = NewRun();
    OracleLaunch firstOracleLaunch = await contextRunCtx.ScriptedLauncher.LaunchAsync(0);

    firstOracleLaunch.Fail(new InvalidOperationException("tool policy: Bash is not allowed (configuration error)"));
    await oracleRunMachine.Completion.WaitAsync(Timeout);

    oracleRunMachine.State.ShouldBe(OracleState.Failed);
    contextRunCtx.Log.ShouldBe(["start implement", "end", "failed", "detail: tool policy: Bash is not allowed (configuration error)"]);
  }

  public static async Task T3_CancellationNotRequestedByTheMachine_Should_BeAFault()
  {
    (OracleRunMachine oracleRunMachine, RunCtx contextRunCtx, _) = NewRun();
    OracleLaunch firstOracleLaunch = await contextRunCtx.ScriptedLauncher.LaunchAsync(0);

    firstOracleLaunch.Fail(new OperationCanceledException("http timeout"));
    await oracleRunMachine.Completion.WaitAsync(Timeout);

    oracleRunMachine.State.ShouldBe(OracleState.Failed);
    contextRunCtx.Log.ShouldContain("detail: http timeout");
  }

  public static async Task T4_StaleCompletionAfterHollowRetry_Should_BeDropped()
  {
    (OracleRunMachine oracleRunMachine, RunCtx contextRunCtx, StepLog stepsStepLog) = NewRun();
    OracleLaunch firstOracleLaunch = await contextRunCtx.ScriptedLauncher.LaunchAsync(0);
    long a1 = oracleRunMachine.ImplementingActivationId;

    firstOracleLaunch.Complete(new OracleDone(Turns: 1, HeadMoved: false));
    OracleLaunch secondOracleLaunch = await contextRunCtx.ScriptedLauncher.LaunchAsync(1);
    await oracleRunMachine.WhenIdleAsync().WaitAsync(Timeout);

    secondOracleLaunch.LogId.ShouldBe("implement-retry");
    contextRunCtx.Retried.ShouldBeTrue();
    firstOracleLaunch.CancellationToken.IsCancellationRequested.ShouldBeTrue();
    secondOracleLaunch.CancellationToken.IsCancellationRequested.ShouldBeFalse();
    long a2 = oracleRunMachine.ImplementingActivationId;
    a2.ShouldNotBe(a1);
    oracleRunMachine.State.ShouldBe(OracleState.Implementing);

    oracleRunMachine.PostActivityEnd(new DoActivityCompleted("Implementing", a1, new OracleDone(1, false)));
    await oracleRunMachine.WhenIdleAsync().WaitAsync(Timeout);

    oracleRunMachine.DroppedActivityEnds.ShouldBe(1);
    oracleRunMachine.State.ShouldBe(OracleState.Implementing);
    oracleRunMachine.ImplementingActivationId.ShouldBe(a2);

    secondOracleLaunch.Complete(new OracleDone(Turns: 9, HeadMoved: true));
    await oracleRunMachine.Completion.WaitAsync(Timeout);

    oracleRunMachine.State.ShouldBe(OracleState.Done);
    contextRunCtx.Log.ShouldBe(["start implement", "end", "start implement-retry", "end", "ok"]);
    stepsStepLog.Signals().ShouldBe(["Started", "DoActivityCompleted:Taken", "DoActivityCompleted:Taken"]);
  }

  public static async Task T4_HollowTwice_Should_Fail()
  {
    (OracleRunMachine oracleRunMachine, RunCtx contextRunCtx, _) = NewRun();
    (await contextRunCtx.ScriptedLauncher.LaunchAsync(0)).Complete(new OracleDone(1, false));
    (await contextRunCtx.ScriptedLauncher.LaunchAsync(1)).Complete(new OracleBlocked("tbd"));
    await oracleRunMachine.Completion.WaitAsync(Timeout);

    oracleRunMachine.State.ShouldBe(OracleState.Failed);
    contextRunCtx.Log.ShouldBe(["start implement", "end", "start implement-retry", "end", "failed: hollow twice"]);
  }

  public static async Task T5_Blocked_Should_ParkWithTheReason()
  {
    (OracleRunMachine oracleRunMachine, RunCtx contextRunCtx, StepLog stepsStepLog) = NewRun();
    (await contextRunCtx.ScriptedLauncher.LaunchAsync(0)).Complete(new OracleBlocked("needs operator"));
    await stepsStepLog.WaitForStepsAsync(2);
    await oracleRunMachine.WhenIdleAsync().WaitAsync(Timeout);

    oracleRunMachine.State.ShouldBe(OracleState.ParkedBlocked);
    contextRunCtx.BlockedSection.ShouldBe("## Blocked\nneeds operator");
    contextRunCtx.Log.ShouldBe(["start implement", "end", "blocked"]);
    oracleRunMachine.IsCompleted.ShouldBeFalse();
  }

  public static async Task T5_PlaceholderBlocked_Should_RetryOnceThenFail()
  {
    (OracleRunMachine oracleRunMachine, RunCtx contextRunCtx, _) = NewRun();
    (await contextRunCtx.ScriptedLauncher.LaunchAsync(0)).Complete(new OracleBlocked("none"));
    (await contextRunCtx.ScriptedLauncher.LaunchAsync(1)).Complete(new OracleBlocked("tbd"));
    await oracleRunMachine.Completion.WaitAsync(Timeout);

    oracleRunMachine.State.ShouldBe(OracleState.Failed);
    contextRunCtx.ScriptedLauncher.LaunchCount.ShouldBe(2);
  }

  public static async Task T6_LivenessDuringTheDo_Should_BeInternalAndKeepTheDoRunning()
  {
    (OracleRunMachine oracleRunMachine, RunCtx contextRunCtx, StepLog stepsStepLog) = NewRun();
    OracleLaunch firstOracleLaunch = await contextRunCtx.ScriptedLauncher.LaunchAsync(0);

    await oracleRunMachine.SendAsync(new LivenessReport(Liveness.Alive)).WaitAsync(Timeout);
    contextRunCtx.LastLiveness.ShouldBe(Liveness.Alive);
    await oracleRunMachine.SendAsync(new LivenessReport(Liveness.Unknown)).WaitAsync(Timeout);
    contextRunCtx.LastLiveness.ShouldBe(Liveness.Unknown);
    await oracleRunMachine.SendAsync(new LivenessReport(Liveness.Exited)).WaitAsync(Timeout);
    await oracleRunMachine.SendAsync(new LivenessReport(Liveness.Exited)).WaitAsync(Timeout);
    await oracleRunMachine.SendAsync(new Heartbeat(5)).WaitAsync(Timeout);

    oracleRunMachine.State.ShouldBe(OracleState.Implementing);
    firstOracleLaunch.CancellationToken.IsCancellationRequested.ShouldBeFalse();
    contextRunCtx.Log.ShouldBe
    ([
      "start implement",
      "liveness: alive",
      "liveness warning: probe failed",
      "liveness warning: agent exited without a result",
      "heartbeat 5m",
    ]);

    firstOracleLaunch.Complete(new OracleDone(4, true));
    await oracleRunMachine.Completion.WaitAsync(Timeout);
    oracleRunMachine.State.ShouldBe(OracleState.Done);
    stepsStepLog.Signals().Count(static signal => signal.StartsWith("LivenessReport", StringComparison.Ordinal)).ShouldBe(4);
  }

  public static async Task ManyProducers_Should_NeverRunTwoStepsAtOnce()
  {
    const int Producers = 8;
    const int PerProducer = 250;
    (OracleRunMachine oracleRunMachine, RunCtx contextRunCtx, StepLog stepsStepLog) = NewRun();
    OracleLaunch firstOracleLaunch = await contextRunCtx.ScriptedLauncher.LaunchAsync(0);
    using Barrier startBarrier = new(Producers + 1);
    Task[] producers = Enumerable.Range(0, Producers)
      .Select(producer => Task.Run(() =>
      {
        startBarrier.SignalAndWait(Timeout);
        for (int i = 0; i < PerProducer; i++)
        {
          oracleRunMachine.Send(i % 2 == 0 ? new Heartbeat(producer) : new LivenessReport(Liveness.Alive));
        }
      }))
      .ToArray();

    startBarrier.SignalAndWait(Timeout);
    firstOracleLaunch.Complete(new OracleDone(1, false));
    OracleLaunch secondOracleLaunch = await contextRunCtx.ScriptedLauncher.LaunchAsync(1);
    await Task.WhenAll(producers).WaitAsync(Timeout);
    secondOracleLaunch.Complete(new OracleDone(7, true));
    await oracleRunMachine.Completion.WaitAsync(Timeout);
    await oracleRunMachine.WhenIdleAsync().WaitAsync(Timeout);

    oracleRunMachine.MaxConcurrentSteps.ShouldBe(1);
    contextRunCtx.Overlaps.ShouldBe(0);
    oracleRunMachine.State.ShouldBe(OracleState.Done);
    string[] signals = stepsStepLog.Signals();
    int handled = signals.Count(static signal => signal is "Heartbeat:Taken" or "LivenessReport:Taken");
    int discarded = signals.Count(static signal => signal is "Heartbeat:Ignored" or "LivenessReport:Ignored");
    (handled + discarded).ShouldBe(Producers * PerProducer);
    contextRunCtx.Log.Count(static line => line.StartsWith("heartbeat", StringComparison.Ordinal)).ShouldBe
    (
      signals.Count(static signal => signal == "Heartbeat:Taken")
    );
    signals.Count(static signal => signal == "DoActivityCompleted:Taken").ShouldBe(2);
  }
}
