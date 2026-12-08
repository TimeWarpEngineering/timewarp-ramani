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
// exception on Completion; nothing rolls back and the state stays active.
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

    public void OnStep(MachineStep step)
    {
      lock (Steps)
      {
        Steps.Add(step.Signal is null ? "Started" : $"{step.Signal.GetType().Name}:{step.Outcome}");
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

  private static (DoLogMachine Machine, DoLogCtx Context, StepLog Steps) Started(CancellationToken host = default)
  {
    DoLogCtx context = new();
    StepLog steps = new();
    DoLogMachine machine = new() { StepObserver = steps, HostCancellation = host };
    context.Machine = machine;
    context.Raise = machine.Send;
    machine.Start(context);
    return (machine, context, steps);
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
    (_, DoLogCtx context, _) = Started();

    ProbeRun run = await context.Probe.RunAsync(0);

    run.LogAtStart.ShouldBe(["entry Working"]);
  }

  public static async Task DoActivity_Should_ExecuteConcurrentlyWithItsState()
  {
    (DoLogMachine machine, DoLogCtx context, _) = Started();
    ProbeRun run = await context.Probe.RunAsync(0);

    await machine.SendAsync(new DoPing()).WaitAsync(Timeout);
    await machine.SendAsync(new DoPing()).WaitAsync(Timeout);

    run.Result.Task.IsCompleted.ShouldBeFalse();
    context.Log.Snapshot().ShouldBe(["entry Working", "ping", "ping"]);
    machine.State.ShouldBe(DoLog.Working);
  }

  public static async Task OngoingDoActivity_Should_BeAbortedBeforeTheExitBehavior()
  {
    (DoLogMachine machine, DoLogCtx context, _) = Started();
    ProbeRun run = await context.Probe.RunAsync(0);

    await machine.SendAsync(new DoLeave()).WaitAsync(Timeout);
    await machine.WhenIdleAsync().WaitAsync(Timeout);

    machine.State.ShouldBe(DoLog.Left);
    context.WasAbortedAtExit.ShouldBe(true);
    run.Unwound.Task.IsCompleted.ShouldBeTrue("WhenIdleAsync waits for an exited state's activity to unwind");
  }

  public static async Task SimpleStateWithDoActivity_Should_CompleteWhenTheDoActivityCompletes()
  {
    (DoLogMachine machine, DoLogCtx context, StepLog steps) = Started();
    ProbeRun run = await context.Probe.RunAsync(0);
    machine.State.ShouldBe(DoLog.Working);

    run.Result.SetResult(42);
    await machine.Completion.WaitAsync(Timeout);

    machine.State.ShouldBe(DoLog.Finished);
    context.Log.Snapshot().ShouldBe(["entry Working", "exit Working", "completion Working result 42"]);
    steps.Snapshot().ShouldBe(["Started", "DoActivityCompleted:Taken"]);
  }

  public static async Task CompositeWithDoActivity_Should_WaitForTheDoActivityAfterItsRegionIsFinal()
  {
    CompositeDoCtx context = new();
    CompositeDoMachine machine = new();
    machine.Start(context);
    ProbeRun run = await context.Probe.RunAsync(0);

    await machine.SendAsync(new BoxNext()).WaitAsync(Timeout);
    machine.Configuration.ActiveStates.ShouldBe(["Box", "BoxEnd"]);

    run.Result.SetResult(1);
    await machine.Completion.WaitAsync(Timeout);
    machine.State.ShouldBe(CompositeDo.After);
    context.Log.Snapshot().ShouldBe(["entry Box", "entry BoxA", "completion Box"]);
  }

  public static async Task CompositeWithDoActivity_Should_WaitForItsRegionAfterTheDoActivityCompletes()
  {
    CompositeDoCtx context = new();
    CompositeDoMachine machine = new();
    machine.Start(context);
    ProbeRun run = await context.Probe.RunAsync(0);

    run.Result.SetResult(1);
    await run.Unwound.Task.WaitAsync(Timeout);
    await UntilAsync(() => machine.Completion.IsCompleted || machine.Configuration.ActiveStates.Contains("BoxA"));
    await machine.WhenIdleAsync().WaitAsync(Timeout);
    machine.Configuration.ActiveStates.ShouldBe(["Box", "BoxA"]);

    await machine.SendAsync(new BoxNext()).WaitAsync(Timeout);
    await machine.Completion.WaitAsync(Timeout);
    machine.State.ShouldBe(CompositeDo.After);
  }

  public static async Task InternalTransition_Should_NotAbortTheDoActivity()
  {
    (DoLogMachine machine, DoLogCtx context, _) = Started();
    ProbeRun run = await context.Probe.RunAsync(0);
    long activation = machine.WorkingActivationId;

    await machine.SendAsync(new DoPing()).WaitAsync(Timeout);

    run.Token.IsCancellationRequested.ShouldBeFalse();
    machine.WorkingActivationId.ShouldBe(activation);
  }

  public static async Task ExternalSelfTransition_Should_AbortAndRestartTheDoActivity()
  {
    (DoLogMachine machine, DoLogCtx context, _) = Started();
    ProbeRun first = await context.Probe.RunAsync(0);
    long a1 = machine.WorkingActivationId;

    await machine.SendAsync(new DoRestart()).WaitAsync(Timeout);
    ProbeRun second = await context.Probe.RunAsync(1);

    first.Token.IsCancellationRequested.ShouldBeTrue();
    second.Token.IsCancellationRequested.ShouldBeFalse();
    machine.WorkingActivationId.ShouldNotBe(a1);
    context.Log.Snapshot().ShouldBe(["entry Working", "exit Working", "entry Working"]);
  }

  public static async Task ActivityEnd_Should_WaitUntilTheRunningStepCompletes()
  {
    (DoLogMachine machine, DoLogCtx context, StepLog steps) = Started();
    ProbeRun run = await context.Probe.RunAsync(0);
    machine.Send(new DoHold());
    await context.Holding.Task.WaitAsync(Timeout);

    run.Result.SetResult(7);
    await UntilAsync(() => machine.QueuedItems == 1);
    machine.State.ShouldBe(DoLog.Working);
    context.Log.Snapshot().ShouldBe(["entry Working", "hold"]);

    context.Release.Set();
    await machine.Completion.WaitAsync(Timeout);
    steps.Snapshot().ShouldBe(["Started", "DoHold:Taken", "DoActivityCompleted:Taken"]);
  }

  public static async Task ActivityEnd_Should_BeDispatchedBeforePendingSignals()
  {
    (DoLogMachine machine, DoLogCtx context, StepLog steps) = Started();
    ProbeRun run = await context.Probe.RunAsync(0);
    machine.Send(new DoHold());
    await context.Holding.Task.WaitAsync(Timeout);
    machine.Send(new DoLeave());

    run.Result.SetResult(7);
    await UntilAsync(() => machine.QueuedItems == 2);
    context.Release.Set();
    await machine.Completion.WaitAsync(Timeout);
    await machine.WhenIdleAsync().WaitAsync(Timeout);

    machine.State.ShouldBe(DoLog.Finished);
    steps.Snapshot().ShouldBe(["Started", "DoHold:Taken", "DoActivityCompleted:Taken", "DoLeave:Ignored"]);
  }

  public static async Task SignalSentByABehavior_Should_RunAfterItsStepBeforeQueuedSignals()
  {
    (DoLogMachine machine, DoLogCtx context, _) = Started();
    await context.Probe.RunAsync(0);
    machine.Send(new DoHold());
    await context.Holding.Task.WaitAsync(Timeout);
    machine.Send(new DoRaise());
    machine.Send(new DoLeave());

    context.Release.Set();
    await machine.Completion.WaitAsync(Timeout);

    context.Log.Snapshot().ShouldBe(["entry Working", "hold", "raised", "ping", "exit Working"]);
  }

  public static async Task StaleActivityEnd_Should_BeDroppedAndCounted()
  {
    DoLogCtx context = new();
    context.Probe.IgnoreCancellation = true;
    DoLogMachine machine = new();
    machine.Start(context);
    ProbeRun run = await context.Probe.RunAsync(0);
    await machine.SendAsync(new DoLeave()).WaitAsync(Timeout);

    run.Result.SetResult(5);
    await machine.WhenIdleAsync().WaitAsync(Timeout);

    machine.DroppedActivityEnds.ShouldBe(1);
    machine.State.ShouldBe(DoLog.Left);
    context.Result.ShouldBe(0, "a dropped end runs no result behavior");
  }

  public static async Task HostCancellation_Should_EndTheDoActivityWithoutAFault()
  {
    using CancellationTokenSource host = new();
    (DoLogMachine machine, DoLogCtx context, StepLog steps) = Started(host.Token);
    ProbeRun run = await context.Probe.RunAsync(0);

    await host.CancelAsync();
    await run.Unwound.Task.WaitAsync(Timeout);
    await machine.WhenIdleAsync().WaitAsync(Timeout);
    await Task.Delay(50);

    machine.Completion.IsCanceled.ShouldBeTrue();
    machine.State.ShouldBe(DoLog.Working);
    machine.DroppedActivityEnds.ShouldBe(0);
    steps.Snapshot().ShouldBe(["Started"]);
  }

  public static async Task Fault_Should_BeHandledByTheOwningStateFirst()
  {
    DoFaultCtx context = new() { ToThrow = new ArgumentNullException("path") };
    DoFaultMachine machine = new();
    machine.Start(context);

    await machine.Completion.WaitAsync(Timeout);

    machine.State.ShouldBe(DoFault.ArgumentCaught);
    context.Log.Snapshot().ShouldBe(["Inner caught ArgumentNullException from Inner"]);
  }

  public static async Task Fault_Should_FallThroughToTheContainer()
  {
    DoFaultCtx context = new() { ToThrow = new InvalidOperationException("broken") };
    DoFaultMachine machine = new();
    machine.Start(context);

    await machine.Completion.WaitAsync(Timeout);

    machine.State.ShouldBe(DoFault.Caught);
    context.Log.Snapshot().ShouldBe(["Outer caught InvalidOperationException from Inner"]);
  }

  public static async Task UnhandledFault_Should_FailTheMachineWithATypedException()
  {
    DoFaultCtx context = new() { ToThrow = new ArgumentException("bad"), TakeArgument = false };
    DoFaultMachine machine = new();
    machine.Start(context);

    MachineDoActivityFaultedException failure = await Should.ThrowAsync<MachineDoActivityFaultedException>(machine.Completion.WaitAsync(Timeout));

    failure.State.ShouldBe("Inner");
    failure.InnerException.ShouldBeOfType<ArgumentException>();
    machine.Configuration.ActiveStates.ShouldBe(["Outer", "Inner"]);
    Should.Throw<InvalidOperationException>(() => machine.Send(new BoxNext()));
  }

  public static async Task FailedStepSentWithSendAsync_Should_FaultTheCallerOnly()
  {
    (DoLogMachine machine, DoLogCtx context, _) = Started();
    await context.Probe.RunAsync(0);

    InvalidOperationException failure = await Should.ThrowAsync<InvalidOperationException>(machine.SendAsync(new DoBoom()).WaitAsync(Timeout));
    failure.Message.ShouldBe("boom");

    await machine.SendAsync(new DoPing()).WaitAsync(Timeout);
    context.Log.Snapshot().ShouldContain("ping");
    machine.Completion.IsCompleted.ShouldBeFalse();
  }

  public static async Task FailedStepSentWithSend_Should_FailTheMachine()
  {
    (DoLogMachine machine, DoLogCtx context, _) = Started();
    await context.Probe.RunAsync(0);

    machine.Send(new DoBoom());

    InvalidOperationException failure = await Should.ThrowAsync<InvalidOperationException>(machine.Completion.WaitAsync(Timeout));
    failure.Message.ShouldBe("boom");
    Should.Throw<InvalidOperationException>(() => machine.Send(new DoPing()));
  }

  public static async Task ActivityEndAfterThePumpStopped_Should_BeIgnoredWithoutThrowing()
  {
    MachineMailbox mailbox = new("Stopped", static (_, _) => throw new InvalidOperationException("boom"));
    mailbox.Post(new DoActivityCompleted("Working", 1, null));
    await Should.ThrowAsync<InvalidOperationException>(mailbox.Completion.WaitAsync(Timeout));

    Should.NotThrow(() => mailbox.PostActivityEnd(new DoActivityCompleted("Working", 2, null)));
    Should.NotThrow(() => mailbox.PostActivityEnd(new DoActivityFaulted("Working", 2, new InvalidOperationException("late"))));
    mailbox.QueuedCount.ShouldBe(0);
    Should.Throw<InvalidOperationException>(() => mailbox.Post(new DoActivityCompleted("Working", 3, null)));
  }

  public static async Task Restore_Should_RestartTheDoActivityWithoutTheEntryBehavior()
  {
    DoLogCtx context = new();
    DoLogMachine machine = new();
    machine.Restore(new MachineSnapshot(DoLogMachine.DefinitionHash, new MachineConfiguration(["Working"])), context);

    ProbeRun run = await context.Probe.RunAsync(0);

    run.LogAtStart.ShouldBeEmpty();
    run.Result.SetResult(3);
    await machine.Completion.WaitAsync(Timeout);
    machine.State.ShouldBe(DoLog.Finished);
    context.Log.Snapshot().ShouldBe(["exit Working", "completion Working result 3"]);
  }
}
