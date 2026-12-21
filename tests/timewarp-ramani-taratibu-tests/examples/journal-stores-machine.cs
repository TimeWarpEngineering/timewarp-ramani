#region Purpose
// The 060-010 journal example: a compact three-region machine (board, claim, worktree) journaled through
// MachineJournal, so a configuration with every region's state goes through a journal row and back.
#endregion
#region Design
// A compact form of tests/timewarp-ramani-tests/examples/task-stores-machine.cs: one orthogonal state, three
// regions of two states each, a signal per region. Entry behaviors log, so a restore that entered a state
// again would show in the log.
#endregion

namespace RamaniJournalExamples;

public enum JournalStore
{
  Task,
  ToDo,
  InProgress,
  Unclaimed,
  Claimed,
  NoWorktree,
  WorktreeOnly,
}

public sealed record StoreMove(string To) : ISignal;

public sealed record StoreClaim : ISignal;

public sealed record StoreCut : ISignal;

public sealed class JournalStoreContext
{
  public List<string> Log { get; } = [];
}

public sealed partial class JournalStoresMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<JournalStore, JournalStoreContext>("stores")
      .Initial(JournalStore.Task)
      .State(JournalStore.Task, taskStateBuilder => taskStateBuilder
        .Region("board", boardRegionBuilder => boardRegionBuilder
          .Initial(JournalStore.ToDo)
          .State(JournalStore.ToDo, stateBuilder => stateBuilder
            .Entry(static journalStoreContext => journalStoreContext.Log.Add("enter ToDo"))
            .On<StoreMove>().GoTo(JournalStore.InProgress).Done())
          .State(JournalStore.InProgress, stateBuilder => stateBuilder
            .Entry(static journalStoreContext => journalStoreContext.Log.Add("enter InProgress"))
            .On<StoreMove>().GoTo(JournalStore.ToDo).Done()))
        .Region("claim", claimRegionBuilder => claimRegionBuilder
          .Initial(JournalStore.Unclaimed)
          .State(JournalStore.Unclaimed, stateBuilder => stateBuilder
            .Entry(static journalStoreContext => journalStoreContext.Log.Add("enter Unclaimed"))
            .On<StoreClaim>().GoTo(JournalStore.Claimed).Done())
          .State(JournalStore.Claimed, stateBuilder => stateBuilder
            .Entry(static journalStoreContext => journalStoreContext.Log.Add("enter Claimed"))
            .On<StoreClaim>().GoTo(JournalStore.Unclaimed).Done()))
        .Region("worktree", worktreeRegionBuilder => worktreeRegionBuilder
          .Initial(JournalStore.NoWorktree)
          .State(JournalStore.NoWorktree, stateBuilder => stateBuilder
            .Entry(static journalStoreContext => journalStoreContext.Log.Add("enter NoWorktree"))
            .On<StoreCut>().GoTo(JournalStore.WorktreeOnly).Done())
          .State(JournalStore.WorktreeOnly, stateBuilder => stateBuilder
            .Entry(static journalStoreContext => journalStoreContext.Log.Add("enter WorktreeOnly"))
            .On<StoreCut>().GoTo(JournalStore.NoWorktree).Done())))
      .Build();
}
