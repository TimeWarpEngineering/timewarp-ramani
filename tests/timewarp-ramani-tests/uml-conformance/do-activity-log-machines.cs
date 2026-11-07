#region Purpose
// Small logging machines for the UML 2.5.1 clause 14.2 conformance tests of 060-008: the doActivity
// and the event pump (uml-conformance/do-activity.cs).
#endregion
#region Design
// DoLogMachine (flat): Working (initial; entry, `.Do<int>` through ActivityProbe, exit; completion ->
//   Finished; DoLeave -> Left; DoRestart -> Working, an external self-transition; internal DoPing,
//   DoHold (blocks the pump on a gate), DoRaise (sends DoPing from the effect) and DoBoom (throws))
//   -> Finished, Left (final).
// CompositeDoMachine: Box (composite with `.Do`; region BoxA -> BoxEnd (final) on BoxNext;
//   completion -> After) -> After (final).
// DoFaultMachine: Outer (composite; OnFault<InvalidOperationException> -> Caught): Inner (`.Do` throws
//   the context's exception; OnFault<ArgumentException> guarded by TakeArgument -> ArgumentCaught).
//   Caught, ArgumentCaught (final).
// The log is locked: the probe reads it from the activity's thread, behaviors write it on the pump.
// Signal names carry a prefix: the example machines share the RamaniExamples namespace.
#endregion

namespace RamaniExamples;

public enum DoLog
{
  Working,
  Finished,
  Left,
}

public sealed record DoLeave : ISignal;

public sealed record DoPing : ISignal;

public sealed record DoRestart : ISignal;

public sealed record DoHold : ISignal;

public sealed record DoRaise : ISignal;

public sealed record DoBoom : ISignal;

public sealed record DoMiss : ISignal;

/// <summary>A thread-safe log.</summary>
public sealed class SyncLog
{
  private readonly List<string> Lines = [];

  public void Add(string line)
  {
    lock (Lines)
    {
      Lines.Add(line);
    }
  }

  public string[] Snapshot()
  {
    lock (Lines)
    {
      return Lines.ToArray();
    }
  }
}

/// <summary>One run of a probed doActivity, controlled by the test.</summary>
public sealed class ProbeRun(CancellationToken token, string[] logAtStart)
{
  public CancellationToken Token { get; } = token;

  public string[] LogAtStart { get; } = logAtStart;

