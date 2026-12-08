#region Purpose
// The 060-008 validation example: ganda's oracle run (the task-work implement or review node) as a
// Ramani machine with a doActivity, modelled locally (no ganda reference). Source:
// kanban/.../060-008-.../example.md, "Machine" and "DSL sketch".
#endregion
#region Design
// One state, Implementing, runs the oracle launch as its `.Do`. The launch is ScriptedLauncher: each
// RunAsync is one launch whose result, failure and cancellation the test controls, so every trace
// is deterministic. Like ganda's launcher, the activity only reads the context (the request and the
// log id) and returns an OracleOutcome; the result behavior stores it in RunCtx.Outcome on the pump.
//
// Differences from the sketch, each because Ramani or UML 2.5.1 decides it (060-008 Results):
// - Completion guards read ctx.Outcome, `(ctx) => ctx.Outcome is OracleDone`, not `(c, o) => o is
//   Done`: the result behavior puts the result in the context before the completion event is
//   dispatched, and a completion transition has no trigger (14.2.3.8.3, SM015).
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

public sealed record LivenessReport(Liveness Value) : ISignal;

public sealed record Heartbeat(int Minutes) : ISignal;

public abstract record OracleOutcome;

public sealed record OracleDone(int Turns, bool HeadMoved) : OracleOutcome;

public sealed record OracleBlocked(string Detail) : OracleOutcome;

public sealed class OracleMaxTurnsException(string message) : Exception(message);

public sealed class OracleLaunch(string logId, CancellationToken token)
{
  public string LogId { get; } = logId;

  public CancellationToken Token { get; } = token;

  public TaskCompletionSource<OracleOutcome> Result { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

  public TaskCompletionSource Unwound { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

  public bool IgnoresCancellation { get; set; }

  public bool WasAborted { get; set; }

  public void Complete(OracleOutcome outcome) => Result.TrySetResult(outcome);

  public void Fail(Exception exception) => Result.TrySetException(exception);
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
        return Started.Count(static slot => slot.Task.IsCompleted);
      }
    }
  }

  public async Task<OracleOutcome> RunAsync(string logId, CancellationToken cancellationToken)
  {
    OracleLaunch launch = new(logId, cancellationToken) { IgnoresCancellation = IgnoreCancellation };
    lock (Gate)
    {
      Slot(Started.Count(static slot => slot.Task.IsCompleted)).SetResult(launch);
    }

    try
    {
      using CancellationTokenRegistration abort = launch.IgnoresCancellation
        ? default
        : cancellationToken.Register(() =>
        {
          launch.WasAborted = true;
          launch.Result.TrySetCanceled(cancellationToken);
        });
      return await launch.Result.Task.ConfigureAwait(false);
    }
    finally
    {
      launch.Unwound.TrySetResult();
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
  public required ScriptedLauncher Launcher { get; init; }

  public string Request { get; init; } = "implement";

  public bool Retried { get; set; }

  public OracleOutcome? Outcome { get; set; }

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
  public static bool IsHollow(OracleOutcome? outcome) => outcome switch
  {
    OracleDone done => done.Turns <= 1 && !done.HeadMoved,
    OracleBlocked blocked => blocked.Detail is "" or "tbd" or "none",
    _ => false,
  };
}

public static class OracleActions
{
  public static void WriteStartLine(RunCtx ctx) => ctx.Log.Add($"start {ctx.LogId}");

  public static void WriteEndLine(RunCtx ctx) => ctx.Log.Add("end");

  public static void WriteMaxTurns(RunCtx ctx, DoActivityFaulted fault) => ctx.Log.Add($"max turns: {fault.Exception.Message}");

  public static void WriteFailed(RunCtx ctx, DoActivityFaulted fault)
  {
    ctx.Log.Add("failed");
    ctx.Log.Add($"detail: {fault.Exception.Message}");
  }

  public static void RecordBlocked(RunCtx ctx)
  {
    ctx.BlockedSection = $"## Blocked\n{((OracleBlocked)ctx.Outcome!).Detail}";
    ctx.Log.Add("blocked");
  }

  public static void RecordLiveness(RunCtx ctx, LivenessReport report)
  {
    ctx.EnterBehavior();
    Thread.SpinWait(50);
    ctx.LeaveBehavior();
    ctx.LastLiveness = report.Value;
    switch (report.Value)
    {
      case Liveness.Alive:
        ctx.Log.Add("liveness: alive");
        break;
      case Liveness.Unknown:
        ctx.Log.Add("liveness warning: probe failed");
        break;
      case Liveness.Exited when !ctx.HasWarnedExited:
        ctx.HasWarnedExited = true;
        ctx.Log.Add("liveness warning: agent exited without a result");
        break;
    }
  }

  public static void WriteHeartbeat(RunCtx ctx, Heartbeat heartbeat)
  {
    ctx.EnterBehavior();
    ctx.Log.Add($"heartbeat {heartbeat.Minutes}m");
    Thread.SpinWait(50);
    ctx.LeaveBehavior();
  }
}

public sealed partial class OracleRunMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<OracleState, RunCtx>("oracle-run")
      .Initial(OracleState.Implementing)
      .State(OracleState.Implementing, s => s
        .Entry(OracleActions.WriteStartLine)
        .Do<OracleOutcome>(static (ctx, ct) => ctx.Launcher.RunAsync(ctx.LogId, ct), static (ctx, outcome) => ctx.Outcome = outcome)
        .OnCompletion().When(static ctx => ctx.Outcome is OracleDone && !OracleRules.IsHollow(ctx.Outcome)).GoTo(OracleState.Done).Effect(static ctx => ctx.Log.Add("ok")).Done()
        .OnCompletion().When(static ctx => ctx.Outcome is OracleBlocked && !OracleRules.IsHollow(ctx.Outcome)).GoTo(OracleState.ParkedBlocked).Done()
        .OnCompletion().When(static ctx => OracleRules.IsHollow(ctx.Outcome) && !ctx.Retried).GoTo(OracleState.Implementing).Effect(static ctx => ctx.Retried = true).Done()
        .OnCompletion().Else().GoTo(OracleState.Failed).Effect(static ctx => ctx.Log.Add("failed: hollow twice")).Done()
        .OnFault<OracleMaxTurnsException>().GoTo(OracleState.Failed).Effect(OracleActions.WriteMaxTurns).Done()
        .OnFault().GoTo(OracleState.Failed).Effect(OracleActions.WriteFailed).Done()
        .On<StopRequested>().GoTo(OracleState.Stopped).Effect(static (ctx, _) => ctx.Log.Add("stopped")).Done()
        .On<LivenessReport>().Internal().Effect(OracleActions.RecordLiveness).Done()
        .On<Heartbeat>().Internal().Effect(OracleActions.WriteHeartbeat).Done()
        .Exit(OracleActions.WriteEndLine))
      .State(OracleState.ParkedBlocked, s => s
        .Entry(OracleActions.RecordBlocked)
        .On<StopRequested>().GoTo(OracleState.Stopped).Done())
      .Final(OracleState.Done)
      .Final(OracleState.Failed)
      .Final(OracleState.Stopped)
      .Build();

  internal long ImplementingActivationId => ImplementingActivation;

  internal void PostActivityEnd(ISignal end) => PumpMailbox.PostActivityEnd(end);

  internal int MaxConcurrentSteps => PumpMailbox.MaxConcurrentStepCount;
}
