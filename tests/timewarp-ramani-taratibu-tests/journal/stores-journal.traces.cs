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

  private static readonly MachineConfiguration ClaimedWithWorktree = new(["Task", "ToDo", "Claimed", "WorktreeOnly"]);

  private static (MachineJournal<JournalStoreContext> Journal, JournalStoresMachine Machine) Attach(IJournal journal)
  {
    JournalStoresMachine machine = new();
    return (new MachineJournal<JournalStoreContext>(machine, journal), machine);
  }

  private static async Task ClaimAndCut(IJournal journal)
  {
    (MachineJournal<JournalStoreContext> journaled, JournalStoresMachine machine) = Attach(journal);
    JournalStoreContext context = new();
    await journaled.StartAsync(context);
    machine.Configuration.ShouldBe(new MachineConfiguration(["Task", "ToDo", "Unclaimed", "NoWorktree"]));
    await journaled.SendAsync(new StoreClaim());
    await journaled.SendAsync(new StoreCut());
    machine.Configuration.ShouldBe(ClaimedWithWorktree);
    context.Log.ShouldBe(["enter ToDo", "enter Unclaimed", "enter NoWorktree", "enter Claimed", "enter WorktreeOnly"]);
  }

  private static async Task ContinueOnTheBoard(IJournal journal)
  {
    (MachineJournal<JournalStoreContext> journaled, JournalStoresMachine machine) = Attach(journal);
    JournalStoreContext context = new();
    (await journaled.RestoreAsync(context)).ShouldBeTrue();
    machine.Configuration.ShouldBe(ClaimedWithWorktree);
    context.Log.ShouldBeEmpty();

    await journaled.SendAsync(new StoreMove("in-progress"));

    context.Log.ShouldBe(["enter InProgress"]);
    machine.Configuration.ShouldBe(new MachineConfiguration(["Task", "InProgress", "Claimed", "WorktreeOnly"]));
  }

  public static async Task InMemoryJournal_Should_RestoreEveryRegionAndContinue()
  {
    InMemoryJournal journal = new();
    await ClaimAndCut(journal);

    MachineJournalRow last = MachineJournalRow.Read(journal, "stores")[^1];
    last.Result.ActiveConfiguration.ShouldBe(ClaimedWithWorktree);
    await ContinueOnTheBoard(journal);
  }

  public static async Task FileJournal_Should_RoundTripEveryRegionAcrossARestart()
  {
    string directory = Path.Combine(Path.GetTempPath(), "ramani-journal-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);
    string path = Path.Combine(directory, "machine.journal.json");
    try
    {
      await ClaimAndCut(new MachineFileJournal(path));

      MachineFileJournal reopened = new(path);
      JsonElement configuration = reopened.Entries[^1].Result.ShouldBeOfType<JsonElement>().GetProperty("activeConfiguration");
      configuration.GetProperty("activeStates").EnumerateArray().Select(static name => name.GetString()).ShouldBe(["Task", "ToDo", "Claimed", "WorktreeOnly"]);
      await ContinueOnTheBoard(reopened);
    }
    finally
    {
      Directory.Delete(directory, recursive: true);
    }
  }
}
