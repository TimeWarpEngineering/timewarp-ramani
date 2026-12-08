#region Purpose
// The 060-010 acceptance traces: every trace in example.md runs against the generated TaskStoresMachine
// (examples/task-stores-machine.cs), one test per trace, plus the other `unknown` sources the example names.
#endregion
#region Design
// "The traces are the tests" (task 060-010). Each step sends one signal and checks the configuration (one
// state per region: Board / Claim / Worktree-PR) and the derived phase after it. Traces that start
// elsewhere than the initial configuration restore a MachineSnapshot naming every region's state, outermost
// first, which is also how a journal row stores it.
// Trace 1 step 8 keeps the example's wrinkle visible: with three regions the pull request fact is gone once
// the worktree is removed, so `collected` comes with the merge-proof inconsistency that ganda's separate
// PullRequest fact would not raise. example.md predicts it and argues for four regions; the phase name
// matches either way.
//
// Trace1_Should_MoveOneRegionPerSignalAndDeriveEachPhase:
// Step 2: one region moves and the phase does not change (not read in this arm).
// Step 7: the worktree still exists, so the phase stays done.
// The three-region wrinkle (see Design): the merge proof left with the worktree-pr region's PR state.
//
// Trace3_Should_DeriveUnknownWhileTwoColumnPathsExist:
// Step 3: other regions do not matter while the board has two paths.
//
// SamePathTwice_Should_CountOnce:
// Trace 3 "Two details": the same path twice is one root, so the board stays on one column path.
//
// NoColumnPath_Should_DeriveUnknown:
// Trace 3 note: zero paths gives NoPath, reason no-column.
//
// UnreadPullRequest_Should_DeriveUnknownInProgressOnly:
// Trace 3 note: the second unknown source, a pull request that could not be read while in progress.
//
// DerivedPhaseTable_Should_MatchTheExample:
// The derived-phase table rows the traces do not reach.
#endregion

using RamaniExamples.TaskStores;

namespace RamaniMachineTests;

