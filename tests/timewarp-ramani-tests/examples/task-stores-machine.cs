#region Purpose
// The 060-010 validation example: ganda's task phase derived from three independent stores (the board
// column, the claim record, the worktree and pull request), modelled as one orthogonal state with three
// regions. Modelled locally (no ganda reference). Source: kanban/.../060-010-.../example.md.
#endregion
#region Design
// Shape (example.md "DSL sketch", adapted to Ramani's surface):
//   Task (orthogonal)
//     board:       NoPath, OnePath (composite: Backlog, ToDo, InProgress, Done, Archived), MultiPath
//     claim:       Unclaimed, Claimed
//     worktree-pr: NoWorktree, WorktreeOnly, PrAbsent, PrOpen, PrMergedDefault, PrMergedElsewhere,
//                  PrClosed, PrUnread
// Differences from the sketch, each because of the UML text or Ramani's surface:
// - The sketch's `Machine.Named<Never, TaskFacts>` with a `.Composite("task", ...)` becomes the task's
//   required form: `.Initial(Task).State(Task, s => s.Region(...))`. Every state is a member of one enum.
// - `ByFolder` (the sketch's shorthand for six guarded transitions) is real guarded rows. The five folder
//   states sit in a composite OnePath inside the board region, so KanbanMoved, KanbanPathAdded and
//   KanbanPathRemoved are declared once on OnePath, not on each folder state; a substate-nesting choice,
//   the configuration still names the folder state.
// - The board region counts distinct roots, not events (example.md Trace 3 "Two details"): the context
//   keeps the distinct column folders, a path added twice is not a second root (its guard is false, so the
//   signal is discarded), and the MultiPath rows read how many roots stay after a removal.
// - `.Invariant("one-column-path", cfg => ...)` and `.Observe("phase", cfg => ...)` are not Ramani forms
//   (060-010 Results): Ramani's state invariants are context conditions checked per state, and
//   NoPath / MultiPath are legal configurations here, not violations, because the example derives
//   `unknown` from them instead of refusing the step. TaskPhases.Of is the pure observation over the
//   configuration, written beside the machine against the generated IsActive.
// - The merge proof of a stacked child (Trace 2) is the context fact MergeProven, set by the PrMerged effect
//   and by the FeatureChainProven internal transition: the state stays PrMergedElsewhere, as the trace says.
// The three-region shape keeps the coupling example.md flags: WorktreeRemoved moves the worktree-pr region
// to NoWorktree and the pull request fact is lost (Trace 1 step 8). The trace still derives `collected`; the
// lost fact shows as an inconsistency the four-region split would avoid (see the traces file).
//
// RemainingAfter:
// The distinct roots left after removing one path of the folder (contract.cs ColumnPaths: distinct roots).
//
// TaskPhaseReading:
// The derived phase: a name computed from the whole configuration, not a state of any region (example.md
// "Table: derived phase from the configuration"). Reason is set for `unknown`; IsInconsistent is the
// `gc/merged-or-abandoned` inconsistency of `done` and `collected`.
//
// Of:
// One-column-path (contract.cs OneColumnPath): exactly one distinct column root, else unknown.
// InProgress.
#endregion

namespace RamaniExamples.TaskStores;

public enum TaskStore
{
  Task,
  NoPath,
  OnePath,
  Backlog,
  ToDo,
  InProgress,
  Done,
  Archived,
  MultiPath,
  Unclaimed,
  Claimed,
  NoWorktree,
  WorktreeOnly,
  PrAbsent,
  PrOpen,
  PrMergedDefault,
  PrMergedElsewhere,
  PrClosed,
  PrUnread,
}

public sealed record KanbanMoved(string To) : ISignal;

public sealed record KanbanPathAdded(string Folder) : ISignal;

public sealed record KanbanPathRemoved(string Folder) : ISignal;

public sealed record ClaimTaken : ISignal;

public sealed record ClaimReleased : ISignal;

public sealed record WorktreeCut : ISignal;

public sealed record WorktreeRemoved : ISignal;

public sealed record PrOpened : ISignal;

public sealed record PrMerged(string Base, bool Proven) : ISignal;

public sealed record PrClosedUnmerged : ISignal;

public sealed record FeatureChainProven : ISignal;

public sealed record PrReadFailed : ISignal;

public sealed record PrReadOk : ISignal;

