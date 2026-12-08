#region Purpose
// The 060-005 acceptance traces: every trace in example.md ("Trace and journal rows", "Resume after
// step 3", "Changed definition", "Crash window") runs against the generated JournalTaskPhaseMachine
// through MachineJournal.
#endregion
#region Design
// "The traces are the tests." A restart is a new machine and a new context over the same journal
// (an InMemoryJournal instance kept across the "restart", or a MachineFileJournal reopened from its
// file). Each test checks the rows the journal holds and the behaviors the context logged.
//
// Trace_Should_AppendOneRowPerStepAsInTheExample:
// Example.md "Trace and journal rows": steps 0-6, one row per step, with the actions of each step.
//
// ResumeAfterStep3_Should_RestoreInProgressWithoutRunningAnyAction:
// Example.md "Resume after step 3": restore [InProgress] from the last row, run no action, and
// append the next signal as step 4.
//
// FileJournal_Should_RoundTripTheConfigurationAcrossARestart:
// A durable journal: the restart reopens the file in a new journal instance.
//
// Rows_Should_BeUniquePerStep:
// Rows are unique per step: InMemoryJournal refuses a second row for the same step.
//
// ChangedDefinition_Should_RefuseBeforeAnyActionOrAppend:
// Example.md "Changed definition" case 1: the running build's hash differs from the rows'.
//
// HandEditedConfiguration_Should_BeRefusedAsNotValid:
// Example.md case 2: the hash matches but the stored configuration names a state the definition lacks.
//
// MixedHashes_Should_BeRefusedAtTheFirstDifferentRow:
// Example.md case 3: rows with mixed hashes are refused, even when the last row matches.
//
// Gap_Should_BeRefused:
// The example's restore steps 2-3: rows are ordered by n, with no gap and no duplicate.
//
// EmptyJournal_Should_StartThenRestoreOnTheNextProcess:
// "Never started" (no rows) differs from "started and waiting": StartOrRestore starts once.
//
// FailedStep_Should_NotBeJournaled:
// A step that throws is not journaled; the steps before it are.
//
// CrashBeforeAppend_Should_RestoreThePreviousStepAndRunTheActionAgain:
// Example.md "Crash window", first row: a crash after the step's actions and before its append
// restores the previous configuration, and the resent signal runs the action again.
//
// DerivedStateAhead_Should_ReconcileWithAJournaledSignal:
// Decision: restore trusts the journal; a host that derives the same fact elsewhere
// reconciles by sending a signal with the derived facts, which is journaled like any step.
//
// FailedAppend_Should_KeepTheStepForTheNextFlush:
// An append that throws after the step ran keeps the step pending under the
// same number; the next send writes it first, once, and restore sees no gap.
//
// CancelledAppend_Should_BeRetriedByFlushAsync:
// A cancelled append keeps the step too; FlushAsync retries it without a new signal.
//
// FailedStartedRow_Should_BeWrittenByTheNextFlush:
// A failed Started row (step 0) is kept as well and written by the next flush.
#endregion

using RamaniJournalExamples;

namespace RamaniJournalTests;

