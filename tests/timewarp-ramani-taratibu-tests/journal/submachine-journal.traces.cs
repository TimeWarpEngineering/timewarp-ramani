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

  private static readonly MachineConfiguration WalkingInReviewing =
    new(["Walking"], submachines: [new MachineSubmachineSlot("Walking", new MachineConfiguration(["Reviewing"]))]);

  private static (MachineJournal<JournalSetContext> Journal, JournalSetMachine Machine) Attach(IJournal journal)
  {
    JournalSetMachine machine = new();
    return (new MachineJournal<JournalSetContext>(machine, journal), machine);
  }

  private static async Task WalkIntoReviewing(IJournal journal)
  {
    (MachineJournal<JournalSetContext> journaled, JournalSetMachine machine) = Attach(journal);
    JournalSetContext context = new();
    await journaled.StartAsync(context);
    await journaled.SendAsync(new ChildAnswer(IsDone: true));
    machine.Configuration.ShouldBe(WalkingInReviewing);
    context.Log.ShouldBe(["implement 1", "review 1"]);
  }

  private static async Task ContinueInReviewing(IJournal journal)
  {
    (MachineJournal<JournalSetContext> journaled, JournalSetMachine machine) = Attach(journal);
    JournalSetContext context = new() { Child = 1 };
    (await journaled.RestoreAsync(context)).ShouldBeTrue();
    machine.Configuration.ShouldBe(WalkingInReviewing);
    context.Log.ShouldBeEmpty();

    await journaled.SendAsync(new ChildAnswer(IsDone: true));

    context.Log.ShouldBe(["implement 2"]);
    machine.Configuration.ShouldBe(new MachineConfiguration(["Walking"], submachines: [new MachineSubmachineSlot("Walking", new MachineConfiguration(["Implementing"]))]));
  }

  public static async Task InMemoryJournal_Should_RestoreTheSubmachineAndContinue()
  {
    InMemoryJournal journal = new();
    await WalkIntoReviewing(journal);

    MachineJournalRow last = MachineJournalRow.Read(journal, "set")[^1];
    last.Result.ActiveConfiguration.ShouldBe(WalkingInReviewing);
    await ContinueInReviewing(journal);
  }

  public static async Task FileJournal_Should_RoundTripTheSubmachineSlotAcrossARestart()
  {
    string directory = Path.Combine(Path.GetTempPath(), "ramani-journal-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);
    string path = Path.Combine(directory, "machine.journal.json");
    try
    {
      await WalkIntoReviewing(new MachineFileJournal(path));

      MachineFileJournal reopened = new(path);
      JsonElement configuration = reopened.Entries[^1].Result.ShouldBeOfType<JsonElement>().GetProperty("activeConfiguration");
      JsonElement slot = configuration.GetProperty("submachines").EnumerateArray().ShouldHaveSingleItem();
      slot.GetProperty("state").GetString().ShouldBe("Walking");
      slot.GetProperty("configuration").GetProperty("activeStates").EnumerateArray().Select(static name => name.GetString()).ShouldBe(["Reviewing"]);
      await ContinueInReviewing(reopened);
    }
    finally
    {
      Directory.Delete(directory, recursive: true);
    }
  }

  public static async Task ConfigurationWithoutASubmachine_Should_SerializeWithoutTheMember()
  {
    MachineStepResult result = new("abc", Signal: null, new MachineConfiguration(["Summarizing"]), MachineStepOutcome.Started);

    string json = JsonSerializer.Serialize(result, MachineJournalJsonContext.Default.MachineStepResult);

    json.ShouldBe("""{"definitionHash":"abc","activeConfiguration":{"activeStates":["Summarizing"],"history":[]},"outcome":"Started"}""");
    JsonSerializer.Deserialize(json, MachineJournalJsonContext.Default.MachineStepResult).ShouldNotBeNull()
      .ActiveConfiguration.Submachines.ShouldBeNull();
    await Task.CompletedTask;
  }
}