public static class Folders
{
  public const string Backlog = "backlog";
  public const string ToDo = "to-do";
  public const string InProgress = "in-progress";
  public const string Done = "done";
  public const string Archived = "archived";
}

public sealed class TaskFacts
{
  public List<string> ColumnFolders { get; } = [];

  public string DefaultBranch { get; init; } = "master";

  public bool MergeProven { get; set; }

  public string[] RemainingAfter(KanbanPathRemoved kanbanPathRemoved) =>
    ColumnFolders.Where(folder => folder != kanbanPathRemoved.Folder).Distinct().ToArray();

  public bool HasFolder(string folder) => ColumnFolders.Contains(folder);

  public void MoveTo(string folder)
  {
    ColumnFolders.Clear();
    ColumnFolders.Add(folder);
  }

  public void Add(string folder)
  {
    if (!ColumnFolders.Contains(folder))
    {
      ColumnFolders.Add(folder);
    }
  }

  public void Remove(string folder) => ColumnFolders.Remove(folder);
}

public sealed partial class TaskStoresMachine
{
  public List<string> Discarded { get; } = [];

  public static StateMachineDefinition Definition() =>
    Machine.Named<TaskStore, TaskFacts>("task-stores")
      .Initial(TaskStore.Task)
      .State(TaskStore.Task, taskStateBuilder => taskStateBuilder
        .Region("board", boardRegionBuilder => boardRegionBuilder
          .Initial(TaskStore.NoPath)
          .State(TaskStore.NoPath, stateBuilder => stateBuilder
            .On<KanbanPathAdded>().When(static (_, kanbanPathAdded) => kanbanPathAdded.Folder == Folders.Backlog).GoTo(TaskStore.Backlog).Effect(static (taskFacts, kanbanPathAdded) => taskFacts.Add(kanbanPathAdded.Folder)).Done()
            .On<KanbanPathAdded>().When(static (_, kanbanPathAdded) => kanbanPathAdded.Folder == Folders.ToDo).GoTo(TaskStore.ToDo).Effect(static (taskFacts, kanbanPathAdded) => taskFacts.Add(kanbanPathAdded.Folder)).Done()
            .On<KanbanPathAdded>().When(static (_, kanbanPathAdded) => kanbanPathAdded.Folder == Folders.InProgress).GoTo(TaskStore.InProgress).Effect(static (taskFacts, kanbanPathAdded) => taskFacts.Add(kanbanPathAdded.Folder)).Done()
            .On<KanbanPathAdded>().When(static (_, kanbanPathAdded) => kanbanPathAdded.Folder == Folders.Done).GoTo(TaskStore.Done).Effect(static (taskFacts, kanbanPathAdded) => taskFacts.Add(kanbanPathAdded.Folder)).Done()
            .On<KanbanPathAdded>().When(static (_, kanbanPathAdded) => kanbanPathAdded.Folder == Folders.Archived).GoTo(TaskStore.Archived).Effect(static (taskFacts, kanbanPathAdded) => taskFacts.Add(kanbanPathAdded.Folder)).Done())
          .State(TaskStore.OnePath, oneStateBuilder => oneStateBuilder
            .Initial(TaskStore.Backlog)
            .On<KanbanMoved>().When(static (_, kanbanMoved) => kanbanMoved.To == Folders.Backlog).GoTo(TaskStore.Backlog).Effect(static (taskFacts, kanbanMoved) => taskFacts.MoveTo(kanbanMoved.To)).Done()
            .On<KanbanMoved>().When(static (_, kanbanMoved) => kanbanMoved.To == Folders.ToDo).GoTo(TaskStore.ToDo).Effect(static (taskFacts, kanbanMoved) => taskFacts.MoveTo(kanbanMoved.To)).Done()
            .On<KanbanMoved>().When(static (_, kanbanMoved) => kanbanMoved.To == Folders.InProgress).GoTo(TaskStore.InProgress).Effect(static (taskFacts, kanbanMoved) => taskFacts.MoveTo(kanbanMoved.To)).Done()
            .On<KanbanMoved>().When(static (_, kanbanMoved) => kanbanMoved.To == Folders.Done).GoTo(TaskStore.Done).Effect(static (taskFacts, kanbanMoved) => taskFacts.MoveTo(kanbanMoved.To)).Done()
            .On<KanbanMoved>().When(static (_, kanbanMoved) => kanbanMoved.To == Folders.Archived).GoTo(TaskStore.Archived).Effect(static (taskFacts, kanbanMoved) => taskFacts.MoveTo(kanbanMoved.To)).Done()
            .On<KanbanPathAdded>().When(static (taskFacts, kanbanPathAdded) => !taskFacts.HasFolder(kanbanPathAdded.Folder)).GoTo(TaskStore.MultiPath).Effect(static (taskFacts, kanbanPathAdded) => taskFacts.Add(kanbanPathAdded.Folder)).Done()
            .On<KanbanPathRemoved>().When(static (taskFacts, kanbanPathRemoved) => taskFacts.RemainingAfter(kanbanPathRemoved).Length == 0).GoTo(TaskStore.NoPath).Effect(static (taskFacts, kanbanPathRemoved) => taskFacts.Remove(kanbanPathRemoved.Folder)).Done()
            .State(TaskStore.Backlog, static _ => { })
            .State(TaskStore.ToDo, static _ => { })
            .State(TaskStore.InProgress, static _ => { })
            .State(TaskStore.Done, static _ => { })
            .State(TaskStore.Archived, static _ => { }))
          .State(TaskStore.MultiPath, stateBuilder => stateBuilder
            .On<KanbanPathAdded>().Internal().Effect(static (taskFacts, kanbanPathAdded) => taskFacts.Add(kanbanPathAdded.Folder)).Done()
            .On<KanbanPathRemoved>().When(static (taskFacts, kanbanPathRemoved) => taskFacts.RemainingAfter(kanbanPathRemoved) is [Folders.Backlog]).GoTo(TaskStore.Backlog).Effect(static (taskFacts, kanbanPathRemoved) => taskFacts.Remove(kanbanPathRemoved.Folder)).Done()
            .On<KanbanPathRemoved>().When(static (taskFacts, kanbanPathRemoved) => taskFacts.RemainingAfter(kanbanPathRemoved) is [Folders.ToDo]).GoTo(TaskStore.ToDo).Effect(static (taskFacts, kanbanPathRemoved) => taskFacts.Remove(kanbanPathRemoved.Folder)).Done()
            .On<KanbanPathRemoved>().When(static (taskFacts, kanbanPathRemoved) => taskFacts.RemainingAfter(kanbanPathRemoved) is [Folders.InProgress]).GoTo(TaskStore.InProgress).Effect(static (taskFacts, kanbanPathRemoved) => taskFacts.Remove(kanbanPathRemoved.Folder)).Done()
            .On<KanbanPathRemoved>().When(static (taskFacts, kanbanPathRemoved) => taskFacts.RemainingAfter(kanbanPathRemoved) is [Folders.Done]).GoTo(TaskStore.Done).Effect(static (taskFacts, kanbanPathRemoved) => taskFacts.Remove(kanbanPathRemoved.Folder)).Done()
            .On<KanbanPathRemoved>().When(static (taskFacts, kanbanPathRemoved) => taskFacts.RemainingAfter(kanbanPathRemoved) is [Folders.Archived]).GoTo(TaskStore.Archived).Effect(static (taskFacts, kanbanPathRemoved) => taskFacts.Remove(kanbanPathRemoved.Folder)).Done()
            .On<KanbanPathRemoved>().When(static (taskFacts, kanbanPathRemoved) => taskFacts.RemainingAfter(kanbanPathRemoved).Length > 1).Internal().Effect(static (taskFacts, kanbanPathRemoved) => taskFacts.Remove(kanbanPathRemoved.Folder)).Done()))
        .Region("claim", claimRegionBuilder => claimRegionBuilder
          .Initial(TaskStore.Unclaimed)
          .State(TaskStore.Unclaimed, stateBuilder => stateBuilder.On<ClaimTaken>().GoTo(TaskStore.Claimed).Done())
          .State(TaskStore.Claimed, stateBuilder => stateBuilder.On<ClaimReleased>().GoTo(TaskStore.Unclaimed).Done()))
        .Region("worktree-pr", worktreeRegionBuilder => worktreeRegionBuilder
          .Initial(TaskStore.NoWorktree)
          .State(TaskStore.NoWorktree, stateBuilder => stateBuilder
            .On<WorktreeCut>().GoTo(TaskStore.WorktreeOnly).Done()
            .On<PrReadFailed>().GoTo(TaskStore.PrUnread).Done())
          .State(TaskStore.WorktreeOnly, stateBuilder => stateBuilder
            .On<WorktreeRemoved>().GoTo(TaskStore.NoWorktree).Done()
            .On<PrOpened>().GoTo(TaskStore.PrOpen).Done()
            .On<PrReadFailed>().GoTo(TaskStore.PrUnread).Done())
          .State(TaskStore.PrAbsent, stateBuilder => stateBuilder
            .On<PrOpened>().GoTo(TaskStore.PrOpen).Done()
            .On<WorktreeRemoved>().GoTo(TaskStore.NoWorktree).Done())
          .State(TaskStore.PrOpen, stateBuilder => stateBuilder
            .On<PrMerged>().When(static (taskFacts, prMerged) => prMerged.Base == taskFacts.DefaultBranch).GoTo(TaskStore.PrMergedDefault).Done()
            .On<PrMerged>().Else().GoTo(TaskStore.PrMergedElsewhere).Effect(static (taskFacts, prMerged) => taskFacts.MergeProven = prMerged.Proven).Done()
            .On<PrClosedUnmerged>().GoTo(TaskStore.PrClosed).Done()
            .On<WorktreeRemoved>().GoTo(TaskStore.NoWorktree).Done())
          .State(TaskStore.PrMergedDefault, stateBuilder => stateBuilder.On<WorktreeRemoved>().GoTo(TaskStore.NoWorktree).Done())
          .State(TaskStore.PrMergedElsewhere, stateBuilder => stateBuilder
            .On<FeatureChainProven>().Internal().Effect(static (taskFacts, _) => taskFacts.MergeProven = true).Done()
            .On<WorktreeRemoved>().GoTo(TaskStore.NoWorktree).Done())
          .State(TaskStore.PrClosed, stateBuilder => stateBuilder
            .On<PrOpened>().GoTo(TaskStore.PrOpen).Done()
            .On<WorktreeRemoved>().GoTo(TaskStore.NoWorktree).Done())
          .State(TaskStore.PrUnread, stateBuilder => stateBuilder.On<PrReadOk>().GoTo(TaskStore.PrAbsent).Done())))
      .Build();