[TestTag("Journal")]
public class TaskPhaseJournal_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<TaskPhaseJournal_Given_>();

  private static readonly MachineJournalOptions Options = new()
  {
    SignalPayloadOptions = JournalSignalJsonContext.Default.Options,
  };

  private static (MachineJournal<JournalTaskContext> Journal, JournalTaskPhaseMachine Machine, JournalTaskContext Context) Attach(
    IJournal journal,
    MachineJournalOptions? options = null)
  {
    JournalTaskPhaseMachine machine = new();
    return (new MachineJournal<JournalTaskContext>(machine, journal, options ?? Options), machine, new JournalTaskContext());
  }

  private static async Task<JournalTaskContext> RunThroughStep3(IJournal journal)
  {
    (MachineJournal<JournalTaskContext> journaled, _, JournalTaskContext context) = Attach(journal);
    await journaled.StartAsync(context);
    await journaled.SendAsync(new MoveToDo());
    await journaled.SendAsync(new Claim());
    await journaled.SendAsync(new MoveInProgress());
    return context;
  }

  private static MachineStepResult ResultOf(JournalEntry entry) => entry.Result.ShouldBeOfType<MachineStepResult>();

  public static async Task Trace_Should_AppendOneRowPerStepAsInTheExample()
  {
    InMemoryJournal journal = new();
    FixedTimeProvider clock = new();
    (MachineJournal<JournalTaskContext> journaled, _, JournalTaskContext context) = Attach(
      journal,
      new MachineJournalOptions { SignalPayloadOptions = JournalSignalJsonContext.Default.Options, TimeProvider = clock });

    await journaled.StartAsync(context);
    context.Log.ShouldBe(["entry Backlog"]);
    await journaled.SendAsync(new MoveToDo());
    await journaled.SendAsync(new Claim());
    await journaled.SendAsync(new MoveInProgress());
    context.Log.Clear();
    await journaled.SendAsync(new MoveDone(MergedToDefault: false));
    context.Log.ShouldBeEmpty();
    await journaled.SendAsync(new MoveDone(MergedToDefault: true));
    context.Log.ShouldBe(["exit InProgress", "entry Done"]);
    await journaled.SendAsync(new Collect());
    context.Log.ShouldBe(["exit InProgress", "entry Done", "exit Done", "entry Collected", "ReleaseClaimAndRemoveWorktree"]);

    IReadOnlyList<JournalEntry> rows = journal.Entries;
    rows.Select(static e => $"{e.EventId} {e.NodeId} {ResultOf(e).Outcome} {ResultOf(e).ActiveConfiguration}").ShouldBe
    ([
      "1 machine:task-phase:step:0 Started [Backlog]",
      "2 machine:task-phase:step:1 Taken [ToDo]",
      "3 machine:task-phase:step:2 Taken [Claimed]",
      "4 machine:task-phase:step:3 Taken [InProgress]",
      "5 machine:task-phase:step:4 Ignored [InProgress]",
      "6 machine:task-phase:step:5 Taken [Done]",
      "7 machine:task-phase:step:6 Taken [Collected]",
    ]);

    ResultOf(rows[0]).Signal.ShouldBeNull();
    ResultOf(rows[3]).Signal!.TypeName.ShouldBe("RamaniJournalExamples.MoveInProgress");
    SignalRecord discarded = ResultOf(rows[4]).Signal!;
    discarded.TypeName.ShouldBe("RamaniJournalExamples.MoveDone");
    discarded.Payload!.Value.GetProperty("MergedToDefault").GetBoolean().ShouldBeFalse();
    ResultOf(rows[5]).Signal!.Payload!.Value.GetProperty("MergedToDefault").GetBoolean().ShouldBeTrue();

    for (int i = 0; i < rows.Count; i++)
    {
      JournalEntry entry = rows[i];
      entry.Kind.ShouldBe(NodeKind.Compute);
      entry.NestPath.ShouldBe("");
      entry.GateDecision.ShouldBeNull();
      entry.Timestamp.ShouldBe(FixedTimeProvider.Origin.AddSeconds(i));
      ResultOf(entry).DefinitionHash.ShouldBe(JournalTaskPhaseMachine.DefinitionHash);
      entry.ResultHash.ShouldBe(ProvenanceHash.Sha256Hex(ResultOf(entry), MachineJournalJsonContext.Default.MachineStepResult));
      entry.PreviousEntryHash.ShouldBe(i == 0 ? null : ProvenanceHash.EntrySha256Hex(rows[i - 1]));
    }

    journaled.NextStep.ShouldBe(7);
  }

  public static async Task ResumeAfterStep3_Should_RestoreInProgressWithoutRunningAnyAction()
  {
    InMemoryJournal journal = new();
    await RunThroughStep3(journal);
    MachineConfiguration before = ResultOf(journal.Entries[^1]).ActiveConfiguration;

    (MachineJournal<JournalTaskContext> journaled, JournalTaskPhaseMachine machine, JournalTaskContext context) = Attach(journal);
    bool restored = await journaled.RestoreAsync(context);

    restored.ShouldBeTrue();
    machine.State.ShouldBe(JournalPhase.InProgress);
    machine.Configuration.ShouldBe(before);
    context.Log.ShouldBeEmpty();
    journal.Entries.Count.ShouldBe(4);
    journaled.NextStep.ShouldBe(4);

    await journaled.SendAsync(new MoveDone(MergedToDefault: false));
    await journaled.SendAsync(new MoveDone(MergedToDefault: true));

    context.Log.ShouldBe(["exit InProgress", "entry Done"]);
    journal.Entries.Skip(4).Select(static e => $"{e.EventId} {e.NodeId} {ResultOf(e).Outcome} {ResultOf(e).ActiveConfiguration}").ShouldBe
    ([
      "5 machine:task-phase:step:4 Ignored [InProgress]",
      "6 machine:task-phase:step:5 Taken [Done]",
    ]);
  }

  public static async Task FileJournal_Should_RoundTripTheConfigurationAcrossARestart()
  {
    string directory = Path.Combine(Path.GetTempPath(), "ramani-journal-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);
    string path = Path.Combine(directory, "machine.journal.json");
    try
    {
      await RunThroughStep3(new MachineFileJournal(path));

      MachineFileJournal reopened = new(path);
      reopened.Entries.Count.ShouldBe(4);
      reopened.Entries[^1].Result.ShouldBeOfType<JsonElement>();
      (MachineJournal<JournalTaskContext> journaled, JournalTaskPhaseMachine machine, JournalTaskContext context) = Attach(reopened);
      (await journaled.RestoreAsync(context)).ShouldBeTrue();

      machine.Configuration.ActiveStates.ShouldBe(["InProgress"]);
      context.Log.ShouldBeEmpty();
      await journaled.SendAsync(new MoveDone(MergedToDefault: true));
      new MachineFileJournal(path).Entries.Select(static e => e.NodeId).Last().ShouldBe("machine:task-phase:step:4");
      MachineJournalRow.Read(new MachineFileJournal(path), "task-phase")[^1].Result.ActiveConfiguration.ActiveStates.ShouldBe(["Done"]);
    }
    finally
    {
      Directory.Delete(directory, recursive: true);
    }
  }

  public static async Task Rows_Should_BeUniquePerStep()
  {
    InMemoryJournal journal = new();
    await RunThroughStep3(journal);

    journal.Entries.Select(static e => e.NodeId).Distinct().Count().ShouldBe(4);
    Should.Throw<InvalidOperationException>(() => journal.AppendAsync(new JournalEntry
    {
      NodeId = MachineJournalRow.NodeId("task-phase", 3),
      Kind = NodeKind.Compute,
      Result = null,
    }));
  }

  public static async Task ChangedDefinition_Should_RefuseBeforeAnyActionOrAppend()
  {
    InMemoryJournal journal = new();
    await RunThroughStep3(journal);
    ChangedTaskPhaseMachine changed = new();
    MachineJournal<JournalTaskContext> journaled = new(changed, journal, Options);
    JournalTaskContext context = new();

    ChangedTaskPhaseMachine.DefinitionHash.ShouldNotBe(JournalTaskPhaseMachine.DefinitionHash);
    MachineDefinitionChangedException refusal = await Should.ThrowAsync<MachineDefinitionChangedException>(() => journaled.RestoreAsync(context));

    refusal.MachineName.ShouldBe("task-phase");
    refusal.StoredHash.ShouldBe(JournalTaskPhaseMachine.DefinitionHash);
    refusal.CurrentHash.ShouldBe(ChangedTaskPhaseMachine.DefinitionHash);
    refusal.Message.ShouldContain("Machine 'task-phase' definition changed");
    refusal.Message.ShouldContain(JournalTaskPhaseMachine.DefinitionHash);
    refusal.Message.ShouldContain(ChangedTaskPhaseMachine.DefinitionHash);
    changed.IsStarted.ShouldBeFalse();
    context.Log.ShouldBeEmpty();
    journal.Entries.Count.ShouldBe(4);
  }

  public static async Task HandEditedConfiguration_Should_BeRefusedAsNotValid()
  {
    InMemoryJournal journal = new();
    await journal.AppendAsync(new JournalEntry
    {
      EventId = 1,
      NodeId = MachineJournalRow.NodeId("task-phase", 0),
      Kind = NodeKind.Compute,
      Result = new MachineStepResult(JournalTaskPhaseMachine.DefinitionHash, null, new MachineConfiguration(["Merged"]), MachineStepOutcome.Started),
    });
    (MachineJournal<JournalTaskContext> journaled, JournalTaskPhaseMachine machine, JournalTaskContext context) = Attach(journal);

    MachineConfigurationNotValidException refusal = await Should.ThrowAsync<MachineConfigurationNotValidException>(() => journaled.RestoreAsync(context));

    refusal.Message.ShouldContain("not valid for machine 'task-phase' definition");
    machine.IsStarted.ShouldBeFalse();
    context.Log.ShouldBeEmpty();
  }

  public static async Task MixedHashes_Should_BeRefusedAtTheFirstDifferentRow()
  {
    InMemoryJournal journal = new();
    await RunThroughStep3(journal);
    InMemoryJournal mixed = new();
    foreach (JournalEntry entry in journal.Entries)
    {
      MachineStepResult result = ResultOf(entry);
      await mixed.AppendAsync(new JournalEntry
      {
        EventId = entry.EventId,
        NodeId = entry.NodeId,
        Kind = entry.Kind,
        Result = entry.NodeId.EndsWith(":0", StringComparison.Ordinal) ? result with { DefinitionHash = ChangedTaskPhaseMachine.DefinitionHash } : result,
      });
    }

    (MachineJournal<JournalTaskContext> journaled, JournalTaskPhaseMachine machine, JournalTaskContext context) = Attach(mixed);
    MachineDefinitionChangedException refusal = await Should.ThrowAsync<MachineDefinitionChangedException>(() => journaled.RestoreAsync(context));

    refusal.StepNumber.ShouldBe(0);
    refusal.Message.ShouldContain("at step 0");
    machine.IsStarted.ShouldBeFalse();
  }

  public static async Task Gap_Should_BeRefused()
  {
    InMemoryJournal journal = new();
    await RunThroughStep3(journal);
    InMemoryJournal gapped = new();
    foreach (JournalEntry entry in journal.Entries.Where(static e => !e.NodeId.EndsWith(":2", StringComparison.Ordinal)))
    {
      await gapped.AppendAsync(entry);
    }

    (MachineJournal<JournalTaskContext> journaled, _, JournalTaskContext context) = Attach(gapped);

    (await Should.ThrowAsync<InvalidOperationException>(() => journaled.RestoreAsync(context)))
      .Message.ShouldContain("step 2 is missing");
  }

  public static async Task RowsOutOfEventOrder_Should_BeOrderedByStepNumber()
  {
    InMemoryJournal journal = new();
    await RunThroughStep3(journal);
    InMemoryJournal reordered = new();
    await reordered.AppendAsync(new JournalEntry { NodeId = "other-node", Kind = NodeKind.Compute, Result = null });
    foreach (JournalEntry entry in journal.Entries.Reverse())
    {
      await reordered.AppendAsync(entry);
    }

    (MachineJournal<JournalTaskContext> journaled, JournalTaskPhaseMachine machine, JournalTaskContext context) = Attach(reordered);
    (await journaled.RestoreAsync(context)).ShouldBeTrue();

    machine.State.ShouldBe(JournalPhase.InProgress);
    journaled.NextStep.ShouldBe(4);
  }

  public static async Task EmptyJournal_Should_StartThenRestoreOnTheNextProcess()
  {
    InMemoryJournal journal = new();
    (MachineJournal<JournalTaskContext> first, _, JournalTaskContext firstContext) = Attach(journal);

    (await first.StartOrRestoreAsync(firstContext)).ShouldBeFalse();
    firstContext.Log.ShouldBe(["entry Backlog"]);

    (MachineJournal<JournalTaskContext> second, _, JournalTaskContext secondContext) = Attach(journal);
    (await second.StartOrRestoreAsync(secondContext)).ShouldBeTrue();
    secondContext.Log.ShouldBeEmpty();

    (MachineJournal<JournalTaskContext> third, _, JournalTaskContext thirdContext) = Attach(journal);
    await Should.ThrowAsync<InvalidOperationException>(() => third.StartAsync(thirdContext));
    thirdContext.Log.ShouldBeEmpty();
  }

  public static async Task FailedStep_Should_NotBeJournaled()
  {
    InMemoryJournal journal = new();
    await RunThroughStep3(journal);
    (MachineJournal<JournalTaskContext> journaled, JournalTaskPhaseMachine machine, JournalTaskContext context) = Attach(journal);
    await journaled.RestoreAsync(context);
    context.FailEntryOf = "Done";

    await Should.ThrowAsync<InvalidOperationException>(() => journaled.SendAsync(new MoveDone(MergedToDefault: true)));

    journal.Entries.Count.ShouldBe(4);
    journaled.NextStep.ShouldBe(4);
  }

  public static async Task CrashBeforeAppend_Should_RestoreThePreviousStepAndRunTheActionAgain()
  {
    InMemoryJournal journal = new();
    (MachineJournal<JournalTaskContext> journaled, _, JournalTaskContext context) = Attach(journal);
    await journaled.StartAsync(context);
    await journaled.SendAsync(new MoveToDo());
    await journaled.SendAsync(new Claim());
    JournalTaskPhaseMachine crashed = new();
    crashed.Restore(JournalPhase.Claimed, context);
    crashed.Send(new MoveInProgress());
    context.Log[^1].ShouldBe("WriteInProgressColumn");

    (MachineJournal<JournalTaskContext> resumed, JournalTaskPhaseMachine machine, JournalTaskContext resumedContext) = Attach(journal);
    await resumed.RestoreAsync(resumedContext);
    machine.State.ShouldBe(JournalPhase.Claimed);
    await resumed.SendAsync(new MoveInProgress());

    resumedContext.Log.ShouldBe(["exit Claimed", "entry InProgress", "WriteInProgressColumn"]);
    journal.Entries[^1].NodeId.ShouldBe("machine:task-phase:step:3");
  }

  public static async Task DerivedStateAhead_Should_ReconcileWithAJournaledSignal()
  {
    InMemoryJournal journal = new();
    await RunThroughStep3(journal);
    bool boardSaysMerged = true;
    (MachineJournal<JournalTaskContext> journaled, JournalTaskPhaseMachine machine, JournalTaskContext context) = Attach(journal);
    await journaled.RestoreAsync(context);

    machine.State.ShouldBe(JournalPhase.InProgress);
    if (boardSaysMerged && machine.State == JournalPhase.InProgress)
    {
      await journaled.SendAsync(new MoveDone(MergedToDefault: true));
    }

    machine.State.ShouldBe(JournalPhase.Done);
    ResultOf(journal.Entries[^1]).Signal!.TypeName.ShouldBe("RamaniJournalExamples.MoveDone");
    journal.Entries[^1].NodeId.ShouldBe("machine:task-phase:step:4");
  }

  public static async Task FailedAppend_Should_KeepTheStepForTheNextFlush()
  {
    FailingJournal journal = new();
    (MachineJournal<JournalTaskContext> journaled, JournalTaskPhaseMachine machine, JournalTaskContext context) = Attach(journal);
    await journaled.StartAsync(context);
    journal.FailNext = 1;

    await Should.ThrowAsync<IOException>(() => journaled.SendAsync(new MoveToDo()));

    machine.State.ShouldBe(JournalPhase.ToDo);
    journal.Entries.Count.ShouldBe(1);
    journaled.NextStep.ShouldBe(1);
    journaled.PendingStepCount.ShouldBe(1);

    await journaled.SendAsync(new Claim());

    journal.Entries.Select(entry => entry.NodeId).ShouldBe(
      ["machine:task-phase:step:0", "machine:task-phase:step:1", "machine:task-phase:step:2"]);
    ResultOf(journal.Entries[1]).Signal!.TypeName.ShouldBe("RamaniJournalExamples.MoveToDo");
    ResultOf(journal.Entries[2]).Signal!.TypeName.ShouldBe("RamaniJournalExamples.Claim");
    journaled.NextStep.ShouldBe(3);
    journaled.PendingStepCount.ShouldBe(0);

    (MachineJournal<JournalTaskContext> resumed, JournalTaskPhaseMachine restored, JournalTaskContext resumedContext) = Attach(journal);
    (await resumed.RestoreAsync(resumedContext)).ShouldBeTrue();
    restored.State.ShouldBe(JournalPhase.Claimed);
    resumed.NextStep.ShouldBe(3);
  }

  public static async Task CancelledAppend_Should_BeRetriedByFlushAsync()
  {
    InMemoryJournal journal = new();
    (MachineJournal<JournalTaskContext> journaled, _, JournalTaskContext context) = Attach(journal);
    await journaled.StartAsync(context);
    using CancellationTokenSource cancelled = new();
    await cancelled.CancelAsync();

    await Should.ThrowAsync<OperationCanceledException>(() => journaled.SendAsync(new MoveToDo(), cancelled.Token));

    journal.Entries.Count.ShouldBe(1);
    journaled.PendingStepCount.ShouldBe(1);

    await journaled.FlushAsync();

    journal.Entries.Count.ShouldBe(2);
    journal.Entries[^1].NodeId.ShouldBe("machine:task-phase:step:1");
    journaled.NextStep.ShouldBe(2);
    journaled.PendingStepCount.ShouldBe(0);
    MachineJournalRow.Read(journal, "task-phase").Count.ShouldBe(2);
  }

  public static async Task FailedStartedRow_Should_BeWrittenByTheNextFlush()
  {
    FailingJournal journal = new() { FailNext = 1 };
    (MachineJournal<JournalTaskContext> journaled, _, JournalTaskContext context) = Attach(journal);

    await Should.ThrowAsync<IOException>(() => journaled.StartAsync(context));
    journal.Entries.Count.ShouldBe(0);

    await journaled.SendAsync(new MoveToDo());

    journal.Entries.Select(entry => entry.NodeId).ShouldBe(["machine:task-phase:step:0", "machine:task-phase:step:1"]);
    ResultOf(journal.Entries[0]).Signal.ShouldBeNull();
    journal.Attempts.ShouldBe(3);
  }

  public static async Task NestPath_Should_SeparateTwoMachinesWithTheSameName()
  {
    InMemoryJournal journal = new();
    (MachineJournal<JournalTaskContext> root, _, JournalTaskContext rootContext) = Attach(journal);
    (MachineJournal<JournalTaskContext> child, _, JournalTaskContext childContext) = Attach(
      journal,
      new MachineJournalOptions { NestPath = "child" });

    await root.StartAsync(rootContext);
    await child.StartAsync(childContext);
    await child.SendAsync(new MoveToDo());

    MachineJournalRow.Read(journal, "task-phase").Count.ShouldBe(1);
    MachineJournalRow.Read(journal, "task-phase", "child").Count.ShouldBe(2);
  }

  public static async Task Attach_Should_RefuseAStartedMachineOrASecondObserver()
  {
    JournalTaskPhaseMachine started = new();
    started.Start(new JournalTaskContext());
    Should.Throw<InvalidOperationException>(() => new MachineJournal<JournalTaskContext>(started, new InMemoryJournal()));

    JournalTaskPhaseMachine observed = new();
    _ = new MachineJournal<JournalTaskContext>(observed, new InMemoryJournal());
    Should.Throw<InvalidOperationException>(() => new MachineJournal<JournalTaskContext>(observed, new InMemoryJournal()));
    await Task.CompletedTask;
  }
}
