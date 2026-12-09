#region Purpose
// 060-010 with 060-005: the journaled configuration holds every region's state. The machine claims and
// cuts a worktree, the process ends, a new process restores from the journal (in memory and from a file)
// and the board region moves on, without entering any restored state again.
#endregion
#region Design
// Rows carry MachineConfiguration, whose ActiveStates list the orthogonal state and then one state per
// region in declaration order, so the JSON contract is unchanged (`activeStates`, `history`): an orthogonal
// configuration is a longer list, not a new shape.
#endregion

using RamaniJournalExamples;

namespace RamaniJournalTests;

[TestTag("Journal")]
public class StoresJournal_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<StoresJournal_Given_>();

  private static readonly MachineConfiguration ClaimedWithWorktreeMachineConfiguration = new(["Task", "ToDo", "Claimed", "WorktreeOnly"]);

  private static (MachineJournal<JournalStoreContext> Journal, JournalStoresMachine Machine) Attach(IJournal journal)
  {
    JournalStoresMachine journalStoresMachine = new();
    return (new MachineJournal<JournalStoreContext>(journalStoresMachine, journal), journalStoresMachine);
  }

  private static async Task ClaimAndCut(IJournal journal)
  {
    (MachineJournal<JournalStoreContext> journaledMachineJournal, JournalStoresMachine journalStoresMachine) = Attach(journal);
    JournalStoreContext journalStoreContext = new();
    await journaledMachineJournal.StartAsync(journalStoreContext);
    journalStoresMachine.MachineConfiguration.ShouldBe(new MachineConfiguration(["Task", "ToDo", "Unclaimed", "NoWorktree"]));
    await journaledMachineJournal.SendAsync(new StoreClaim());
    await journaledMachineJournal.SendAsync(new StoreCut());
    journalStoresMachine.MachineConfiguration.ShouldBe(ClaimedWithWorktreeMachineConfiguration);
    journalStoreContext.Log.ShouldBe(["enter ToDo", "enter Unclaimed", "enter NoWorktree", "enter Claimed", "enter WorktreeOnly"]);
  }

  private static async Task ContinueOnTheBoard(IJournal journal)
  {
    (MachineJournal<JournalStoreContext> journaledMachineJournal, JournalStoresMachine journalStoresMachine) = Attach(journal);
    JournalStoreContext journalStoreContext = new();
    (await journaledMachineJournal.RestoreAsync(journalStoreContext)).ShouldBeTrue();
    journalStoresMachine.MachineConfiguration.ShouldBe(ClaimedWithWorktreeMachineConfiguration);
    journalStoreContext.Log.ShouldBeEmpty();

    await journaledMachineJournal.SendAsync(new StoreMove("in-progress"));

    journalStoreContext.Log.ShouldBe(["enter InProgress"]);
    journalStoresMachine.MachineConfiguration.ShouldBe(new MachineConfiguration(["Task", "InProgress", "Claimed", "WorktreeOnly"]));
  }

  public static async Task InMemoryJournal_Should_RestoreEveryRegionAndContinue()
  {
    InMemoryJournal inMemoryJournal = new();
    await ClaimAndCut(inMemoryJournal);

    MachineJournalRow lastMachineJournalRow = MachineJournalRow.Read(inMemoryJournal, "stores")[^1];
    lastMachineJournalRow.MachineStepResult.ActiveMachineConfiguration.ShouldBe(ClaimedWithWorktreeMachineConfiguration);
    await ContinueOnTheBoard(inMemoryJournal);
  }

  public static async Task FileJournal_Should_RoundTripEveryRegionAcrossARestart()
  {
    string directory = Path.Combine(Path.GetTempPath(), "ramani-journal-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);
    string path = Path.Combine(directory, "machine.journal.json");
    try
    {
      await ClaimAndCut(new MachineFileJournal(path));

      MachineFileJournal reopenedMachineFileJournal = new(path);
      JsonElement configuration = reopenedMachineFileJournal.Entries[^1].Result.ShouldBeOfType<JsonElement>().GetProperty("activeConfiguration");
      configuration.GetProperty("activeStates").EnumerateArray().Select(static name => name.GetString()).ShouldBe(["Task", "ToDo", "Claimed", "WorktreeOnly"]);
      await ContinueOnTheBoard(reopenedMachineFileJournal);
    }
    finally
    {
      Directory.Delete(directory, recursive: true);
    }
  }
}