  public TaskCompletionSource<int> Result { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

  public TaskCompletionSource Unwound { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}

/// <summary>A doActivity whose runs the test ends: complete, fail, or cancel through the token.</summary>
public sealed class ActivityProbe
{
  private readonly object Gate = new();
  private readonly List<TaskCompletionSource<ProbeRun>> Runs = [];
  private int Started;

  public bool IgnoreCancellation { get; set; }

  public CancellationToken LatestToken { get; private set; }

  public Task<ProbeRun> RunAsync(int index)
  {
    lock (Gate)
    {
      return Slot(index).Task.WaitAsync(TimeSpan.FromSeconds(10));
    }
  }

  public async Task<int> RunAsync(SyncLog log, CancellationToken cancellationToken)
  {
    ProbeRun run = new(cancellationToken, log.Snapshot());
    lock (Gate)
    {
      LatestToken = cancellationToken;
      Slot(Started++).SetResult(run);
    }

    try
    {
      using CancellationTokenRegistration registration = IgnoreCancellation
        ? default
        : cancellationToken.Register(() => run.Result.TrySetCanceled(cancellationToken));
      return await run.Result.Task.ConfigureAwait(false);
    }
    finally
    {
      run.Unwound.TrySetResult();
    }
  }

  private TaskCompletionSource<ProbeRun> Slot(int index)
  {
    while (Runs.Count <= index)
    {
      Runs.Add(new TaskCompletionSource<ProbeRun>(TaskCreationOptions.RunContinuationsAsynchronously));
    }

    return Runs[index];
  }
}

public sealed class DoLogCtx
{
  public SyncLog Log { get; } = new();

  public ActivityProbe Probe { get; } = new();

  public int Result { get; set; }

  public bool? WasAbortedAtExit { get; set; }

  public TaskCompletionSource Holding { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

  public ManualResetEventSlim Release { get; } = new();

  public Action<ISignal>? Raise { get; set; }

  public DoLogMachine? Machine { get; set; }

  public Task<MachineStep>? Raised { get; set; }
}

public sealed partial class DoLogMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<DoLog, DoLogCtx>("do-log")
      .Initial(DoLog.Working)
      .State(DoLog.Working, s => s
        .Entry(static ctx => ctx.Log.Add("entry Working"))
        .Do<int>(static (ctx, ct) => ctx.Probe.RunAsync(ctx.Log, ct), static (ctx, result) => ctx.Result = result)
        .Exit(static ctx =>
        {
          ctx.WasAbortedAtExit = ctx.Probe.LatestToken.IsCancellationRequested;
          ctx.Log.Add("exit Working");
        })
        .OnCompletion().GoTo(DoLog.Finished).Effect(static ctx => ctx.Log.Add($"completion Working result {ctx.Result}")).Done()
        .On<DoLeave>().GoTo(DoLog.Left).Done()
        .On<DoRestart>().GoTo(DoLog.Working).Done()
        .On<DoPing>().Internal().Effect(static (ctx, _) => ctx.Log.Add("ping")).Done()
        .Refuse<DoMiss>("not while working")
        .On<DoHold>().Internal().Effect(static (ctx, _) =>
        {
          ctx.Log.Add("hold");
          ctx.Holding.TrySetResult();
          ctx.Release.Wait(TimeSpan.FromSeconds(10));
        }).Done()
        .On<DoRaise>().Internal().Effect(static (ctx, _) =>
        {
          ctx.Raise!(new DoPing());
          ctx.Log.Add("raised");
        }).Done()
        .On<DoBoom>().Internal().Effect(static (_, _) => throw new InvalidOperationException("boom")).Done())
      .Final(DoLog.Finished)
      .Final(DoLog.Left)
      .Build();

  partial void OnUnhandled(ISignal signal, DoLog state) => MachineContext.Log.Add($"unhandled {signal.GetType().Name} in {state}");

  internal long WorkingActivationId => WorkingActivation;

  internal int QueuedItems => PumpMailbox.QueuedCount;
}

public enum CompositeDo
{
  Box,
  BoxA,
  BoxEnd,
  After,
}

public sealed record BoxNext : ISignal;

public sealed class CompositeDoCtx
{
  public SyncLog Log { get; } = new();

  public ActivityProbe Probe { get; } = new();
}

public sealed partial class CompositeDoMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<CompositeDo, CompositeDoCtx>("composite-do")
      .Initial(CompositeDo.Box)
      .State(CompositeDo.Box, s => s
        .Entry(static ctx => ctx.Log.Add("entry Box"))
        .Do(static async (ctx, ct) => await ctx.Probe.RunAsync(ctx.Log, ct).ConfigureAwait(false))
        .Initial(CompositeDo.BoxA)
        .State(CompositeDo.BoxA, a => a
          .Entry(static ctx => ctx.Log.Add("entry BoxA"))
          .On<BoxNext>().GoTo(CompositeDo.BoxEnd).Done())
        .Final(CompositeDo.BoxEnd)
        .OnCompletion().GoTo(CompositeDo.After).Effect(static ctx => ctx.Log.Add("completion Box")).Done())
      .Final(CompositeDo.After)
      .Build();
}

public enum DoFault
{
  Outer,
  Inner,
  Caught,
  ArgumentCaught,
}

public sealed class DoFaultCtx
{
  public SyncLog Log { get; } = new();

  public Exception ToThrow { get; set; } = new InvalidOperationException("broken");

  public bool TakeArgument { get; set; } = true;
}

public sealed partial class DoFaultMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<DoFault, DoFaultCtx>("do-fault")
      .Initial(DoFault.Outer)
      .State(DoFault.Outer, s => s
        .Initial(DoFault.Inner)
        .State(DoFault.Inner, i => i
          .Do(static async (ctx, _) =>
          {
            await Task.Yield();
            throw ctx.ToThrow;
          })
          .OnFault<ArgumentException>().When(static (ctx, _) => ctx.TakeArgument).GoTo(DoFault.ArgumentCaught)
            .Effect(static (ctx, fault) => ctx.Log.Add($"Inner caught {fault.Exception.GetType().Name} from {fault.State}")).Done())
        .OnFault<InvalidOperationException>().GoTo(DoFault.Caught)
          .Effect(static (ctx, fault) => ctx.Log.Add($"Outer caught {fault.Exception.GetType().Name} from {fault.State}")).Done())
      .Final(DoFault.Caught)
      .Final(DoFault.ArgumentCaught)
      .Build();
}
