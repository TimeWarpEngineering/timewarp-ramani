#region Purpose
// The 060-004 acceptance traces, Part A: every trace in example.md "Expected traces (Part A)" runs
// against the generated TaskTransitionMachine (examples/task-transition-machine.cs), one test per
// trace, plus the remaining guard outcomes so every guard is exercised both true and false.
#endregion
#region Design
// "The traces are the tests". Each step sends one signal and checks the state after.
// A refusal is an internal refusal row: the state is unchanged, no exit or entry behavior runs (the
// context log does not grow) and the context records the reason and the legal command. A guard that
// is false with no Else row is a discard: the state is unchanged and OnUnhandled records it.
// Traces that start elsewhere than Backlog use Restore, as in 060-002.
//
// Trace3_Should_RerunMoveDoneInDoneAsAnInternalTransition:
// Guard false: Done has no Else row for MoveDone, so the signal is discarded.
//
// Trace7_Should_MovePrOpenToMergedOnMerge:
// Merged + Merge is a re-run: internal, no change.
//
// MergedMoveDone_Should_NeedMergeProof:
// Merged + MoveDone, the second MergeProof row, both ways.
//
// ObservePr_Should_DeriveThePhaseThroughTheChoice:
// The phase-derivation choice: the transition guard picks "the pull request moved", its effect
// records the state, and the choice reads the recorded state after the effect.
//
// RemainingRows_Should_MatchTheTable:
// The rest of the internal and refusal rows of Part A, one step each.
//
// UnlistedPair_Should_BeDiscardedWithTheLegalSignals:
// A pair with no row is discarded and reported with the signals legal in that state.
#endregion

using RamaniExamples;

namespace RamaniMachineTests;

