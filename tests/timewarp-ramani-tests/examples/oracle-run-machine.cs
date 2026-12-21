#region Purpose
// The 060-008 validation example: ganda's oracle run (the task-work implement or review node) as a
// Ramani machine with a doActivity, modelled locally (no ganda reference). Source:
// kanban/.../060-008-.../example.md, "Machine" and "DSL sketch".
#endregion
#region Design
// One state, Implementing, runs the oracle launch as its `.Do`. The launch is ScriptedLauncher: each
// RunAsync is one launch whose result, failure and cancellation the test controls, so every trace is
// deterministic. Like ganda's launcher, the activity only reads the context (the request and the log id)
// and returns an OracleOutcome; the result behavior stores it in RunCtx.OracleOutcome on the pump.
//
// Differences from the sketch, each because Ramani or UML 2.5.1 decides it (060-008 Results):
// - Completion guards read ctx.OracleOutcome, `(ctx) => ctx.OracleOutcome is OracleDone`, not
//   `(c, o) => o is Done`: the result behavior puts the result in the context before the completion
//   event is dispatched, and a completion transition has no trigger (14.2.3.8.3, SM015).
// - The last completion row is `.Else()` (SM003), not unguarded.
// - The exit behavior cannot see which transition leaves the state (14.2.3.9.6 runs exit before the
//   effect), so WriteEndLine writes "end" and the outcome word ("ok", "stopped", "max turns",
//   "failed") is written by the transition's effect ("blocked" by ParkedBlocked's entry), because the
//   targets Done, Failed and Stopped are FinalStates, which have no entry behavior (14.5.2.5).
// - ActivationId is not a RunCtx field: the library keeps the activation id and drops stale ends
//   itself. The retry's new log id comes from Retried (LogId), set by the retry effect before the new
//   entry starts the second launch.
// - ParkedBlocked has a StopRequested transition to Stopped. Without it ParkedBlocked is a dead end
//   (SM010); in ganda the walk ends there and a new walk starts a new run.
// - Liveness and heartbeat are signals the test sends (a host timer would), not separate activities.
//
// StopRequested:
// The user stopped the walk.
//
// LivenessReport:
// A liveness probe result (advisory; never forces a transition).
//
// Heartbeat:
// The five-minute heartbeat.
//
// OracleDone:
// ORACLE_RESULT: Done. Turns and HeadMoved decide whether it is hollow.
//
// OracleBlocked:
// ORACLE_RESULT: Blocked, a value, not an exception.
//
// OracleLaunch:
// One oracle launch, controlled by the test.
//
// ScriptedLauncher:
// The launcher fake: RunAsync starts a launch and waits for the test to end it.
//
// RunAsync:
// The doActivity: the pane runs until the agent prints its result; a cancel sends ctrl+c (abort).
//
// Log:
// The progress log: written only by behaviors, so only on the pump.
//
// InBehavior:
// Stress probe: behaviors count themselves in and out; a second one inside means two steps overlap.
//
// IsHollow:
// Oracle-hollow-result.cs 6-15: Done in one turn with HEAD unmoved, or Blocked with a placeholder detail.
//
// ImplementingActivationId:
// Test seams over generated members (same partial class): the current activation id of
// Implementing, and a way to post an activity end the way a late duplicate would arrive (T4).
#endregion

namespace RamaniExamples;

public enum OracleState
{
  Implementing,
  Done,
  ParkedBlocked,
  Failed,
  Stopped,
}

public enum Liveness
{
  Alive,
  Exited,
  Unknown,
}

public sealed record StopRequested : ISignal;

public sealed record LivenessReport(Liveness ValueLiveness) : ISignal;

public sealed record Heartbeat(int Minutes) : ISignal;

public abstract record OracleOutcome;

public sealed record OracleDone(int Turns, bool HeadMoved) : OracleOutcome;

public sealed record OracleBlocked(string Detail) : OracleOutcome;

public sealed class OracleMaxTurnsException(string message) : Exception(message);

public sealed class OracleLaunch(string logId, CancellationToken cancellationToken)
{
  public string LogId { get; } = logId;

