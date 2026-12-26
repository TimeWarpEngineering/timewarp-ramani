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
//
// SyncLog:
// A thread-safe log.
//
// ProbeRun:
// One run of a probed doActivity, controlled by the test.
//
// ActivityProbe:
// A doActivity whose runs the test ends: complete, fail, or cancel through the token.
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

public sealed class ProbeRun(CancellationToken cancellationToken, string[] logAtStart)
{
  public CancellationToken CancellationToken { get; } = cancellationToken;

  public string[] LogAtStart { get; } = logAtStart;

  public TaskCompletionSource<int> ResultTaskCompletionSource { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

  public TaskCompletionSource UnwoundTaskCompletionSource { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}

public sealed class ActivityProbe
{
  private readonly object Gate = new();
  private readonly List<TaskCompletionSource<ProbeRun>> Runs = [];
  private int Started;

  public bool IgnoreCancellation { get; set; }

  public CancellationToken LatestCancellationToken { get; private set; }

  public Task<ProbeRun> RunAsync(int index)
  {
    lock (Gate)
    {
      return Slot(index).Task.WaitAsync(TimeSpan.FromSeconds(10));
    }
  }

  public async Task<int> RunAsync(SyncLog syncLog, CancellationToken cancellationToken)
  {
    ProbeRun probeRun = new(cancellationToken, syncLog.Snapshot());
    lock (Gate)
    {
      LatestCancellationToken = cancellationToken;
      Slot(Started++).SetResult(probeRun);
    }

    try
    {
      using CancellationTokenRegistration cancellationTokenRegistration = IgnoreCancellation
        ? default
        : cancellationToken.Register(() => probeRun.ResultTaskCompletionSource.TrySetCanceled(cancellationToken));
      return await probeRun.ResultTaskCompletionSource.Task.ConfigureAwait(false);
    }
    finally
    {
      probeRun.UnwoundTaskCompletionSource.TrySetResult();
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
  public SyncLog SyncLog { get; } = new();

  public ActivityProbe ActivityProbe { get; } = new();

  public bool FailCompletion { get; set; }

  public int Result { get; set; }

  public bool? WasAbortedAtExit { get; set; }

  public TaskCompletionSource HoldingTaskCompletionSource { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

  public ManualResetEventSlim ReleaseManualResetEventSlim { get; } = new();

  public Action<ISignal>? Raise { get; set; }

  public DoLogMachine? DoLogMachine { get; set; }

  public Task<MachineStep>? Raised { get; set; }
}

public sealed partial class DoLogMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<DoLog, DoLogCtx>("do-log")
      .Initial(DoLog.Working)
      .State(DoLog.Working, stateBuilder => stateBuilder
        .Entry(static doLogCtx => doLogCtx.SyncLog.Add("entry Working"))
        .Do<int>(static (doLogCtx, cancellationToken) => doLogCtx.ActivityProbe.RunAsync(doLogCtx.SyncLog, cancellationToken), static (doLogCtx, result) => doLogCtx.Result = result)
        .Exit(static doLogCtx =>
        {
          doLogCtx.WasAbortedAtExit = doLogCtx.ActivityProbe.LatestCancellationToken.IsCancellationRequested;
          doLogCtx.SyncLog.Add("exit Working");
        })
        .OnCompletion().GoTo(DoLog.Finished).Effect(static doLogCtx =>
        {
          if (doLogCtx.FailCompletion)
          {
            throw new InvalidOperationException("completion failed");
          }

          doLogCtx.SyncLog.Add($"completion Working result {doLogCtx.Result}");
        }).Done()
        .On<Fail>().GoTo(DoLog.Left).Effect(static (_, _) => throw new InvalidOperationException("after cancellation")).Done()
        .On<DoLeave>().GoTo(DoLog.Left).Done()
        .On<DoRestart>().GoTo(DoLog.Working).Done()
        .On<DoPing>().Internal().Effect(static (doLogCtx, _) => doLogCtx.SyncLog.Add("ping")).Done()
        .Refuse<DoMiss>("not while working")
        .On<DoHold>().Internal().Effect(static (doLogCtx, _) =>
        {
          doLogCtx.SyncLog.Add("hold");
          doLogCtx.HoldingTaskCompletionSource.TrySetResult();
          doLogCtx.ReleaseManualResetEventSlim.Wait(TimeSpan.FromSeconds(10));
        }).Done()
        .On<DoRaise>().Internal().Effect(static (doLogCtx, _) =>
        {
          doLogCtx.Raise!(new DoPing());
          doLogCtx.SyncLog.Add("raised");
        }).Done()
        .On<DoBoom>().Internal().Effect(static (_, _) => throw new InvalidOperationException("boom")).Done())
      .Final(DoLog.Finished)
      .Final(DoLog.Left)
      .Build();

  partial void OnUnhandled(ISignal signal, DoLog doLog) => MachineContext.SyncLog.Add($"unhandled {signal.GetType().Name} in {doLog}");

  internal long ActivityStartCount => LastActivation;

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
  public SyncLog SyncLog { get; } = new();

  public ActivityProbe ActivityProbe { get; } = new();
}

public sealed partial class CompositeDoMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<CompositeDo, CompositeDoCtx>("composite-do")
      .Initial(CompositeDo.Box)
      .State(CompositeDo.Box, stateBuilder => stateBuilder
        .Entry(static compositeDoCtx => compositeDoCtx.SyncLog.Add("entry Box"))
        .Do(static async (compositeDoCtx, cancellationToken) => await compositeDoCtx.ActivityProbe.RunAsync(compositeDoCtx.SyncLog, cancellationToken).ConfigureAwait(false))
        .Initial(CompositeDo.BoxA)
        .State(CompositeDo.BoxA, boxAStateBuilder => boxAStateBuilder
          .Entry(static compositeDoCtx => compositeDoCtx.SyncLog.Add("entry BoxA"))
          .On<BoxNext>().GoTo(CompositeDo.BoxEnd).Done())
        .Final(CompositeDo.BoxEnd)
        .OnCompletion().GoTo(CompositeDo.After).Effect(static compositeDoCtx => compositeDoCtx.SyncLog.Add("completion Box")).Done())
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
  public SyncLog SyncLog { get; } = new();

  public Exception ToThrowException { get; set; } = new InvalidOperationException("broken");

  public bool TakeArgument { get; set; } = true;
}

public sealed partial class DoFaultMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<DoFault, DoFaultCtx>("do-fault")
      .Initial(DoFault.Outer)
      .State(DoFault.Outer, stateBuilder => stateBuilder
        .Initial(DoFault.Inner)
        .State(DoFault.Inner, innerStateBuilder => innerStateBuilder
          .Do(static async (doFaultCtx, _) =>
          {
            await Task.Yield();
            throw doFaultCtx.ToThrowException;
          })
          .OnFault<ArgumentException>().When(static (doFaultCtx, _) => doFaultCtx.TakeArgument).GoTo(DoFault.ArgumentCaught)
            .Effect(static (doFaultCtx, doActivityFaulted) => doFaultCtx.SyncLog.Add($"Inner caught {doActivityFaulted.Exception.GetType().Name} from {doActivityFaulted.State}")).Done())
        .OnFault<InvalidOperationException>().GoTo(DoFault.Caught)
          .Effect(static (doFaultCtx, doActivityFaulted) => doFaultCtx.SyncLog.Add($"Outer caught {doActivityFaulted.Exception.GetType().Name} from {doActivityFaulted.State}")).Done())
      .Final(DoFault.Caught)
      .Final(DoFault.ArgumentCaught)
      .Build();
}