[TestTag("Machine")]
public class TaskTransitionTrace_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<TaskTransitionTrace_Given_>();

  private static (TaskTransitionMachine Machine, TaskTransitionContext Context) Restored(TaskPhase taskPhase)
  {
    TaskTransitionMachine taskTransitionMachine = new();
    TaskTransitionContext taskTransitionContext = new();
    taskTransitionMachine.Restore(taskPhase, taskTransitionContext);
    TraceCoverageScope.Track(taskTransitionMachine);
    return (taskTransitionMachine, taskTransitionContext);
  }

  private static void Step(TaskTransitionMachine taskTransitionMachine, ISignal signal, TaskPhase expectedTaskPhase)
  {
    taskTransitionMachine.Send(signal);
    taskTransitionMachine.State.ShouldBe(expectedTaskPhase);
  }

  public static async Task Trace1_Should_RefuseMoveDoneWithoutMergeProof()
  {
    (TaskTransitionMachine taskTransitionMachine, TaskTransitionContext taskTransitionContext) = Restored(TaskPhase.InProgress);

    Step(taskTransitionMachine, new MoveDone(MergedToDefault: false), TaskPhase.InProgress);

    taskTransitionContext.Log.ShouldBeEmpty();
    taskTransitionContext.Refusals.ShouldBe([new Refusal(TaskRefusals.FinishNeedsMergeProof, "ganda pr merge --task-id 060-004, then ganda kanban done 060-004")]);
    taskTransitionMachine.Discarded.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace2_Should_MoveInProgressToDoneWithMergeProof()
  {
    (TaskTransitionMachine taskTransitionMachine, TaskTransitionContext taskTransitionContext) = Restored(TaskPhase.InProgress);

    Step(taskTransitionMachine, new MoveDone(MergedToDefault: true), TaskPhase.Done);

    taskTransitionContext.Log.ShouldBe(["write done column"]);
    taskTransitionContext.Refusals.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace3_Should_RerunMoveDoneInDoneAsAnInternalTransition()
  {
    (TaskTransitionMachine taskTransitionMachine, TaskTransitionContext taskTransitionContext) = Restored(TaskPhase.Done);

    Step(taskTransitionMachine, new MoveDone(MergedToDefault: true), TaskPhase.Done);

    taskTransitionContext.Log.ShouldBeEmpty();
    taskTransitionMachine.Discarded.ShouldBeEmpty();

    Step(taskTransitionMachine, new MoveDone(MergedToDefault: false), TaskPhase.Done);
    taskTransitionMachine.Discarded.ShouldBe(["Done + MoveDone (legal: MoveDone, MoveInProgress, Collect, Archive, Claim)"]);
    await Task.CompletedTask;
  }

  public static async Task Trace4_Should_OpenAPullRequestFromInProgress()
  {
    (TaskTransitionMachine taskTransitionMachine, _) = Restored(TaskPhase.InProgress);

    Step(taskTransitionMachine, new OpenPr(), TaskPhase.PrOpen);

    taskTransitionMachine.Discarded.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace5_Should_RerunOpenPrInPrOpenAsAnInternalTransition()
  {
    (TaskTransitionMachine taskTransitionMachine, TaskTransitionContext taskTransitionContext) = Restored(TaskPhase.PrOpen);

    Step(taskTransitionMachine, new OpenPr(), TaskPhase.PrOpen);

    taskTransitionContext.Log.ShouldBeEmpty();
    taskTransitionMachine.Discarded.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace6_Should_RefuseMoveDoneWhileThePullRequestIsOpen()
  {
    (TaskTransitionMachine taskTransitionMachine, TaskTransitionContext taskTransitionContext) = Restored(TaskPhase.PrOpen);

    Step(taskTransitionMachine, new MoveDone(MergedToDefault: false), TaskPhase.PrOpen);

    taskTransitionContext.Refusals.ShouldBe([new Refusal(TaskRefusals.OpenPrNotDone, "ganda pr merge --task-id 060-004, then ganda kanban done 060-004")]);
    await Task.CompletedTask;
  }

  public static async Task Trace7_Should_MovePrOpenToMergedOnMerge()
  {
    (TaskTransitionMachine taskTransitionMachine, _) = Restored(TaskPhase.PrOpen);

    Step(taskTransitionMachine, new Merge(), TaskPhase.Merged);

    Step(taskTransitionMachine, new Merge(), TaskPhase.Merged);
    taskTransitionMachine.Discarded.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace8_Should_RefuseArchiveOfMergedWork()
  {
    (TaskTransitionMachine taskTransitionMachine, TaskTransitionContext taskTransitionContext) = Restored(TaskPhase.Merged);

    Step(taskTransitionMachine, new Archive(), TaskPhase.Merged);

    taskTransitionContext.Refusals.ShouldBe([new Refusal(TaskRefusals.MergedGoesToDone, "ganda kanban done 060-004")]);
    await Task.CompletedTask;
  }

  public static async Task Trace9_Should_AbandonOnlyAClosedUnmergedPullRequest()
  {
    (TaskTransitionMachine openTaskTransitionMachine, _) = Restored(TaskPhase.InProgress);
    Step(openTaskTransitionMachine, new Abandon(PrState.Open), TaskPhase.InProgress);
    openTaskTransitionMachine.Discarded.ShouldHaveSingleItem().ShouldStartWith("InProgress + Abandon (legal: ");

    (TaskTransitionMachine closedTaskTransitionMachine, _) = Restored(TaskPhase.InProgress);
    Step(closedTaskTransitionMachine, new Abandon(PrState.ClosedUnmerged), TaskPhase.Archived);
    closedTaskTransitionMachine.Discarded.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace10_Should_ClaimAndMoveBacklogToInProgressInOneStep()
  {
    TaskTransitionMachine taskTransitionMachine = new();
    TaskTransitionContext taskTransitionContext = new();
    TraceCoverageScope.Track(taskTransitionMachine);
    taskTransitionMachine.Start(taskTransitionContext);

    Step(taskTransitionMachine, new MoveInProgress(), TaskPhase.InProgress);

    taskTransitionContext.Log.ShouldBe(["write claim", "write in-progress column"]);
    taskTransitionMachine.Discarded.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace11_Should_CascadeMergedToDoneOnlyWhenTheFeatureChainMerged()
  {
    (TaskTransitionMachine taskTransitionMachine, _) = Restored(TaskPhase.Merged);

    Step(taskTransitionMachine, new StackCascade(FeatureChainMerged: false), TaskPhase.Merged);
    taskTransitionMachine.Discarded.ShouldHaveSingleItem().ShouldStartWith("Merged + StackCascade");
    Step(taskTransitionMachine, new StackCascade(FeatureChainMerged: true), TaskPhase.Done);
    await Task.CompletedTask;
  }

  public static async Task MergedMoveDone_Should_NeedMergeProof()
  {
    (TaskTransitionMachine taskTransitionMachine, _) = Restored(TaskPhase.Merged);

    Step(taskTransitionMachine, new MoveDone(MergedToDefault: false), TaskPhase.Merged);
    taskTransitionMachine.Discarded.ShouldHaveSingleItem().ShouldStartWith("Merged + MoveDone");
    Step(taskTransitionMachine, new MoveDone(MergedToDefault: true), TaskPhase.Done);
    await Task.CompletedTask;
  }

  public static async Task ObservePr_Should_DeriveThePhaseThroughTheChoice()
  {
    (TaskTransitionMachine toPrOpenTaskTransitionMachine, TaskTransitionContext openTaskTransitionContext) = Restored(TaskPhase.InProgress);
    Step(toPrOpenTaskTransitionMachine, new ObservePr(PrState.Open), TaskPhase.PrOpen);
    openTaskTransitionContext.PullRequestPrState.ShouldBe(PrState.Open);

    (TaskTransitionMachine toMergedTaskTransitionMachine, _) = Restored(TaskPhase.InProgress);
    Step(toMergedTaskTransitionMachine, new ObservePr(PrState.MergedToDefault), TaskPhase.Merged);

    (TaskTransitionMachine staysTaskTransitionMachine, TaskTransitionContext staysTaskTransitionContext) = Restored(TaskPhase.InProgress);
    Step(staysTaskTransitionMachine, new ObservePr(PrState.ClosedUnmerged), TaskPhase.InProgress);
    staysTaskTransitionContext.Log.ShouldBeEmpty();
    staysTaskTransitionContext.PullRequestPrState.ShouldBe(PrState.Absent);
    staysTaskTransitionMachine.Discarded.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task RemainingRows_Should_MatchTheTable()
  {
    (TaskTransitionMachine claimedTaskTransitionMachine, TaskTransitionContext claimedTaskTransitionContext) = Restored(TaskPhase.Claimed);
    Step(claimedTaskTransitionMachine, new Claim(), TaskPhase.Claimed);
    claimedTaskTransitionContext.Log.ShouldBe(["write claim"]);

    (TaskTransitionMachine inProgressTaskTransitionMachine, TaskTransitionContext inProgressTaskTransitionContext) = Restored(TaskPhase.InProgress);
    Step(inProgressTaskTransitionMachine, new HumanMerge(), TaskPhase.InProgress);
    Step(inProgressTaskTransitionMachine, new Merge(), TaskPhase.InProgress);
    Step(inProgressTaskTransitionMachine, new Claim(), TaskPhase.InProgress);
    Step(inProgressTaskTransitionMachine, new StackCascade(FeatureChainMerged: true), TaskPhase.InProgress);
    inProgressTaskTransitionContext.Log.ShouldBe(["park for human merge", "stacked child merged into feature branch", "write claim"]);
    inProgressTaskTransitionContext.Refusals.ShouldBe([new Refusal(TaskRefusals.CascadeWaitsForFeature, "none")]);

    (TaskTransitionMachine prOpenTaskTransitionMachine, TaskTransitionContext prOpenTaskTransitionContext) = Restored(TaskPhase.PrOpen);
    Step(prOpenTaskTransitionMachine, new Archive(), TaskPhase.PrOpen);
    Step(prOpenTaskTransitionMachine, new Abandon(PrState.Open), TaskPhase.PrOpen);
    Step(prOpenTaskTransitionMachine, new StackCascade(FeatureChainMerged: true), TaskPhase.PrOpen);
    Step(prOpenTaskTransitionMachine, new HumanMerge(), TaskPhase.PrOpen);
    Step(prOpenTaskTransitionMachine, new Claim(), TaskPhase.PrOpen);
    prOpenTaskTransitionContext.Refusals.Select(static refusal => refusal.Reason).ShouldBe
    ([
      TaskRefusals.OpenPrNotParked,
      TaskRefusals.AbandonWaitsForClose,
      TaskRefusals.CascadeWaitsForFeature,
    ]);
    prOpenTaskTransitionContext.Refusals[0].Legal.ShouldBe("gh pr close, then ganda worktree gc --task-id 060-004 --abandon");

    (TaskTransitionMachine mergedTaskTransitionMachine, TaskTransitionContext mergedTaskTransitionContext) = Restored(TaskPhase.Merged);
    Step(mergedTaskTransitionMachine, new Abandon(PrState.ClosedUnmerged), TaskPhase.Merged);
    Step(mergedTaskTransitionMachine, new Claim(), TaskPhase.Merged);
    mergedTaskTransitionContext.Refusals.ShouldBe([new Refusal(TaskRefusals.MergedGoesToDone, "ganda kanban done 060-004")]);

    (TaskTransitionMachine doneTaskTransitionMachine, TaskTransitionContext doneTaskTransitionContext) = Restored(TaskPhase.Done);
    Step(doneTaskTransitionMachine, new Claim(), TaskPhase.Done);
    doneTaskTransitionContext.Refusals.ShouldBe([new Refusal(TaskRefusals.DoneIsNotClaimed, "ganda kanban move 060-004 in-progress")]);

    (TaskTransitionMachine collectedTaskTransitionMachine, TaskTransitionContext collectedTaskTransitionContext) = Restored(TaskPhase.Collected);
    Step(collectedTaskTransitionMachine, new Claim(), TaskPhase.Collected);
    Step(collectedTaskTransitionMachine, new Archive(), TaskPhase.Archived);
    Step(collectedTaskTransitionMachine, new Archive(), TaskPhase.Archived);
    Step(collectedTaskTransitionMachine, new Claim(), TaskPhase.Archived);
    collectedTaskTransitionContext.Refusals.ShouldBe([new Refusal(TaskRefusals.ClosedIsNotClaimed, "none"), new Refusal(TaskRefusals.ClosedIsNotClaimed, "none")]);

    new[] { claimedTaskTransitionMachine, inProgressTaskTransitionMachine, prOpenTaskTransitionMachine, mergedTaskTransitionMachine, doneTaskTransitionMachine, collectedTaskTransitionMachine }.ShouldAllBe(static taskTransitionMachine => taskTransitionMachine.Discarded.Count == 0);
    await Task.CompletedTask;
  }

  public static async Task UnlistedPair_Should_BeDiscardedWithTheLegalSignals()
  {
    (TaskTransitionMachine taskTransitionMachine, _) = Restored(TaskPhase.Archived);

    Step(taskTransitionMachine, new MoveToDo(), TaskPhase.Archived);

    taskTransitionMachine.Discarded.ShouldBe(["Archived + MoveToDo (legal: Archive, Claim)"]);
    await Task.CompletedTask;
  }
}
