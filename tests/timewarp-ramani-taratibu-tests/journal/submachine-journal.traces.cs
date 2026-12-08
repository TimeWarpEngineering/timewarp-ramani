#region Purpose
// 060-009 with 060-005: the submachine's configuration is part of the journaled configuration. The set
// walks child 1 into Reviewing, the process ends, a new process restores from the journal (in memory and
// from a file) and the child continues in Reviewing, without entering it again.
#endregion
#region Design
// Rows carry MachineConfiguration, so the submachine slot is in every row written while Walking is
// active, in the JSON contract as `submachines: [{ state, configuration: { activeStates, history } }]`.
// A configuration with no active submachine has no `submachines` member, so rows of machines without
// submachines serialize, and hash, exactly as before then.
//
// ConfigurationWithoutASubmachine_Should_SerializeWithoutTheMember:
// A configuration without an active submachine has no `submachines` member, as before then.
#endregion

using RamaniJournalExamples;

namespace RamaniJournalTests;

[TestTag("Journal")]
public class SubmachineJournal_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<SubmachineJournal_Given_>();

  private static readonly MachineConfiguration WalkingInReviewingMachineConfiguration =
    new(["Walking"], submachines: [new MachineSubmachineSlot("Walking", new MachineConfiguration(["Reviewing"]))]);

  private static (MachineJournal<JournalSetContext> Journal, JournalSetMachine Machine) Attach(IJournal journal)
  {
    JournalSetMachine journalSetMachine = new();
    return (new MachineJournal<JournalSetContext>(journalSetMachine, journal), journalSetMachine);
  }

  private static async Task WalkIntoReviewing(IJournal journal)
  {
    (MachineJournal<JournalSetContext> journaledMachineJournal, JournalSetMachine journalSetMachine) = Attach(journal);
    JournalSetContext journalSetContext = new();
    await journaledMachineJournal.StartAsync(journalSetContext);
    await journaledMachineJournal.SendAsync(new ChildAnswer(IsDone: true));
    journalSetMachine.MachineConfiguration.ShouldBe(WalkingInReviewingMachineConfiguration);
    journalSetContext.Log.ShouldBe(["implement 1", "review 1"]);
  }

  private static async Task ContinueInReviewing(IJournal journal)
  {
    (MachineJournal<JournalSetContext> journaledMachineJournal, JournalSetMachine journalSetMachine) = Attach(journal);
    JournalSetContext journalSetContext = new() { Child = 1 };
    (await journaledMachineJournal.RestoreAsync(journalSetContext)).ShouldBeTrue();
    journalSetMachine.MachineConfiguration.ShouldBe(WalkingInReviewingMachineConfiguration);
    journalSetContext.Log.ShouldBeEmpty();

    await journaledMachineJournal.SendAsync(new ChildAnswer(IsDone: true));

    journalSetContext.Log.ShouldBe(["implement 2"]);
    journalSetMachine.MachineConfiguration.ShouldBe(new MachineConfiguration(["Walking"], submachines: [new MachineSubmachineSlot("Walking", new MachineConfiguration(["Implementing"]))]));
  }

  public static async Task InMemoryJournal_Should_RestoreTheSubmachineAndContinue()
  {
    InMemoryJournal inMemoryJournal = new();
    await WalkIntoReviewing(inMemoryJournal);

    MachineJournalRow lastMachineJournalRow = MachineJournalRow.Read(inMemoryJournal, "set")[^1];
    lastMachineJournalRow.MachineStepResult.ActiveMachineConfiguration.ShouldBe(WalkingInReviewingMachineConfiguration);
    await ContinueInReviewing(inMemoryJournal);
  }

  public static async Task FileJournal_Should_RoundTripTheSubmachineSlotAcrossARestart()
  {
    string directory = Path.Combine(Path.GetTempPath(), "ramani-journal-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);
    string path = Path.Combine(directory, "machine.journal.json");
    try
    {
      await WalkIntoReviewing(new MachineFileJournal(path));

      MachineFileJournal reopenedMachineFileJournal = new(path);
      JsonElement configuration = reopenedMachineFileJournal.Entries[^1].Result.ShouldBeOfType<JsonElement>().GetProperty("activeConfiguration");
      JsonElement slot = configuration.GetProperty("submachines").EnumerateArray().ShouldHaveSingleItem();
      slot.GetProperty("state").GetString().ShouldBe("Walking");
      slot.GetProperty("configuration").GetProperty("activeStates").EnumerateArray().Select(static name => name.GetString()).ShouldBe(["Reviewing"]);
      await ContinueInReviewing(reopenedMachineFileJournal);
    }
    finally
    {
      Directory.Delete(directory, recursive: true);
    }
  }

  public static async Task ConfigurationWithoutASubmachine_Should_SerializeWithoutTheMember()
  {
    MachineStepResult machineStepResult = new("abc", SignalRecord: null, new MachineConfiguration(["Summarizing"]), MachineStepOutcome.Started);

    string json = JsonSerializer.Serialize(machineStepResult, MachineJournalJsonContext.Default.MachineStepResult);

    json.ShouldBe("""{"definitionHash":"abc","activeConfiguration":{"activeStates":["Summarizing"],"history":[]},"outcome":"Started"}""");
    JsonSerializer.Deserialize(json, MachineJournalJsonContext.Default.MachineStepResult).ShouldNotBeNull()
      .ActiveMachineConfiguration.Submachines.ShouldBeNull();
    await Task.CompletedTask;
  }
}
