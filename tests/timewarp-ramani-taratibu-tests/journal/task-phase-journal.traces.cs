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

  private static readonly MachineJournalOptions MachineJournalOptions = new()
  {
    SignalPayloadJsonSerializerOptions = JournalSignalJsonContext.Default.Options,
  };

  private static (MachineJournal<JournalTaskContext> Journal, JournalTaskPhaseMachine Machine, JournalTaskContext Context) Attach(
    IJournal journal,
    MachineJournalOptions? machineJournalOptions = null)
  {
    JournalTaskPhaseMachine journalTaskPhaseMachine = new();
    return (new MachineJournal<JournalTaskContext>(journalTaskPhaseMachine, journal, machineJournalOptions ?? MachineJournalOptions), journalTaskPhaseMachine, new JournalTaskContext());
  }

  private static async Task<JournalTaskContext> RunThroughStep3(IJournal journal)
  {
    (MachineJournal<JournalTaskContext> journaledMachineJournal, _, JournalTaskContext journalTaskContext) = Attach(journal);
    await journaledMachineJournal.StartAsync(journalTaskContext);
    await journaledMachineJournal.SendAsync(new MoveToDo());
    await journaledMachineJournal.SendAsync(new Claim());
    await journaledMachineJournal.SendAsync(new MoveInProgress());
    return journalTaskContext;
  }

  private static MachineStepResult ResultOf(JournalEntry journalEntry) => journalEntry.Result.ShouldBeOfType<MachineStepResult>();

  public static async Task Trace_Should_AppendOneRowPerStepAsInTheExample()
  {
    InMemoryJournal inMemoryJournal = new();
    FixedTimeProvider clockFixedTimeProvider = new();
    (MachineJournal<JournalTaskContext> journaledMachineJournal, _, JournalTaskContext journalTaskContext) = Attach(
      inMemoryJournal,
      new MachineJournalOptions { SignalPayloadJsonSerializerOptions = JournalSignalJsonContext.Default.Options, TimeProvider = clockFixedTimeProvider });

    await journaledMachineJournal.StartAsync(journalTaskContext);
    journalTaskContext.Log.ShouldBe(["entry Backlog"]);
    await journaledMachineJournal.SendAsync(new MoveToDo());
    await journaledMachineJournal.SendAsync(new Claim());
    await journaledMachineJournal.SendAsync(new MoveInProgress());
    journalTaskContext.Log.Clear();
    await journaledMachineJournal.SendAsync(new MoveDone(MergedToDefault: false));
    journalTaskContext.Log.ShouldBeEmpty();
    await journaledMachineJournal.SendAsync(new MoveDone(MergedToDefault: true));
    journalTaskContext.Log.ShouldBe(["exit InProgress", "entry Done"]);
    await journaledMachineJournal.SendAsync(new Collect());
    journalTaskContext.Log.ShouldBe(["exit InProgress", "entry Done", "exit Done", "entry Collected", "ReleaseClaimAndRemoveWorktree"]);

    IReadOnlyList<JournalEntry> rows = inMemoryJournal.Entries;
    rows.Select(static journalEntry => $"{journalEntry.EventId} {journalEntry.NodeId} {ResultOf(journalEntry).MachineStepOutcome} {ResultOf(journalEntry).ActiveMachineConfiguration}").ShouldBe
    ([
      "1 machine:task-phase:step:0 Started [Backlog]",
      "2 machine:task-phase:step:1 Taken [ToDo]",
      "3 machine:task-phase:step:2 Taken [Claimed]",
      "4 machine:task-phase:step:3 Taken [InProgress]",
      "5 machine:task-phase:step:4 Ignored [InProgress]",
      "6 machine:task-phase:step:5 Taken [Done]",
      "7 machine:task-phase:step:6 Taken [Collected]",
    ]);

    ResultOf(rows[0]).SignalRecord.ShouldBeNull();
    ResultOf(rows[3]).SignalRecord!.TypeName.ShouldBe("RamaniJournalExamples.MoveInProgress");
    SignalRecord discardedSignalRecord = ResultOf(rows[4]).SignalRecord!;
    discardedSignalRecord.TypeName.ShouldBe("RamaniJournalExamples.MoveDone");
    discardedSignalRecord.Payload!.Value.GetProperty("MergedToDefault").GetBoolean().ShouldBeFalse();
    ResultOf(rows[5]).SignalRecord!.Payload!.Value.GetProperty("MergedToDefault").GetBoolean().ShouldBeTrue();

    for (int i = 0; i < rows.Count; i++)
    {
      JournalEntry journalEntry = rows[i];
      journalEntry.Kind.ShouldBe(NodeKind.Compute);
      journalEntry.NestPath.ShouldBe("");
      journalEntry.GateDecision.ShouldBeNull();
      journalEntry.Timestamp.ShouldBe(FixedTimeProvider.Origin.AddSeconds(i));
      ResultOf(journalEntry).DefinitionHash.ShouldBe(JournalTaskPhaseMachine.DefinitionHash);
      journalEntry.ResultHash.ShouldBe(ProvenanceHash.Sha256Hex(ResultOf(journalEntry), MachineJournalJsonContext.Default.MachineStepResult));
      journalEntry.PreviousEntryHash.ShouldBe(i == 0 ? null : ProvenanceHash.EntrySha256Hex(rows[i - 1]));
    }

    journaledMachineJournal.NextStep.ShouldBe(7);
  }

  public static async Task ResumeAfterStep3_Should_RestoreInProgressWithoutRunningAnyAction()
  {
    InMemoryJournal inMemoryJournal = new();
    await RunThroughStep3(inMemoryJournal);
    MachineConfiguration beforeMachineConfiguration = ResultOf(inMemoryJournal.Entries[^1]).ActiveMachineConfiguration;

    (MachineJournal<JournalTaskContext> journaledMachineJournal, JournalTaskPhaseMachine journalTaskPhaseMachine, JournalTaskContext journalTaskContext) = Attach(inMemoryJournal);
    bool restored = await journaledMachineJournal.RestoreAsync(journalTaskContext);

    restored.ShouldBeTrue();
    journalTaskPhaseMachine.State.ShouldBe(JournalPhase.InProgress);
    journalTaskPhaseMachine.MachineConfiguration.ShouldBe(beforeMachineConfiguration);
    journalTaskContext.Log.ShouldBeEmpty();
    inMemoryJournal.Entries.Count.ShouldBe(4);
    journaledMachineJournal.NextStep.ShouldBe(4);

    await journaledMachineJournal.SendAsync(new MoveDone(MergedToDefault: false));
    await journaledMachineJournal.SendAsync(new MoveDone(MergedToDefault: true));

    journalTaskContext.Log.ShouldBe(["exit InProgress", "entry Done"]);
    inMemoryJournal.Entries.Skip(4).Select(static journalEntry => $"{journalEntry.EventId} {journalEntry.NodeId} {ResultOf(journalEntry).MachineStepOutcome} {ResultOf(journalEntry).ActiveMachineConfiguration}").ShouldBe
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

      MachineFileJournal reopenedMachineFileJournal = new(path);
      reopenedMachineFileJournal.Entries.Count.ShouldBe(4);
      reopenedMachineFileJournal.Entries[^1].Result.ShouldBeOfType<JsonElement>();
      (MachineJournal<JournalTaskContext> journaledMachineJournal, JournalTaskPhaseMachine journalTaskPhaseMachine, JournalTaskContext journalTaskContext) = Attach(reopenedMachineFileJournal);
      (await journaledMachineJournal.RestoreAsync(journalTaskContext)).ShouldBeTrue();

      journalTaskPhaseMachine.MachineConfiguration.ActiveStates.ShouldBe(["InProgress"]);
      journalTaskContext.Log.ShouldBeEmpty();
      await journaledMachineJournal.SendAsync(new MoveDone(MergedToDefault: true));
      new MachineFileJournal(path).Entries.Select(static journalEntry => journalEntry.NodeId).Last().ShouldBe("machine:task-phase:step:4");
      MachineJournalRow.Read(new MachineFileJournal(path), "task-phase")[^1].MachineStepResult.ActiveMachineConfiguration.ActiveStates.ShouldBe(["Done"]);
    }
    finally
    {
      Directory.Delete(directory, recursive: true);
    }
  }

  public static async Task Rows_Should_BeUniquePerStep()
  {
    InMemoryJournal inMemoryJournal = new();
    await RunThroughStep3(inMemoryJournal);

    inMemoryJournal.Entries.Select(static journalEntry => journalEntry.NodeId).Distinct().Count().ShouldBe(4);
    Should.Throw<InvalidOperationException>(() => inMemoryJournal.AppendAsync(new JournalEntry
    {
      NodeId = MachineJournalRow.NodeId("task-phase", 3),
      Kind = NodeKind.Compute,
      Result = null,
    }));
  }

  public static async Task ChangedDefinition_Should_RefuseBeforeAnyActionOrAppend()
  {
    InMemoryJournal inMemoryJournal = new();
    await RunThroughStep3(inMemoryJournal);
    ChangedTaskPhaseMachine changedTaskPhaseMachine = new();
    MachineJournal<JournalTaskContext> journaledMachineJournal = new(changedTaskPhaseMachine, inMemoryJournal, MachineJournalOptions);
    JournalTaskContext journalTaskContext = new();

    ChangedTaskPhaseMachine.DefinitionHash.ShouldNotBe(JournalTaskPhaseMachine.DefinitionHash);
    MachineDefinitionChangedException refusalMachineDefinitionChangedException = await Should.ThrowAsync<MachineDefinitionChangedException>(() => journaledMachineJournal.RestoreAsync(journalTaskContext));

    refusalMachineDefinitionChangedException.MachineName.ShouldBe("task-phase");
    refusalMachineDefinitionChangedException.StoredHash.ShouldBe(JournalTaskPhaseMachine.DefinitionHash);
    refusalMachineDefinitionChangedException.CurrentHash.ShouldBe(ChangedTaskPhaseMachine.DefinitionHash);
    refusalMachineDefinitionChangedException.Message.ShouldContain("Machine 'task-phase' definition changed");
    refusalMachineDefinitionChangedException.Message.ShouldContain(JournalTaskPhaseMachine.DefinitionHash);
    refusalMachineDefinitionChangedException.Message.ShouldContain(ChangedTaskPhaseMachine.DefinitionHash);
    changedTaskPhaseMachine.IsStarted.ShouldBeFalse();
    journalTaskContext.Log.ShouldBeEmpty();
    inMemoryJournal.Entries.Count.ShouldBe(4);
  }

  public static async Task HandEditedConfiguration_Should_BeRefusedAsNotValid()
  {
    InMemoryJournal inMemoryJournal = new();
    await inMemoryJournal.AppendAsync(new JournalEntry
    {
      EventId = 1,
      NodeId = MachineJournalRow.NodeId("task-phase", 0),
      Kind = NodeKind.Compute,
      Result = new MachineStepResult(JournalTaskPhaseMachine.DefinitionHash, null, new MachineConfiguration(["Merged"]), MachineStepOutcome.Started),
    });
    (MachineJournal<JournalTaskContext> journaledMachineJournal, JournalTaskPhaseMachine journalTaskPhaseMachine, JournalTaskContext journalTaskContext) = Attach(inMemoryJournal);

    MachineConfigurationNotValidException refusalMachineConfigurationNotValidException = await Should.ThrowAsync<MachineConfigurationNotValidException>(() => journaledMachineJournal.RestoreAsync(journalTaskContext));

    refusalMachineConfigurationNotValidException.Message.ShouldContain("not valid for machine 'task-phase' definition");
    journalTaskPhaseMachine.IsStarted.ShouldBeFalse();
    journalTaskContext.Log.ShouldBeEmpty();
  }

  public static async Task MixedHashes_Should_BeRefusedAtTheFirstDifferentRow()
  {
    InMemoryJournal inMemoryJournal = new();
    await RunThroughStep3(inMemoryJournal);
    InMemoryJournal mixedInMemoryJournal = new();
    foreach (JournalEntry journalEntry in inMemoryJournal.Entries)
    {
      MachineStepResult machineStepResult = ResultOf(journalEntry);
      await mixedInMemoryJournal.AppendAsync(new JournalEntry
      {
        EventId = journalEntry.EventId,
        NodeId = journalEntry.NodeId,
        Kind = journalEntry.Kind,
        Result = journalEntry.NodeId.EndsWith(":0", StringComparison.Ordinal) ? machineStepResult with { DefinitionHash = ChangedTaskPhaseMachine.DefinitionHash } : machineStepResult,
      });
    }

    (MachineJournal<JournalTaskContext> journaledMachineJournal, JournalTaskPhaseMachine journalTaskPhaseMachine, JournalTaskContext journalTaskContext) = Attach(mixedInMemoryJournal);
    MachineDefinitionChangedException refusalMachineDefinitionChangedException = await Should.ThrowAsync<MachineDefinitionChangedException>(() => journaledMachineJournal.RestoreAsync(journalTaskContext));

    refusalMachineDefinitionChangedException.StepNumber.ShouldBe(0);
    refusalMachineDefinitionChangedException.Message.ShouldContain("at step 0");
    journalTaskPhaseMachine.IsStarted.ShouldBeFalse();
  }

  public static async Task Gap_Should_BeRefused()
  {
    InMemoryJournal inMemoryJournal = new();
    await RunThroughStep3(inMemoryJournal);
    InMemoryJournal gappedInMemoryJournal = new();
    foreach (JournalEntry journalEntry in inMemoryJournal.Entries.Where(static journalEntry => !journalEntry.NodeId.EndsWith(":2", StringComparison.Ordinal)))
    {
      await gappedInMemoryJournal.AppendAsync(journalEntry);
    }

    (MachineJournal<JournalTaskContext> journaledMachineJournal, _, JournalTaskContext journalTaskContext) = Attach(gappedInMemoryJournal);

    (await Should.ThrowAsync<InvalidOperationException>(() => journaledMachineJournal.RestoreAsync(journalTaskContext)))
      .Message.ShouldContain("step 2 is missing");
  }

  public static async Task RowsOutOfEventOrder_Should_BeOrderedByStepNumber()
  {
    InMemoryJournal inMemoryJournal = new();
    await RunThroughStep3(inMemoryJournal);
    InMemoryJournal reorderedInMemoryJournal = new();
    await reorderedInMemoryJournal.AppendAsync(new JournalEntry { NodeId = "other-node", Kind = NodeKind.Compute, Result = null });
    foreach (JournalEntry journalEntry in inMemoryJournal.Entries.Reverse())
    {
      await reorderedInMemoryJournal.AppendAsync(journalEntry);
    }

    (MachineJournal<JournalTaskContext> journaledMachineJournal, JournalTaskPhaseMachine journalTaskPhaseMachine, JournalTaskContext journalTaskContext) = Attach(reorderedInMemoryJournal);
    (await journaledMachineJournal.RestoreAsync(journalTaskContext)).ShouldBeTrue();

    journalTaskPhaseMachine.State.ShouldBe(JournalPhase.InProgress);
    journaledMachineJournal.NextStep.ShouldBe(4);
  }

  public static async Task EmptyJournal_Should_StartThenRestoreOnTheNextProcess()
  {
    InMemoryJournal inMemoryJournal = new();
    (MachineJournal<JournalTaskContext> firstMachineJournal, _, JournalTaskContext firstJournalTaskContext) = Attach(inMemoryJournal);

    (await firstMachineJournal.StartOrRestoreAsync(firstJournalTaskContext)).ShouldBeFalse();
    firstJournalTaskContext.Log.ShouldBe(["entry Backlog"]);

    (MachineJournal<JournalTaskContext> secondMachineJournal, _, JournalTaskContext secondJournalTaskContext) = Attach(inMemoryJournal);
    (await secondMachineJournal.StartOrRestoreAsync(secondJournalTaskContext)).ShouldBeTrue();
    secondJournalTaskContext.Log.ShouldBeEmpty();

    (MachineJournal<JournalTaskContext> thirdMachineJournal, _, JournalTaskContext thirdJournalTaskContext) = Attach(inMemoryJournal);
    await Should.ThrowAsync<InvalidOperationException>(() => thirdMachineJournal.StartAsync(thirdJournalTaskContext));
    thirdJournalTaskContext.Log.ShouldBeEmpty();
  }

  public static async Task FailedStep_Should_NotBeJournaled()
  {
    InMemoryJournal inMemoryJournal = new();
    await RunThroughStep3(inMemoryJournal);
    (MachineJournal<JournalTaskContext> journaledMachineJournal, JournalTaskPhaseMachine journalTaskPhaseMachine, JournalTaskContext journalTaskContext) = Attach(inMemoryJournal);
    await journaledMachineJournal.RestoreAsync(journalTaskContext);
    journalTaskContext.FailEntryOf = "Done";

    await Should.ThrowAsync<InvalidOperationException>(() => journaledMachineJournal.SendAsync(new MoveDone(MergedToDefault: true)));

    inMemoryJournal.Entries.Count.ShouldBe(4);
    journaledMachineJournal.NextStep.ShouldBe(4);
  }

  public static async Task CrashBeforeAppend_Should_RestoreThePreviousStepAndRunTheActionAgain()
  {
    InMemoryJournal inMemoryJournal = new();
    (MachineJournal<JournalTaskContext> journaledMachineJournal, _, JournalTaskContext journalTaskContext) = Attach(inMemoryJournal);
    await journaledMachineJournal.StartAsync(journalTaskContext);
    await journaledMachineJournal.SendAsync(new MoveToDo());
    await journaledMachineJournal.SendAsync(new Claim());
    JournalTaskPhaseMachine crashedJournalTaskPhaseMachine = new();
    crashedJournalTaskPhaseMachine.Restore(JournalPhase.Claimed, journalTaskContext);
    crashedJournalTaskPhaseMachine.Send(new MoveInProgress());
    journalTaskContext.Log[^1].ShouldBe("WriteInProgressColumn");

    (MachineJournal<JournalTaskContext> resumedMachineJournal, JournalTaskPhaseMachine journalTaskPhaseMachine, JournalTaskContext resumedJournalTaskContext) = Attach(inMemoryJournal);
    await resumedMachineJournal.RestoreAsync(resumedJournalTaskContext);
    journalTaskPhaseMachine.State.ShouldBe(JournalPhase.Claimed);
    await resumedMachineJournal.SendAsync(new MoveInProgress());

    resumedJournalTaskContext.Log.ShouldBe(["exit Claimed", "entry InProgress", "WriteInProgressColumn"]);
    inMemoryJournal.Entries[^1].NodeId.ShouldBe("machine:task-phase:step:3");
  }

  public static async Task DerivedStateAhead_Should_ReconcileWithAJournaledSignal()
  {
    InMemoryJournal inMemoryJournal = new();
    await RunThroughStep3(inMemoryJournal);
    bool boardSaysMerged = true;
    (MachineJournal<JournalTaskContext> journaledMachineJournal, JournalTaskPhaseMachine journalTaskPhaseMachine, JournalTaskContext journalTaskContext) = Attach(inMemoryJournal);
    await journaledMachineJournal.RestoreAsync(journalTaskContext);

    journalTaskPhaseMachine.State.ShouldBe(JournalPhase.InProgress);
    if (boardSaysMerged && journalTaskPhaseMachine.State == JournalPhase.InProgress)
    {
      await journaledMachineJournal.SendAsync(new MoveDone(MergedToDefault: true));
    }

    journalTaskPhaseMachine.State.ShouldBe(JournalPhase.Done);
    ResultOf(inMemoryJournal.Entries[^1]).SignalRecord!.TypeName.ShouldBe("RamaniJournalExamples.MoveDone");
    inMemoryJournal.Entries[^1].NodeId.ShouldBe("machine:task-phase:step:4");
  }

  public static async Task FailedAppend_Should_KeepTheStepForTheNextFlush()
  {
    FailingJournal failingJournal = new();
    (MachineJournal<JournalTaskContext> journaledMachineJournal, JournalTaskPhaseMachine journalTaskPhaseMachine, JournalTaskContext journalTaskContext) = Attach(failingJournal);
    await journaledMachineJournal.StartAsync(journalTaskContext);
    failingJournal.FailNext = 1;

    await Should.ThrowAsync<IOException>(() => journaledMachineJournal.SendAsync(new MoveToDo()));

    journalTaskPhaseMachine.State.ShouldBe(JournalPhase.ToDo);
    failingJournal.Entries.Count.ShouldBe(1);
    journaledMachineJournal.NextStep.ShouldBe(1);
    journaledMachineJournal.PendingStepCount.ShouldBe(1);

    await journaledMachineJournal.SendAsync(new Claim());

    failingJournal.Entries.Select(journalEntry => journalEntry.NodeId).ShouldBe(
      ["machine:task-phase:step:0", "machine:task-phase:step:1", "machine:task-phase:step:2"]);
    ResultOf(failingJournal.Entries[1]).SignalRecord!.TypeName.ShouldBe("RamaniJournalExamples.MoveToDo");
    ResultOf(failingJournal.Entries[2]).SignalRecord!.TypeName.ShouldBe("RamaniJournalExamples.Claim");
    journaledMachineJournal.NextStep.ShouldBe(3);
    journaledMachineJournal.PendingStepCount.ShouldBe(0);

    (MachineJournal<JournalTaskContext> resumedMachineJournal, JournalTaskPhaseMachine restoredJournalTaskPhaseMachine, JournalTaskContext resumedJournalTaskContext) = Attach(failingJournal);
    (await resumedMachineJournal.RestoreAsync(resumedJournalTaskContext)).ShouldBeTrue();
    restoredJournalTaskPhaseMachine.State.ShouldBe(JournalPhase.Claimed);
    resumedMachineJournal.NextStep.ShouldBe(3);
  }

  public static async Task CancelledAppend_Should_BeRetriedByFlushAsync()
  {
    InMemoryJournal inMemoryJournal = new();
    (MachineJournal<JournalTaskContext> journaledMachineJournal, _, JournalTaskContext journalTaskContext) = Attach(inMemoryJournal);
    await journaledMachineJournal.StartAsync(journalTaskContext);
    using CancellationTokenSource cancelledCancellationTokenSource = new();
    await cancelledCancellationTokenSource.CancelAsync();

    await Should.ThrowAsync<OperationCanceledException>(() => journaledMachineJournal.SendAsync(new MoveToDo(), cancelledCancellationTokenSource.Token));

    inMemoryJournal.Entries.Count.ShouldBe(1);
    journaledMachineJournal.PendingStepCount.ShouldBe(1);

    await journaledMachineJournal.FlushAsync();

    inMemoryJournal.Entries.Count.ShouldBe(2);
    inMemoryJournal.Entries[^1].NodeId.ShouldBe("machine:task-phase:step:1");
    journaledMachineJournal.NextStep.ShouldBe(2);
    journaledMachineJournal.PendingStepCount.ShouldBe(0);
    MachineJournalRow.Read(inMemoryJournal, "task-phase").Count.ShouldBe(2);
  }

  public static async Task FailedStartedRow_Should_BeWrittenByTheNextFlush()
  {
    FailingJournal failingJournal = new() { FailNext = 1 };
    (MachineJournal<JournalTaskContext> journaledMachineJournal, _, JournalTaskContext journalTaskContext) = Attach(failingJournal);

    await Should.ThrowAsync<IOException>(() => journaledMachineJournal.StartAsync(journalTaskContext));
    failingJournal.Entries.Count.ShouldBe(0);

    await journaledMachineJournal.SendAsync(new MoveToDo());

    failingJournal.Entries.Select(journalEntry => journalEntry.NodeId).ShouldBe(["machine:task-phase:step:0", "machine:task-phase:step:1"]);
    ResultOf(failingJournal.Entries[0]).SignalRecord.ShouldBeNull();
    failingJournal.Attempts.ShouldBe(3);
  }

  public static async Task NestPath_Should_SeparateTwoMachinesWithTheSameName()
  {
    InMemoryJournal inMemoryJournal = new();
    (MachineJournal<JournalTaskContext> rootMachineJournal, _, JournalTaskContext rootJournalTaskContext) = Attach(inMemoryJournal);
    (MachineJournal<JournalTaskContext> childMachineJournal, _, JournalTaskContext childJournalTaskContext) = Attach(
      inMemoryJournal,
      new MachineJournalOptions { NestPath = "child" });

    await rootMachineJournal.StartAsync(rootJournalTaskContext);
    await childMachineJournal.StartAsync(childJournalTaskContext);
    await childMachineJournal.SendAsync(new MoveToDo());

    MachineJournalRow.Read(inMemoryJournal, "task-phase").Count.ShouldBe(1);
    MachineJournalRow.Read(inMemoryJournal, "task-phase", "child").Count.ShouldBe(2);
  }

  public static async Task Attach_Should_RefuseAStartedMachineOrASecondObserver()
  {
    JournalTaskPhaseMachine startedJournalTaskPhaseMachine = new();
    startedJournalTaskPhaseMachine.Start(new JournalTaskContext());
    Should.Throw<InvalidOperationException>(() => new MachineJournal<JournalTaskContext>(startedJournalTaskPhaseMachine, new InMemoryJournal()));

    JournalTaskPhaseMachine observedJournalTaskPhaseMachine = new();
    _ = new MachineJournal<JournalTaskContext>(observedJournalTaskPhaseMachine, new InMemoryJournal());
    Should.Throw<InvalidOperationException>(() => new MachineJournal<JournalTaskContext>(observedJournalTaskPhaseMachine, new InMemoryJournal()));
    await Task.CompletedTask;
  }
}