  partial void OnUnhandled(ISignal signal, IReadOnlyList<TaskStore> leaves) =>
    Discarded.Add($"{string.Join("/", leaves)} + {signal.GetType().Name}");
}

public sealed record TaskPhaseReading(string Phase, string? Reason = null, bool IsInconsistent = false);

public static class TaskPhases
{
  public const string NoColumnReason = "no-column";
  public const string DuplicateColumnReason = "duplicate-column";
  public const string PullRequestUnreadReason = "pull-request-unread";

  public static TaskPhaseReading Of(TaskStoresMachine taskStoresMachine, TaskFacts taskFacts)
  {
    if (taskStoresMachine.IsActive(TaskStore.NoPath))
    {
      return new("unknown", NoColumnReason);
    }

    if (taskStoresMachine.IsActive(TaskStore.MultiPath))
    {
      return new("unknown", DuplicateColumnReason);
    }

    bool isClaimed = taskStoresMachine.IsActive(TaskStore.Claimed);
    bool hasWorktree = !taskStoresMachine.IsActive(TaskStore.NoWorktree);
    bool provesMerge = taskStoresMachine.IsActive(TaskStore.PrMergedDefault) || taskStoresMachine.IsActive(TaskStore.PrMergedElsewhere) && taskFacts.MergeProven;
    if (taskStoresMachine.IsActive(TaskStore.Backlog))
    {
      return new(isClaimed ? "claimed" : "backlog");
    }

    if (taskStoresMachine.IsActive(TaskStore.ToDo))
    {
      return new(isClaimed ? "claimed" : "to-do");
    }

    if (taskStoresMachine.IsActive(TaskStore.Archived))
    {
      return new("archived");
    }

    if (taskStoresMachine.IsActive(TaskStore.Done))
    {
      return new(isClaimed || hasWorktree ? "done" : "collected", IsInconsistent: !provesMerge);
    }

    if (taskStoresMachine.IsActive(TaskStore.PrUnread))
    {
      return new("unknown", PullRequestUnreadReason);
    }

    if (taskStoresMachine.IsActive(TaskStore.PrOpen))
    {
      return new("pr-open");
    }

    return new(provesMerge ? "merged" : "in-progress");
  }
}
