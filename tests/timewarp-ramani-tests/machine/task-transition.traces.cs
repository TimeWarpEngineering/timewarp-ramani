#region Purpose
// The 060-004 acceptance traces, Part A: every trace in example.md "Expected traces (Part A)" runs
// against the generated TaskTransitionMachine (examples/task-transition-machine.cs), one test per
// trace, plus the remaining guard outcomes so every guard is exercised both true and false.
#endregion
#region Design
// "The traces are the tests" (task 060-004). Each step sends one signal and checks the state after.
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

  private static (TaskTransitionMachine Machine, TaskTransitionContext Context) Restored(TaskPhase phase)
  {
    TaskTransitionMachine machine = new();
    TaskTransitionContext context = new();
    machine.Restore(phase, context);
    TraceCoverageScope.Track(machine);
    return (machine, context);
  }

  private static void Step(TaskTransitionMachine machine, ISignal signal, TaskPhase expected)
  {
    machine.Send(signal);
    machine.State.ShouldBe(expected);
  }

  public static async Task Trace1_Should_RefuseMoveDoneWithoutMergeProof()
  {
    (TaskTransitionMachine machine, TaskTransitionContext context) = Restored(TaskPhase.InProgress);

    Step(machine, new MoveDone(MergedToDefault: false), TaskPhase.InProgress);

    context.Log.ShouldBeEmpty();
    context.Refusals.ShouldBe([new Refusal(TaskRefusals.FinishNeedsMergeProof, "ganda pr merge --task-id 060-004, then ganda kanban done 060-004")]);
    machine.Discarded.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace2_Should_MoveInProgressToDoneWithMergeProof()
  {
    (TaskTransitionMachine machine, TaskTransitionContext context) = Restored(TaskPhase.InProgress);

    Step(machine, new MoveDone(MergedToDefault: true), TaskPhase.Done);

    context.Log.ShouldBe(["write done column"]);
    context.Refusals.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace3_Should_RerunMoveDoneInDoneAsAnInternalTransition()
  {
    (TaskTransitionMachine machine, TaskTransitionContext context) = Restored(TaskPhase.Done);

    Step(machine, new MoveDone(MergedToDefault: true), TaskPhase.Done);

    context.Log.ShouldBeEmpty();
    machine.Discarded.ShouldBeEmpty();

    Step(machine, new MoveDone(MergedToDefault: false), TaskPhase.Done);
    machine.Discarded.ShouldBe(["Done + MoveDone (legal: MoveDone, MoveInProgress, Collect, Archive, Claim)"]);
    await Task.CompletedTask;
  }

  public static async Task Trace4_Should_OpenAPullRequestFromInProgress()
  {
    (TaskTransitionMachine machine, _) = Restored(TaskPhase.InProgress);

    Step(machine, new OpenPr(), TaskPhase.PrOpen);

    machine.Discarded.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace5_Should_RerunOpenPrInPrOpenAsAnInternalTransition()
  {
    (TaskTransitionMachine machine, TaskTransitionContext context) = Restored(TaskPhase.PrOpen);

    Step(machine, new OpenPr(), TaskPhase.PrOpen);

    context.Log.ShouldBeEmpty();
    machine.Discarded.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace6_Should_RefuseMoveDoneWhileThePullRequestIsOpen()
  {
    (TaskTransitionMachine machine, TaskTransitionContext context) = Restored(TaskPhase.PrOpen);

    Step(machine, new MoveDone(MergedToDefault: false), TaskPhase.PrOpen);

    context.Refusals.ShouldBe([new Refusal(TaskRefusals.OpenPrNotDone, "ganda pr merge --task-id 060-004, then ganda kanban done 060-004")]);
    await Task.CompletedTask;
  }

  public static async Task Trace7_Should_MovePrOpenToMergedOnMerge()
  {
    (TaskTransitionMachine machine, _) = Restored(TaskPhase.PrOpen);

    Step(machine, new Merge(), TaskPhase.Merged);

    Step(machine, new Merge(), TaskPhase.Merged);
    machine.Discarded.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace8_Should_RefuseArchiveOfMergedWork()
  {
    (TaskTransitionMachine machine, TaskTransitionContext context) = Restored(TaskPhase.Merged);

    Step(machine, new Archive(), TaskPhase.Merged);

    context.Refusals.ShouldBe([new Refusal(TaskRefusals.MergedGoesToDone, "ganda kanban done 060-004")]);
    await Task.CompletedTask;
  }

  public static async Task Trace9_Should_AbandonOnlyAClosedUnmergedPullRequest()
  {
    (TaskTransitionMachine open, _) = Restored(TaskPhase.InProgress);
    Step(open, new Abandon(PrState.Open), TaskPhase.InProgress);
    open.Discarded.ShouldHaveSingleItem().ShouldStartWith("InProgress + Abandon (legal: ");

    (TaskTransitionMachine closed, _) = Restored(TaskPhase.InProgress);
    Step(closed, new Abandon(PrState.ClosedUnmerged), TaskPhase.Archived);
    closed.Discarded.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace10_Should_ClaimAndMoveBacklogToInProgressInOneStep()
  {
    TaskTransitionMachine machine = new();
    TaskTransitionContext context = new();
    TraceCoverageScope.Track(machine);
    machine.Start(context);

    Step(machine, new MoveInProgress(), TaskPhase.InProgress);

    context.Log.ShouldBe(["write claim", "write in-progress column"]);
    machine.Discarded.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace11_Should_CascadeMergedToDoneOnlyWhenTheFeatureChainMerged()
  {
    (TaskTransitionMachine machine, _) = Restored(TaskPhase.Merged);

    Step(machine, new StackCascade(FeatureChainMerged: false), TaskPhase.Merged);
    machine.Discarded.ShouldHaveSingleItem().ShouldStartWith("Merged + StackCascade");
    Step(machine, new StackCascade(FeatureChainMerged: true), TaskPhase.Done);
    await Task.CompletedTask;
  }

  public static async Task MergedMoveDone_Should_NeedMergeProof()
  {
    (TaskTransitionMachine machine, _) = Restored(TaskPhase.Merged);

    Step(machine, new MoveDone(MergedToDefault: false), TaskPhase.Merged);
    machine.Discarded.ShouldHaveSingleItem().ShouldStartWith("Merged + MoveDone");
    Step(machine, new MoveDone(MergedToDefault: true), TaskPhase.Done);
    await Task.CompletedTask;
  }

  public static async Task ObservePr_Should_DeriveThePhaseThroughTheChoice()
  {
    (TaskTransitionMachine toPrOpen, TaskTransitionContext openContext) = Restored(TaskPhase.InProgress);
    Step(toPrOpen, new ObservePr(PrState.Open), TaskPhase.PrOpen);
    openContext.PullRequest.ShouldBe(PrState.Open);

    (TaskTransitionMachine toMerged, _) = Restored(TaskPhase.InProgress);
    Step(toMerged, new ObservePr(PrState.MergedToDefault), TaskPhase.Merged);

    (TaskTransitionMachine stays, TaskTransitionContext staysContext) = Restored(TaskPhase.InProgress);
    Step(stays, new ObservePr(PrState.ClosedUnmerged), TaskPhase.InProgress);
    staysContext.Log.ShouldBeEmpty();
    staysContext.PullRequest.ShouldBe(PrState.Absent);
    stays.Discarded.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task RemainingRows_Should_MatchTheTable()
  {
    (TaskTransitionMachine claimed, TaskTransitionContext claimedContext) = Restored(TaskPhase.Claimed);
    Step(claimed, new Claim(), TaskPhase.Claimed);
    claimedContext.Log.ShouldBe(["write claim"]);

    (TaskTransitionMachine inProgress, TaskTransitionContext inProgressContext) = Restored(TaskPhase.InProgress);
    Step(inProgress, new HumanMerge(), TaskPhase.InProgress);
    Step(inProgress, new Merge(), TaskPhase.InProgress);
    Step(inProgress, new Claim(), TaskPhase.InProgress);
    Step(inProgress, new StackCascade(FeatureChainMerged: true), TaskPhase.InProgress);
    inProgressContext.Log.ShouldBe(["park for human merge", "stacked child merged into feature branch", "write claim"]);
    inProgressContext.Refusals.ShouldBe([new Refusal(TaskRefusals.CascadeWaitsForFeature, "none")]);

    (TaskTransitionMachine prOpen, TaskTransitionContext prOpenContext) = Restored(TaskPhase.PrOpen);
    Step(prOpen, new Archive(), TaskPhase.PrOpen);
    Step(prOpen, new Abandon(PrState.Open), TaskPhase.PrOpen);
    Step(prOpen, new StackCascade(FeatureChainMerged: true), TaskPhase.PrOpen);
    Step(prOpen, new HumanMerge(), TaskPhase.PrOpen);
    Step(prOpen, new Claim(), TaskPhase.PrOpen);
    prOpenContext.Refusals.Select(static refusal => refusal.Reason).ShouldBe
    ([
      TaskRefusals.OpenPrNotParked,
      TaskRefusals.AbandonWaitsForClose,
      TaskRefusals.CascadeWaitsForFeature,
    ]);
    prOpenContext.Refusals[0].Legal.ShouldBe("gh pr close, then ganda worktree gc --task-id 060-004 --abandon");

    (TaskTransitionMachine merged, TaskTransitionContext mergedContext) = Restored(TaskPhase.Merged);
    Step(merged, new Abandon(PrState.ClosedUnmerged), TaskPhase.Merged);
    Step(merged, new Claim(), TaskPhase.Merged);
    mergedContext.Refusals.ShouldBe([new Refusal(TaskRefusals.MergedGoesToDone, "ganda kanban done 060-004")]);

    (TaskTransitionMachine done, TaskTransitionContext doneContext) = Restored(TaskPhase.Done);
    Step(done, new Claim(), TaskPhase.Done);
    doneContext.Refusals.ShouldBe([new Refusal(TaskRefusals.DoneIsNotClaimed, "ganda kanban move 060-004 in-progress")]);

    (TaskTransitionMachine collected, TaskTransitionContext collectedContext) = Restored(TaskPhase.Collected);
    Step(collected, new Claim(), TaskPhase.Collected);
    Step(collected, new Archive(), TaskPhase.Archived);
    Step(collected, new Archive(), TaskPhase.Archived);
    Step(collected, new Claim(), TaskPhase.Archived);
    collectedContext.Refusals.ShouldBe([new Refusal(TaskRefusals.ClosedIsNotClaimed, "none"), new Refusal(TaskRefusals.ClosedIsNotClaimed, "none")]);

    new[] { claimed, inProgress, prOpen, merged, done, collected }.ShouldAllBe(static machine => machine.Discarded.Count == 0);
    await Task.CompletedTask;
  }

  public static async Task UnlistedPair_Should_BeDiscardedWithTheLegalSignals()
  {
    (TaskTransitionMachine machine, _) = Restored(TaskPhase.Archived);

    Step(machine, new MoveToDo(), TaskPhase.Archived);

    machine.Discarded.ShouldBe(["Archived + MoveToDo (legal: Archive, Claim)"]);
    await Task.CompletedTask;
  }
}
