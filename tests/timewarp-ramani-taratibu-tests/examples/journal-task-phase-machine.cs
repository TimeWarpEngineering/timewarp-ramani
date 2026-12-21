#region Purpose
// The 060-005 validation machine from example.md: the 060-002 task-phase machine plus the guarded
// `InProgress + MoveDone -> Done` row from then, modelled locally (no ganda reference).
#endregion
#region Design
// Every state logs its entry and exit to JournalTaskContext.Log, so a test sees exactly which
// behaviors ran ("Actions run" column of example.md) and that restore runs none. InProgress's entry
// also logs WriteInProgressColumn and Collected's ReleaseClaimAndRemoveWorktree, the example's named
// external effects. FailEntryOf makes one state's entry throw, to show a failed step gets no row.
//
// ChangedTaskPhaseMachine has the same name and states, but MoveDone is allowed from InProgress
// without the merge proof (example.md "Changed definition", case 1), so its definition hash differs.
//
// MoveDone carries the guard fact (MergedToDefault) in its payload, as 060-004 decided and example.md
// proposes. JournalSignalJsonContext is the host's source-generated contract for signal payloads.
#endregion

namespace RamaniJournalExamples;

public enum JournalPhase
{
  Backlog,
  ToDo,
  Claimed,
  InProgress,
  Done,
  Collected,
  Archived,
}

public sealed record MoveToDo : ISignal;

public sealed record Claim : ISignal;

public sealed record MoveInProgress : ISignal;

public sealed record MoveDone(bool MergedToDefault) : ISignal;

public sealed record Collect : ISignal;

public sealed record Archive : ISignal;

public sealed class JournalTaskContext
{
  public List<string> Log { get; } = [];

  public string? FailEntryOf { get; set; }

  public void Enter(string state)
  {
    if (state == FailEntryOf)
    {
      throw new InvalidOperationException($"entry {state} failed");
    }

    Log.Add($"entry {state}");
  }

  public void Exit(string state) => Log.Add($"exit {state}");

  public void WriteInProgressColumn() => Log.Add("WriteInProgressColumn");

  public void ReleaseClaimAndRemoveWorktree() => Log.Add("ReleaseClaimAndRemoveWorktree");
}

[JsonSerializable(typeof(MoveToDo))]
[JsonSerializable(typeof(Claim))]
[JsonSerializable(typeof(MoveInProgress))]
[JsonSerializable(typeof(MoveDone))]
[JsonSerializable(typeof(Collect))]
[JsonSerializable(typeof(Archive))]
public sealed partial class JournalSignalJsonContext : JsonSerializerContext
{
}

public sealed partial class JournalTaskPhaseMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<JournalPhase, JournalTaskContext>("task-phase")
      .Initial(JournalPhase.Backlog)
      .State(JournalPhase.Backlog)
        .Entry(static journalTaskContext => journalTaskContext.Enter("Backlog"))
        .Exit(static journalTaskContext => journalTaskContext.Exit("Backlog"))
        .On<MoveToDo>().GoTo(JournalPhase.ToDo).Done()
        .On<Archive>().GoTo(JournalPhase.Archived).Done()
        .Done()
      .State(JournalPhase.ToDo)
        .Entry(static journalTaskContext => journalTaskContext.Enter("ToDo"))
        .Exit(static journalTaskContext => journalTaskContext.Exit("ToDo"))
        .On<Claim>().GoTo(JournalPhase.Claimed).Done()
        .On<Archive>().GoTo(JournalPhase.Archived).Done()
        .Done()
      .State(JournalPhase.Claimed)
        .Entry(static journalTaskContext => journalTaskContext.Enter("Claimed"))
        .Exit(static journalTaskContext => journalTaskContext.Exit("Claimed"))
        .On<MoveInProgress>().GoTo(JournalPhase.InProgress).Done()
        .On<Archive>().GoTo(JournalPhase.Archived).Done()
        .Done()
      .State(JournalPhase.InProgress)
        .Entry(static journalTaskContext =>
        {
          journalTaskContext.Enter("InProgress");
          journalTaskContext.WriteInProgressColumn();
        })
        .Exit(static journalTaskContext => journalTaskContext.Exit("InProgress"))
        .On<MoveDone>().When(static (_, moveDone) => moveDone.MergedToDefault).GoTo(JournalPhase.Done).Done()
        .On<Archive>().GoTo(JournalPhase.Archived).Done()
        .Done()
      .State(JournalPhase.Done)
        .Entry(static journalTaskContext => journalTaskContext.Enter("Done"))
        .Exit(static journalTaskContext => journalTaskContext.Exit("Done"))
        .On<Collect>().GoTo(JournalPhase.Collected).Done()
        .Done()
      .State(JournalPhase.Collected)
        .Entry(static journalTaskContext =>
        {
          journalTaskContext.Enter("Collected");
          journalTaskContext.ReleaseClaimAndRemoveWorktree();
        })
        .Exit(static journalTaskContext => journalTaskContext.Exit("Collected"))
        .On<Archive>().GoTo(JournalPhase.Archived).Done()
        .Done()
      .Final(JournalPhase.Archived)
      .Build();
}

public sealed partial class ChangedTaskPhaseMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<JournalPhase, JournalTaskContext>("task-phase")
      .Initial(JournalPhase.Backlog)
      .State(JournalPhase.Backlog)
        .Entry(static journalTaskContext => journalTaskContext.Enter("Backlog"))
        .Exit(static journalTaskContext => journalTaskContext.Exit("Backlog"))
        .On<MoveToDo>().GoTo(JournalPhase.ToDo).Done()
        .On<Archive>().GoTo(JournalPhase.Archived).Done()
        .Done()
      .State(JournalPhase.ToDo)
        .Entry(static journalTaskContext => journalTaskContext.Enter("ToDo"))
        .Exit(static journalTaskContext => journalTaskContext.Exit("ToDo"))
        .On<Claim>().GoTo(JournalPhase.Claimed).Done()
        .On<Archive>().GoTo(JournalPhase.Archived).Done()
        .Done()
      .State(JournalPhase.Claimed)
        .Entry(static journalTaskContext => journalTaskContext.Enter("Claimed"))
        .Exit(static journalTaskContext => journalTaskContext.Exit("Claimed"))
        .On<MoveInProgress>().GoTo(JournalPhase.InProgress).Done()
        .On<Archive>().GoTo(JournalPhase.Archived).Done()
        .Done()
      .State(JournalPhase.InProgress)
        .Entry(static journalTaskContext =>
        {
          journalTaskContext.Enter("InProgress");
          journalTaskContext.WriteInProgressColumn();
        })
        .Exit(static journalTaskContext => journalTaskContext.Exit("InProgress"))
        .On<MoveDone>().GoTo(JournalPhase.Done).Done()
        .On<Archive>().GoTo(JournalPhase.Archived).Done()
        .Done()
      .State(JournalPhase.Done)
        .Entry(static journalTaskContext => journalTaskContext.Enter("Done"))
        .Exit(static journalTaskContext => journalTaskContext.Exit("Done"))
        .On<Collect>().GoTo(JournalPhase.Collected).Done()
        .Done()
      .State(JournalPhase.Collected)
        .Entry(static journalTaskContext =>
        {
          journalTaskContext.Enter("Collected");
          journalTaskContext.ReleaseClaimAndRemoveWorktree();
        })
        .Exit(static journalTaskContext => journalTaskContext.Exit("Collected"))
        .On<Archive>().GoTo(JournalPhase.Archived).Done()
        .Done()
      .Final(JournalPhase.Archived)
      .Build();
}