[TestTag("Machine")]
public class TaskStoresTrace_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<TaskStoresTrace_Given_>();

  private static (TaskStoresMachine Machine, TaskFacts Facts) Started()
  {
    TaskStoresMachine taskStoresMachine = new();
    TaskFacts taskFacts = new();
    TraceCoverageScope.Track(taskStoresMachine);
    taskStoresMachine.Start(taskFacts);
    Configuration(taskStoresMachine).ShouldBe(["Task", "NoPath", "Unclaimed", "NoWorktree"]);
    return (taskStoresMachine, taskFacts);
  }

  private static (TaskStoresMachine Machine, TaskFacts Facts) Restored(TaskFacts taskFacts, params string[] activeStates)
  {
    TaskStoresMachine taskStoresMachine = new();
    taskStoresMachine.Restore(new MachineSnapshot(TaskStoresMachine.DefinitionHash, new MachineConfiguration(activeStates)), taskFacts);
    TraceCoverageScope.Track(taskStoresMachine);
    Configuration(taskStoresMachine).ShouldBe(activeStates);
    return (taskStoresMachine, taskFacts);
  }

  private static string[] Configuration(TaskStoresMachine taskStoresMachine) => taskStoresMachine.MachineConfiguration.ActiveStates.ToArray();

  private static void Step(TaskStoresMachine taskStoresMachine, TaskFacts taskFacts, ISignal signal, string[] configuration, string phase)
  {
    taskStoresMachine.Send(signal);
    Configuration(taskStoresMachine).ShouldBe(configuration);
    TaskPhases.Of(taskStoresMachine, taskFacts).Phase.ShouldBe(phase);
  }

  public static async Task Trace1_Should_MoveOneRegionPerSignalAndDeriveEachPhase()
  {
    (TaskStoresMachine taskStoresMachine, TaskFacts taskFacts) = Started();
    Step(taskStoresMachine, taskFacts, new KanbanPathAdded(Folders.ToDo), ["Task", "OnePath", "ToDo", "Unclaimed", "NoWorktree"], "to-do");

    Step(taskStoresMachine, taskFacts, new ClaimTaken(), ["Task", "OnePath", "ToDo", "Claimed", "NoWorktree"], "claimed");
    Step(taskStoresMachine, taskFacts, new WorktreeCut(), ["Task", "OnePath", "ToDo", "Claimed", "WorktreeOnly"], "claimed");
    Step(taskStoresMachine, taskFacts, new KanbanMoved(Folders.InProgress), ["Task", "OnePath", "InProgress", "Claimed", "WorktreeOnly"], "in-progress");
    Step(taskStoresMachine, taskFacts, new PrOpened(), ["Task", "OnePath", "InProgress", "Claimed", "PrOpen"], "pr-open");
    Step(taskStoresMachine, taskFacts, new PrMerged("master", Proven: true), ["Task", "OnePath", "InProgress", "Claimed", "PrMergedDefault"], "merged");
    Step(taskStoresMachine, taskFacts, new KanbanMoved(Folders.Done), ["Task", "OnePath", "Done", "Claimed", "PrMergedDefault"], "done");
    Step(taskStoresMachine, taskFacts, new ClaimReleased(), ["Task", "OnePath", "Done", "Unclaimed", "PrMergedDefault"], "done");
    TaskPhases.Of(taskStoresMachine, taskFacts).IsInconsistent.ShouldBeFalse();
    Step(taskStoresMachine, taskFacts, new WorktreeRemoved(), ["Task", "OnePath", "Done", "Unclaimed", "NoWorktree"], "collected");

    TaskPhases.Of(taskStoresMachine, taskFacts).IsInconsistent.ShouldBeTrue();
    taskStoresMachine.Discarded.ShouldBeEmpty();
    taskFacts.ColumnFolders.ShouldBe([Folders.Done]);
    await Task.CompletedTask;
  }

  public static async Task Trace2_Should_StayInProgressUntilTheFeatureChainProvesTheMerge()
  {
    TaskFacts taskFacts = new();
    taskFacts.MoveTo(Folders.InProgress);
    (TaskStoresMachine taskStoresMachine, _) = Restored(taskFacts, "Task", "OnePath", "InProgress", "Claimed", "PrOpen");
    TaskPhases.Of(taskStoresMachine, taskFacts).Phase.ShouldBe("pr-open");

    Step(taskStoresMachine, taskFacts, new PrMerged("feature/x", Proven: false), ["Task", "OnePath", "InProgress", "Claimed", "PrMergedElsewhere"], "in-progress");
    Step(taskStoresMachine, taskFacts, new FeatureChainProven(), ["Task", "OnePath", "InProgress", "Claimed", "PrMergedElsewhere"], "merged");

    taskStoresMachine.Discarded.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace3_Should_DeriveUnknownWhileTwoColumnPathsExist()
  {
    TaskFacts taskFacts = new();
    taskFacts.MoveTo(Folders.InProgress);
    (TaskStoresMachine taskStoresMachine, _) = Restored(taskFacts, "Task", "OnePath", "InProgress", "Claimed", "WorktreeOnly");
    TaskPhases.Of(taskStoresMachine, taskFacts).Phase.ShouldBe("in-progress");

    Step(taskStoresMachine, taskFacts, new KanbanPathAdded(Folders.ToDo), ["Task", "MultiPath", "Claimed", "WorktreeOnly"], "unknown");
    TaskPhases.Of(taskStoresMachine, taskFacts).Reason.ShouldBe(TaskPhases.DuplicateColumnReason);
    Step(taskStoresMachine, taskFacts, new ClaimReleased(), ["Task", "MultiPath", "Unclaimed", "WorktreeOnly"], "unknown");
    Step(taskStoresMachine, taskFacts, new KanbanPathRemoved(Folders.ToDo), ["Task", "OnePath", "InProgress", "Unclaimed", "WorktreeOnly"], "in-progress");

    taskStoresMachine.Discarded.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task SamePathTwice_Should_CountOnce()
  {
    TaskFacts taskFacts = new();
    taskFacts.MoveTo(Folders.InProgress);
    (TaskStoresMachine taskStoresMachine, _) = Restored(taskFacts, "Task", "OnePath", "InProgress", "Claimed", "WorktreeOnly");

    Step(taskStoresMachine, taskFacts, new KanbanPathAdded(Folders.InProgress), ["Task", "OnePath", "InProgress", "Claimed", "WorktreeOnly"], "in-progress");

    taskStoresMachine.Discarded.ShouldBe(["InProgress/Claimed/WorktreeOnly + KanbanPathAdded"]);
    await Task.CompletedTask;
  }

  public static async Task NoColumnPath_Should_DeriveUnknown()
  {
    TaskFacts taskFacts = new();
    taskFacts.MoveTo(Folders.InProgress);
    (TaskStoresMachine taskStoresMachine, _) = Restored(taskFacts, "Task", "OnePath", "InProgress", "Claimed", "WorktreeOnly");

    Step(taskStoresMachine, taskFacts, new KanbanPathRemoved(Folders.InProgress), ["Task", "NoPath", "Claimed", "WorktreeOnly"], "unknown");

    TaskPhases.Of(taskStoresMachine, taskFacts).Reason.ShouldBe(TaskPhases.NoColumnReason);
    await Task.CompletedTask;
  }

  public static async Task UnreadPullRequest_Should_DeriveUnknownInProgressOnly()
  {
    TaskFacts taskFacts = new();
    taskFacts.MoveTo(Folders.InProgress);
    (TaskStoresMachine taskStoresMachine, _) = Restored(taskFacts, "Task", "OnePath", "InProgress", "Claimed", "WorktreeOnly");

    Step(taskStoresMachine, taskFacts, new PrReadFailed(), ["Task", "OnePath", "InProgress", "Claimed", "PrUnread"], "unknown");
    TaskPhases.Of(taskStoresMachine, taskFacts).Reason.ShouldBe(TaskPhases.PullRequestUnreadReason);
    Step(taskStoresMachine, taskFacts, new KanbanMoved(Folders.ToDo), ["Task", "OnePath", "ToDo", "Claimed", "PrUnread"], "claimed");
    Step(taskStoresMachine, taskFacts, new PrReadOk(), ["Task", "OnePath", "ToDo", "Claimed", "PrAbsent"], "claimed");

    await Task.CompletedTask;
  }

  public static async Task DerivedPhaseTable_Should_MatchTheExample()
  {
    Phase(Folders.Backlog, "Unclaimed", "NoWorktree").ShouldBe("backlog");
    Phase(Folders.Backlog, "Claimed", "NoWorktree").ShouldBe("claimed");
    Phase(Folders.Archived, "Claimed", "PrOpen").ShouldBe("archived");
    Phase(Folders.InProgress, "Claimed", "PrAbsent").ShouldBe("in-progress");
    Phase(Folders.InProgress, "Claimed", "PrClosed").ShouldBe("in-progress");
    Phase(Folders.Done, "Unclaimed", "WorktreeOnly").ShouldBe("done");
    Phase(Folders.Done, "Unclaimed", "NoWorktree").ShouldBe("collected");
    await Task.CompletedTask;

    static string Phase(string folder, string claim, string worktree)
    {
      TaskFacts taskFacts = new();
      taskFacts.MoveTo(folder);
      string board = folder switch
      {
        Folders.Backlog => "Backlog",
        Folders.ToDo => "ToDo",
        Folders.InProgress => "InProgress",
        Folders.Done => "Done",
        _ => "Archived",
      };
      (TaskStoresMachine taskStoresMachine, _) = Restored(taskFacts, "Task", "OnePath", board, claim, worktree);
      return TaskPhases.Of(taskStoresMachine, taskFacts).Phase;
    }
  }
}
