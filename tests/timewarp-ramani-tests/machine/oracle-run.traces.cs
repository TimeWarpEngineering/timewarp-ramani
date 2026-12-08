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
    private TaskCompletionSource? Waiter;

    public void OnStep(MachineStep step)
    {
      TaskCompletionSource? waiter;
      lock (Gate)
      {
        Steps.Add(step);
        waiter = Waiter;
        Waiter = null;
      }

      waiter?.TrySetResult();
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

          Waiter ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
          wait = Waiter.Task;
        }

        await wait.WaitAsync(Timeout);
      }
    }

    public string[] Signals()
    {
      lock (Gate)
      {
        return Steps.Select(static step => step.Signal is null ? "Started" : $"{step.Signal.GetType().Name}:{step.Outcome}").ToArray();
      }
    }
  }

  private static (OracleRunMachine Machine, RunCtx Context, StepLog Steps) NewRun(bool ignoreCancellation = false)
  {
    RunCtx context = new() { Launcher = new ScriptedLauncher { IgnoreCancellation = ignoreCancellation } };
    StepLog steps = new();
    OracleRunMachine machine = new() { StepObserver = steps };
    TraceCoverageScope.Track(machine);
    machine.Start(context);
    return (machine, context, steps);
  }

  public static async Task T1_NormalCompletion_Should_PostTheCompletionAndReachDone()
  {
    (OracleRunMachine machine, RunCtx context, StepLog steps) = NewRun();
    OracleLaunch first = await context.Launcher.LaunchAsync(0);
    first.LogId.ShouldBe("implement");

    first.Complete(new OracleDone(Turns: 12, HeadMoved: true));
    await machine.Completion.WaitAsync(Timeout);

    machine.State.ShouldBe(OracleState.Done);
    context.Log.ShouldBe(["start implement", "end", "ok"]);
    steps.Signals().ShouldBe(["Started", "DoActivityCompleted:Taken"]);
    first.Token.IsCancellationRequested.ShouldBeTrue("exit cancels the activation's token, a no-op once the Do returned");
    machine.DroppedActivityEnds.ShouldBe(0);
  }

  public static async Task T2_StopWhileTheDoRuns_Should_AbortTheDoAndPostNothing()
  {
    (OracleRunMachine machine, RunCtx context, StepLog steps) = NewRun();
    OracleLaunch first = await context.Launcher.LaunchAsync(0);

    await machine.SendAsync(new StopRequested()).WaitAsync(Timeout);

    machine.State.ShouldBe(OracleState.Stopped);
    machine.IsCompleted.ShouldBeTrue();
    first.Token.IsCancellationRequested.ShouldBeTrue();
    await first.Unwound.Task.WaitAsync(Timeout);
    await machine.WhenIdleAsync().WaitAsync(Timeout);
    first.WasAborted.ShouldBeTrue();
    machine.DroppedActivityEnds.ShouldBe(0);
    steps.Signals().ShouldBe(["Started", "StopRequested:Taken"]);
    context.Log.ShouldBe(["start implement", "end", "stopped"]);
    await machine.Completion.WaitAsync(Timeout);
  }

  public static async Task T2_StopWhileTheDoRunsRepeated_Should_NeverPostAnEnd()
  {
    for (int run = 0; run < 200; run++)
    {
      (OracleRunMachine machine, RunCtx context, _) = NewRun();
      OracleLaunch first = await context.Launcher.LaunchAsync(0);

      await machine.SendAsync(new StopRequested()).WaitAsync(Timeout);
      await first.Unwound.Task.WaitAsync(Timeout);
      await machine.WhenIdleAsync().WaitAsync(Timeout);

      machine.DroppedActivityEnds.ShouldBe(0, $"run {run}");
    }
  }

  public static async Task T2_LateResultAfterStop_Should_BeDropped()
  {
    (OracleRunMachine machine, RunCtx context, StepLog steps) = NewRun(ignoreCancellation: true);
    OracleLaunch first = await context.Launcher.LaunchAsync(0);
    await machine.SendAsync(new StopRequested()).WaitAsync(Timeout);

    first.Complete(new OracleDone(12, true));
    await machine.WhenIdleAsync().WaitAsync(Timeout);

    machine.State.ShouldBe(OracleState.Stopped);
    machine.DroppedActivityEnds.ShouldBe(1);
    steps.Signals().ShouldBe(["Started", "StopRequested:Taken"]);
    context.Outcome.ShouldBeNull("a dropped end runs no result behavior");
  }

  public static async Task T3_MaxTurns_Should_TakeTheMostSpecificFaultRow()
  {
    (OracleRunMachine machine, RunCtx context, StepLog steps) = NewRun();
    OracleLaunch first = await context.Launcher.LaunchAsync(0);

    first.Fail(new OracleMaxTurnsException("max turns (50) reached"));
    await machine.Completion.WaitAsync(Timeout);

    machine.State.ShouldBe(OracleState.Failed);
    context.Log.ShouldBe(["start implement", "end", "max turns: max turns (50) reached"]);
    steps.Signals().ShouldBe(["Started", "DoActivityFaulted:Taken"]);
  }

  public static async Task T3_OtherFailure_Should_TakeTheGenericFaultRow()
  {
    (OracleRunMachine machine, RunCtx context, _) = NewRun();
    OracleLaunch first = await context.Launcher.LaunchAsync(0);

    first.Fail(new InvalidOperationException("tool policy: Bash is not allowed (configuration error)"));
    await machine.Completion.WaitAsync(Timeout);

    machine.State.ShouldBe(OracleState.Failed);
    context.Log.ShouldBe(["start implement", "end", "failed", "detail: tool policy: Bash is not allowed (configuration error)"]);
  }

  public static async Task T3_CancellationNotRequestedByTheMachine_Should_BeAFault()
  {
    (OracleRunMachine machine, RunCtx context, _) = NewRun();
    OracleLaunch first = await context.Launcher.LaunchAsync(0);

    first.Fail(new OperationCanceledException("http timeout"));
    await machine.Completion.WaitAsync(Timeout);

    machine.State.ShouldBe(OracleState.Failed);
    context.Log.ShouldContain("detail: http timeout");
  }

  public static async Task T4_StaleCompletionAfterHollowRetry_Should_BeDropped()
  {
    (OracleRunMachine machine, RunCtx context, StepLog steps) = NewRun();
    OracleLaunch first = await context.Launcher.LaunchAsync(0);
    long a1 = machine.ImplementingActivationId;

    first.Complete(new OracleDone(Turns: 1, HeadMoved: false));
    OracleLaunch second = await context.Launcher.LaunchAsync(1);
    await machine.WhenIdleAsync().WaitAsync(Timeout);

    second.LogId.ShouldBe("implement-retry");
    context.Retried.ShouldBeTrue();
    first.Token.IsCancellationRequested.ShouldBeTrue();
    second.Token.IsCancellationRequested.ShouldBeFalse();
    long a2 = machine.ImplementingActivationId;
    a2.ShouldNotBe(a1);
    machine.State.ShouldBe(OracleState.Implementing);

    machine.PostActivityEnd(new DoActivityCompleted("Implementing", a1, new OracleDone(1, false)));
    await machine.WhenIdleAsync().WaitAsync(Timeout);

    machine.DroppedActivityEnds.ShouldBe(1);
    machine.State.ShouldBe(OracleState.Implementing);
    machine.ImplementingActivationId.ShouldBe(a2);

    second.Complete(new OracleDone(Turns: 9, HeadMoved: true));
    await machine.Completion.WaitAsync(Timeout);

    machine.State.ShouldBe(OracleState.Done);
    context.Log.ShouldBe(["start implement", "end", "start implement-retry", "end", "ok"]);
    steps.Signals().ShouldBe(["Started", "DoActivityCompleted:Taken", "DoActivityCompleted:Taken"]);
  }

  public static async Task T4_HollowTwice_Should_Fail()
  {
    (OracleRunMachine machine, RunCtx context, _) = NewRun();
    (await context.Launcher.LaunchAsync(0)).Complete(new OracleDone(1, false));
    (await context.Launcher.LaunchAsync(1)).Complete(new OracleBlocked("tbd"));
    await machine.Completion.WaitAsync(Timeout);

    machine.State.ShouldBe(OracleState.Failed);
    context.Log.ShouldBe(["start implement", "end", "start implement-retry", "end", "failed: hollow twice"]);
  }

  public static async Task T5_Blocked_Should_ParkWithTheReason()
  {
    (OracleRunMachine machine, RunCtx context, StepLog steps) = NewRun();
    (await context.Launcher.LaunchAsync(0)).Complete(new OracleBlocked("needs operator"));
    await steps.WaitForStepsAsync(2);
    await machine.WhenIdleAsync().WaitAsync(Timeout);

    machine.State.ShouldBe(OracleState.ParkedBlocked);
    context.BlockedSection.ShouldBe("## Blocked\nneeds operator");
    context.Log.ShouldBe(["start implement", "end", "blocked"]);
    machine.IsCompleted.ShouldBeFalse();
  }

  public static async Task T5_PlaceholderBlocked_Should_RetryOnceThenFail()
  {
    (OracleRunMachine machine, RunCtx context, _) = NewRun();
    (await context.Launcher.LaunchAsync(0)).Complete(new OracleBlocked("none"));
    (await context.Launcher.LaunchAsync(1)).Complete(new OracleBlocked("tbd"));
    await machine.Completion.WaitAsync(Timeout);

    machine.State.ShouldBe(OracleState.Failed);
    context.Launcher.LaunchCount.ShouldBe(2);
  }

  public static async Task T6_LivenessDuringTheDo_Should_BeInternalAndKeepTheDoRunning()
  {
    (OracleRunMachine machine, RunCtx context, StepLog steps) = NewRun();
    OracleLaunch first = await context.Launcher.LaunchAsync(0);

    await machine.SendAsync(new LivenessReport(Liveness.Alive)).WaitAsync(Timeout);
    context.LastLiveness.ShouldBe(Liveness.Alive);
    await machine.SendAsync(new LivenessReport(Liveness.Unknown)).WaitAsync(Timeout);
    context.LastLiveness.ShouldBe(Liveness.Unknown);
    await machine.SendAsync(new LivenessReport(Liveness.Exited)).WaitAsync(Timeout);
    await machine.SendAsync(new LivenessReport(Liveness.Exited)).WaitAsync(Timeout);
    await machine.SendAsync(new Heartbeat(5)).WaitAsync(Timeout);

    machine.State.ShouldBe(OracleState.Implementing);
    first.Token.IsCancellationRequested.ShouldBeFalse();
    context.Log.ShouldBe
    ([
      "start implement",
      "liveness: alive",
      "liveness warning: probe failed",
      "liveness warning: agent exited without a result",
      "heartbeat 5m",
    ]);

    first.Complete(new OracleDone(4, true));
    await machine.Completion.WaitAsync(Timeout);
    machine.State.ShouldBe(OracleState.Done);
    steps.Signals().Count(static signal => signal.StartsWith("LivenessReport", StringComparison.Ordinal)).ShouldBe(4);
  }

  public static async Task ManyProducers_Should_NeverRunTwoStepsAtOnce()
  {
    const int Producers = 8;
    const int PerProducer = 250;
    (OracleRunMachine machine, RunCtx context, StepLog steps) = NewRun();
    OracleLaunch first = await context.Launcher.LaunchAsync(0);
    using Barrier start = new(Producers + 1);
    Task[] producers = Enumerable.Range(0, Producers)
      .Select(producer => Task.Run(() =>
      {
        start.SignalAndWait(Timeout);
        for (int i = 0; i < PerProducer; i++)
        {
          machine.Send(i % 2 == 0 ? new Heartbeat(producer) : new LivenessReport(Liveness.Alive));
        }
      }))
      .ToArray();

    start.SignalAndWait(Timeout);
    first.Complete(new OracleDone(1, false));
    OracleLaunch second = await context.Launcher.LaunchAsync(1);
    await Task.WhenAll(producers).WaitAsync(Timeout);
    second.Complete(new OracleDone(7, true));
    await machine.Completion.WaitAsync(Timeout);
    await machine.WhenIdleAsync().WaitAsync(Timeout);

    machine.MaxConcurrentSteps.ShouldBe(1);
    context.Overlaps.ShouldBe(0);
    machine.State.ShouldBe(OracleState.Done);
    string[] signals = steps.Signals();
    int handled = signals.Count(static signal => signal is "Heartbeat:Taken" or "LivenessReport:Taken");
    int discarded = signals.Count(static signal => signal is "Heartbeat:Ignored" or "LivenessReport:Ignored");
    (handled + discarded).ShouldBe(Producers * PerProducer);
    context.Log.Count(static line => line.StartsWith("heartbeat", StringComparison.Ordinal)).ShouldBe
    (
      signals.Count(static signal => signal == "Heartbeat:Taken")
    );
    signals.Count(static signal => signal == "DoActivityCompleted:Taken").ShouldBe(2);
  }
}
