#region Purpose
// 060-006 with 060-005: history slots are part of the journaled configuration. The review loop parks
// after Stop, the process ends, a new process restores from the journal (in memory and from a file)
// and Resume lands in Classify by deep history, without relaunching the review.
#endregion
#region Design
// Rows carry MachineConfiguration, so the history slot is in every row written after Reviewing was
// exited, in the JSON contract as `history: [{ state, configuration }]`. A row written before
// 060-006 has no `history` member and reads back with an empty History.
//
// ParkAfterStop:
// Start, the review asks for a fix but no pass is left: ParkedExhausted (example.md T2 step 7).
//
// RowWithoutHistory_Should_ReadBackWithEmptyHistory:
// A row written before then (no `history` member) still reads, with an empty History.
#endregion

using RamaniJournalExamples;

namespace RamaniJournalTests;

[TestTag("Journal")]
public class ReviewLoopJournal_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ReviewLoopJournal_Given_>();

  private static readonly MachineHistorySlot ClassifyMachineHistorySlot = new("Reviewing", ["ReviewRound", "Classify"]);

  private static (MachineJournal<JournalReviewContext> Journal, JournalReviewLoopMachine Machine, JournalReviewContext Context) Attach(IJournal journal)
  {
    JournalReviewLoopMachine journalReviewLoopMachine = new();
    return (new MachineJournal<JournalReviewContext>(journalReviewLoopMachine, journal), journalReviewLoopMachine, new JournalReviewContext());
  }

  private static async Task ParkAfterStop(IJournal journal)
  {
    (MachineJournal<JournalReviewContext> journaledMachineJournal, JournalReviewLoopMachine journalReviewLoopMachine, _) = Attach(journal);
    await journaledMachineJournal.StartAsync(new JournalReviewContext());
    await journaledMachineJournal.SendAsync(new ReviewReturned());
    await journaledMachineJournal.SendAsync(new ReviewEvaluate(FixPassLeft: false));
    journalReviewLoopMachine.MachineConfiguration.ShouldBe(new MachineConfiguration(["ParkedExhausted"], [ClassifyMachineHistorySlot]));
  }

  private static async Task ResumeInClassify(IJournal journal)
  {
    (MachineJournal<JournalReviewContext> journaledMachineJournal, JournalReviewLoopMachine journalReviewLoopMachine, JournalReviewContext journalReviewContext) = Attach(journal);
    (await journaledMachineJournal.RestoreAsync(journalReviewContext)).ShouldBeTrue();
    journalReviewLoopMachine.MachineConfiguration.ShouldBe(new MachineConfiguration(["ParkedExhausted"], [ClassifyMachineHistorySlot]));
    journalReviewContext.Log.ShouldBeEmpty();

    await journaledMachineJournal.SendAsync(new ReviewResume());

    journalReviewLoopMachine.MachineConfiguration.ActiveStates.ShouldBe(["Reviewing", "ReviewRound", "Classify"]);
    journalReviewContext.Log.ShouldBe(["entry Reviewing", "entry ReviewRound", "entry Classify"]);
    await journaledMachineJournal.SendAsync(new ReviewEvaluate(FixPassLeft: true));
    journalReviewContext.Log[^1].ShouldBe("oracle implement-fix");
  }

  public static async Task InMemoryJournal_Should_RestoreTheHistorySlotAndResumeInClassify()
  {
    InMemoryJournal inMemoryJournal = new();
    await ParkAfterStop(inMemoryJournal);

    MachineJournalRow lastMachineJournalRow = MachineJournalRow.Read(inMemoryJournal, "review-loop")[^1];
    lastMachineJournalRow.MachineStepResult.ActiveMachineConfiguration.History.ShouldBe([ClassifyMachineHistorySlot]);
    await ResumeInClassify(inMemoryJournal);
  }

  public static async Task FileJournal_Should_RoundTripTheHistorySlotAcrossARestart()
  {
    string directory = Path.Combine(Path.GetTempPath(), "ramani-journal-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);
    string path = Path.Combine(directory, "machine.journal.json");
    try
    {
      await ParkAfterStop(new MachineFileJournal(path));

      MachineFileJournal reopenedMachineFileJournal = new(path);
      JsonElement configuration = reopenedMachineFileJournal.Entries[^1].Result.ShouldBeOfType<JsonElement>().GetProperty("activeConfiguration");
      JsonElement slot = configuration.GetProperty("history").EnumerateArray().ShouldHaveSingleItem();
      slot.GetProperty("state").GetString().ShouldBe("Reviewing");
      slot.GetProperty("configuration").EnumerateArray().Select(static name => name.GetString()).ShouldBe(["ReviewRound", "Classify"]);
      await ResumeInClassify(reopenedMachineFileJournal);
    }
    finally
    {
      Directory.Delete(directory, recursive: true);
    }
  }

  public static async Task RowWithoutHistory_Should_ReadBackWithEmptyHistory()
  {
    const string Row = """{"definitionHash":"abc","activeConfiguration":{"activeStates":["A"]},"outcome":"Taken"}""";

    MachineStepResult machineStepResult = JsonSerializer.Deserialize(Row, MachineJournalJsonContext.Default.MachineStepResult).ShouldNotBeNull();

    machineStepResult.ActiveMachineConfiguration.ShouldBe(new MachineConfiguration(["A"]));
    machineStepResult.ActiveMachineConfiguration.History.ShouldBeEmpty();
    await Task.CompletedTask;
  }
}
