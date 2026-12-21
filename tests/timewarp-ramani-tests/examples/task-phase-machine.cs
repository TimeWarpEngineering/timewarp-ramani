#region Purpose
// The 060-002 validation example: ganda's task-phase column moves as a flat Ramani machine, modelled
// locally (no ganda reference). Source: kanban/.../060-002-.../example.md, sections (a)-(c).
#endregion
#region Design
// Matches the example's fluent sketch (c), in the phase-1 `.State(id)...Done()` form that 060-001
// chose over the sketch's lambda form. Signals, the phase enum and the context are local stand-ins.
//
// TaskContext records the side effects the example names as illustrative entry actions
// (WriteInProgressColumn, ReleaseClaimAndRemoveWorktree), and the OnUnhandled hook records each
// discarded signal with the signals legal in that state, which is the information ganda's refusal
// text needs (example.md, "Difference: discard versus refuse").
//
// PrOpen, Merged, Done and Collected are reached only by Restore in phase 1: an external fact (a pull
// request opening or merging) or a guarded `move:done` row puts the task there. So the
// generator reports SM001 for those four and SM010 for Merged (no unguarded exit). That is the
// example's intent, so the chain suppresses SM001 and SM010 with #pragma; the generator tests assert
// the five warnings on this exact source. See ramani-diagnostics.cs for why SM001 is a Warning, not
// the draft's Error.
//
// The emitted code for this file is pinned by generator/snapshots/task-phase-machine.verified.txt.
//
// Restore-only states (see Design); discards are the 060-002 example.
#endregion

namespace RamaniExamples;

public enum TaskPhase
{
  Backlog,
  ToDo,
  Claimed,
  InProgress,
  PrOpen,
  Merged,
  Done,
  Collected,
  Archived,
}

public sealed record MoveToDo : ISignal;

public sealed record MoveBacklog : ISignal;

public sealed record MoveInProgress : ISignal;

public sealed record Claim : ISignal;

public sealed record Collect : ISignal;

public sealed record Archive : ISignal;

public sealed class TaskContext
{
  public List<string> Log { get; } = [];

  public void WriteInProgressColumn() => Log.Add("write in-progress column");

  public void ReleaseClaimAndRemoveWorktree() => Log.Add("release claim and remove worktree");
}

public sealed partial class TaskPhaseMachine
{
  public List<string> Discarded { get; } = [];

#pragma warning disable SM001, SM010, SM028
  public static StateMachineDefinition Definition() =>
    Machine.Named<TaskPhase, TaskContext>("task-phase")
      .Initial(TaskPhase.Backlog)
      .State(TaskPhase.Backlog)
        .On<MoveToDo>().GoTo(TaskPhase.ToDo).Done()
        .On<Claim>().GoTo(TaskPhase.Claimed).Done()
        .On<Archive>().GoTo(TaskPhase.Archived).Done()
        .Done()
      .State(TaskPhase.ToDo)
        .On<MoveBacklog>().GoTo(TaskPhase.Backlog).Done()
        .On<Claim>().GoTo(TaskPhase.Claimed).Done()
        .On<Archive>().GoTo(TaskPhase.Archived).Done()
        .Done()
      .State(TaskPhase.Claimed)
        .On<MoveBacklog>().GoTo(TaskPhase.Backlog).Done()
        .On<MoveToDo>().GoTo(TaskPhase.ToDo).Done()
        .On<MoveInProgress>().GoTo(TaskPhase.InProgress).Done()
        .On<Archive>().GoTo(TaskPhase.Archived).Done()
        .Done()
      .State(TaskPhase.InProgress)
        .Entry(static taskContext => taskContext.WriteInProgressColumn())
        .On<Archive>().GoTo(TaskPhase.Archived).Done()
        .Done()
      .State(TaskPhase.PrOpen)
        .On<MoveInProgress>().GoTo(TaskPhase.InProgress).Done()
        .Done()
      .State(TaskPhase.Merged)
        .Done()
      .State(TaskPhase.Done)
        .On<MoveInProgress>().GoTo(TaskPhase.InProgress).Done()
        .On<Collect>().GoTo(TaskPhase.Collected).Done()
        .On<Archive>().GoTo(TaskPhase.Archived).Done()
        .Done()
      .State(TaskPhase.Collected)
        .Entry(static taskContext => taskContext.ReleaseClaimAndRemoveWorktree())
        .On<Archive>().GoTo(TaskPhase.Archived).Done()
        .Done()
      .Final(TaskPhase.Archived)
      .Build();
#pragma warning restore SM001, SM010, SM028

  partial void OnUnhandled(ISignal signal, TaskPhase taskPhase)
  {
    string legal = string.Join(", ", SignalsHandledIn(taskPhase).Select(static type => type.Name));
    Discarded.Add($"{taskPhase} + {signal.GetType().Name} (legal: {legal})");
  }
}