  public CancellationToken CancellationToken { get; } = cancellationToken;

  public TaskCompletionSource<OracleOutcome> ResultTaskCompletionSource { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

  public TaskCompletionSource UnwoundTaskCompletionSource { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

  public bool IgnoresCancellation { get; set; }

  public bool WasAborted { get; set; }

  public void Complete(OracleOutcome oracleOutcome) => ResultTaskCompletionSource.TrySetResult(oracleOutcome);

  public void Fail(Exception exception) => ResultTaskCompletionSource.TrySetException(exception);
}

public sealed class ScriptedLauncher
{
  private readonly object Gate = new();
  private readonly List<TaskCompletionSource<OracleLaunch>> Started = [];

  public bool IgnoreCancellation { get; set; }

  public Task<OracleLaunch> LaunchAsync(int index)
  {
    lock (Gate)
    {
      return Slot(index).Task.WaitAsync(TimeSpan.FromSeconds(10));
    }
  }

  public int LaunchCount
  {
    get
    {
      lock (Gate)
      {
        return Started.Count(static slotTaskCompletionSource => slotTaskCompletionSource.Task.IsCompleted);
      }
    }
  }

  public async Task<OracleOutcome> RunAsync(string logId, CancellationToken cancellationToken)
  {
    OracleLaunch oracleLaunch = new(logId, cancellationToken) { IgnoresCancellation = IgnoreCancellation };
    lock (Gate)
    {
      Slot(Started.Count(static slotTaskCompletionSource => slotTaskCompletionSource.Task.IsCompleted)).SetResult(oracleLaunch);
    }

    try
    {
      using CancellationTokenRegistration abortCancellationTokenRegistration = oracleLaunch.IgnoresCancellation
        ? default
        : cancellationToken.Register(() =>
        {
          oracleLaunch.WasAborted = true;
          oracleLaunch.ResultTaskCompletionSource.TrySetCanceled(cancellationToken);
        });
      return await oracleLaunch.ResultTaskCompletionSource.Task.ConfigureAwait(false);
    }
    finally
    {
      oracleLaunch.UnwoundTaskCompletionSource.TrySetResult();
    }
  }

  private TaskCompletionSource<OracleLaunch> Slot(int index)
  {
    while (Started.Count <= index)
    {
      Started.Add(new TaskCompletionSource<OracleLaunch>(TaskCreationOptions.RunContinuationsAsynchronously));
    }

    return Started[index];
  }
}

public sealed class RunCtx
{
  public required ScriptedLauncher ScriptedLauncher { get; init; }

  public string Request { get; init; } = "implement";

  public bool Retried { get; set; }

  public OracleOutcome? OracleOutcome { get; set; }

  public Liveness? LastLiveness { get; set; }

  public bool HasWarnedExited { get; set; }

  public string? BlockedSection { get; set; }

  public List<string> Log { get; } = [];

  public string LogId => Retried ? Request + "-retry" : Request;

  public int InBehavior;

  public int Overlaps;

  public void EnterBehavior()
  {
    if (Interlocked.Increment(ref InBehavior) > 1)
    {
      Interlocked.Increment(ref Overlaps);
    }
  }

  public void LeaveBehavior() => Interlocked.Decrement(ref InBehavior);
}

public static class OracleRules
{
  public static bool IsHollow(OracleOutcome? oracleOutcome) => oracleOutcome switch
  {
    OracleDone oracleDone => oracleDone.Turns <= 1 && !oracleDone.HeadMoved,
    OracleBlocked oracleBlocked => oracleBlocked.Detail is "" or "tbd" or "none",
    _ => false,
  };
}

public static class OracleActions
{
  public static void WriteStartLine(RunCtx runCtx) => runCtx.Log.Add($"start {runCtx.LogId}");

  public static void WriteEndLine(RunCtx runCtx) => runCtx.Log.Add("end");

  public static void WriteMaxTurns(RunCtx runCtx, DoActivityFaulted faultDoActivityFaulted) => runCtx.Log.Add($"max turns: {faultDoActivityFaulted.Exception.Message}");

  public static void WriteFailed(RunCtx runCtx, DoActivityFaulted faultDoActivityFaulted)
  {
    runCtx.Log.Add("failed");
    runCtx.Log.Add($"detail: {faultDoActivityFaulted.Exception.Message}");
  }

  public static void RecordBlocked(RunCtx runCtx)
  {
    runCtx.BlockedSection = $"## Blocked\n{((OracleBlocked)runCtx.OracleOutcome!).Detail}";
    runCtx.Log.Add("blocked");
  }

  public static void RecordLiveness(RunCtx runCtx, LivenessReport livenessReport)
  {
    runCtx.EnterBehavior();
    Thread.SpinWait(50);
    runCtx.LeaveBehavior();
    runCtx.LastLiveness = livenessReport.ValueLiveness;
    switch (livenessReport.ValueLiveness)
    {
      case Liveness.Alive:
        runCtx.Log.Add("liveness: alive");
        break;
      case Liveness.Unknown:
        runCtx.Log.Add("liveness warning: probe failed");
        break;
      case Liveness.Exited when !runCtx.HasWarnedExited:
        runCtx.HasWarnedExited = true;
        runCtx.Log.Add("liveness warning: agent exited without a result");
        break;
    }
  }

  public static void WriteHeartbeat(RunCtx runCtx, Heartbeat heartbeat)
  {
    runCtx.EnterBehavior();
    runCtx.Log.Add($"heartbeat {heartbeat.Minutes}m");
    Thread.SpinWait(50);
    runCtx.LeaveBehavior();
  }
}

public sealed partial class OracleRunMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<OracleState, RunCtx>("oracle-run")
      .Initial(OracleState.Implementing)
      .State(OracleState.Implementing, stateBuilder => stateBuilder
        .Entry(OracleActions.WriteStartLine)
        .Do<OracleOutcome>(static (runCtx, cancellationToken) => runCtx.ScriptedLauncher.RunAsync(runCtx.LogId, cancellationToken), static (runCtx, oracleOutcome) => runCtx.OracleOutcome = oracleOutcome)
        .OnCompletion().When(static runCtx => runCtx.OracleOutcome is OracleDone && !OracleRules.IsHollow(runCtx.OracleOutcome)).GoTo(OracleState.Done).Effect(static runCtx => runCtx.Log.Add("ok")).Done()
        .OnCompletion().When(static runCtx => runCtx.OracleOutcome is OracleBlocked && !OracleRules.IsHollow(runCtx.OracleOutcome)).GoTo(OracleState.ParkedBlocked).Done()
        .OnCompletion().When(static runCtx => OracleRules.IsHollow(runCtx.OracleOutcome) && !runCtx.Retried).GoTo(OracleState.Implementing).Effect(static runCtx => runCtx.Retried = true).Done()
        .OnCompletion().Else().GoTo(OracleState.Failed).Effect(static runCtx => runCtx.Log.Add("failed: hollow twice")).Done()
        .OnFault<OracleMaxTurnsException>().GoTo(OracleState.Failed).Effect(OracleActions.WriteMaxTurns).Done()
        .OnFault().GoTo(OracleState.Failed).Effect(OracleActions.WriteFailed).Done()
        .On<StopRequested>().GoTo(OracleState.Stopped).Effect(static (runCtx, _) => runCtx.Log.Add("stopped")).Done()
        .On<LivenessReport>().Internal().Effect(OracleActions.RecordLiveness).Done()
        .On<Heartbeat>().Internal().Effect(OracleActions.WriteHeartbeat).Done()
        .Exit(OracleActions.WriteEndLine))
      .State(OracleState.ParkedBlocked, stateBuilder => stateBuilder
        .Entry(OracleActions.RecordBlocked)
        .On<StopRequested>().GoTo(OracleState.Stopped).Done())
      .Final(OracleState.Done)
      .Final(OracleState.Failed)
      .Final(OracleState.Stopped)
      .Build();

  internal long ImplementingActivationId => ImplementingActivation;

  internal void PostActivityEnd(ISignal endSignal) => PumpMailbox.PostActivityEnd(endSignal);

  internal int MaxConcurrentSteps => PumpMailbox.MaxConcurrentStepCount;
}
