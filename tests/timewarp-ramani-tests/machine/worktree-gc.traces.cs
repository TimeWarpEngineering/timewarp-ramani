#region Purpose
// The 060-007 acceptance traces for part A: every trace in example.md "Part A: worktree gc" (A1-A7)
// runs against the generated WorktreeGcMachine (examples/worktree-gc-machine.cs), one test per trace.
#endregion
#region Design
// "The traces are the tests." Each trace restores the machine in the state the trace starts from,
// with a context holding the facts ganda would read (proof, path, dirty, claim), sends the signal and
// checks the configuration, the actions logged in order, and the steps reported to an observer. A
// whole gc runs in one step: the completion transitions Releasing -> Removing -> DeletingBranch ->
// Collected fire inside the GcRequest step, before it is reported (completion events have dispatch
// priority, UML 2.5.1 14.2.3.8.3).
// The invariant traces (A3, A5, unknown proof) assert the central requirement: the violation is found
// before ReleaseClaim runs, so the claim and the branch are untouched.
//
// A1_Normal_Should_ReleaseRemoveDeleteAndCollect:
// A1: Merged, path present, clean, proof ok. One step runs the whole collection, in the code's
// order: release claim, remove worktree, delete branch (worktree-gc-service.cs 217-232).
//
// A2_Deferral_Should_RecallTheRequestAfterMergeAndCheckInvariantsThen:
// A2: a GcRequest while the PR is open is deferred; PrMerged recalls it and it runs as A1. The
// invariants run at recall time: the proof is re-read (Unknown at request time, Proven at merge).
//
// A2_ClosedUnmerged_Should_KeepTheRequestUntilAbandonReplacesIt:
// A2, closed unmerged: the queued request is not recalled by PrClosedUnmerged (Abandonable still
// defers it); a fresh Abandon archives the task, and the request is then discarded.
//
// A3_PathMissingWithoutProof_Should_RefuseBeforeReleasingTheClaim:
// A3: worktree directory gone, claim present, branch known, proof fails. The invariant is checked
// before Collecting is entered, so ReleaseClaim never runs; the declared violation transition goes
// to GcRefused, which reports and completes back to Merged.
//
// A4_PathMissingWithProof_Should_ReleaseAndDeleteWithoutRemove:
// A4: path missing with proof: release the claim, skip remove and the dirty check, delete the branch.
// Dirty is set so the test locks the skip: CleanTree holds because the path is missing (review M7).
//
// A5_Dirty_Should_RefuseBeforeReleasingTheClaim:
// A5: dirty tree. CleanTree is declared on Collecting, the first state whose substate has an
// irreversible entry, so the refusal comes before ReleaseClaim, as in the code (gc-service 194-201).
//
// UnknownProof_Should_RefuseLikeAFailedProof:
// Unknown never passes: an unknown merge proof refuses like a failed one (node-contract 236-237).
//
// SkipProofWithUnknownRead_Should_RefuseOnProofIsNotUnknown:
// SkipMergeProof (publish and delete): the proof is not required, but an unknown read still refuses.
//
// RefusedThenFixed_Should_CollectOnTheNextRequest:
// A refusal returns to Merged, so a later GcRequest with the facts fixed is accepted.
//
// A6_ForeignClaim_Should_SkipWithoutSideEffects:
// A6: foreign claim: internal Skip, no state change, no side effects (SkipForeignClaim).
//
// A7_WriteAfterCollected_Should_BeDroppedAndReported:
// A7: a progress write after Collected is an outside event: the host raises it and Collected drops
// and reports it (ganda 444: retarget, never recreate the directory). A second gc reports "already gone".
//
// FullLifecycle_Should_HoldTheEarlyRequestUntilMerged:
// The whole lifecycle from Start: a request while in progress survives InProgress -> PrOpen ->
// Merged and is replayed once the PR merges.
//
// AbandonWhileMerged_Should_BeRefusedByState:
// Abandon outside Abandonable is refused by state (task-finish-service.cs 1720).
//
// DeferredRequest_Should_SurviveRestore:
// A deferred request survives a restore: the snapshot carries it, and the next step recalls it.
#endregion

using RamaniExamples;

namespace RamaniMachineTests;

[TestTag("Machine")]
public class WorktreeGcTrace_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<WorktreeGcTrace_Given_>();

  private sealed class StepRecorder : IMachineStepObserver
  {
    public List<MachineStep> Steps { get; } = [];

    public void OnStep(MachineStep machineStep) => Steps.Add(machineStep);
  }

  private static (WorktreeGcMachine Machine, StepRecorder Steps) RestoredIn(GcState gcState, GcCtx contextGcCtx)
  {
    WorktreeGcMachine worktreeGcMachine = new();
    StepRecorder stepsStepRecorder = new();
    worktreeGcMachine.MachineStepObserver = stepsStepRecorder;
    worktreeGcMachine.Restore(gcState, contextGcCtx);
    TraceCoverageScope.Track(worktreeGcMachine);
    return (worktreeGcMachine, stepsStepRecorder);
  }

  public static async Task A1_Normal_Should_ReleaseRemoveDeleteAndCollect()
  {
    GcCtx contextGcCtx = new();
    (WorktreeGcMachine worktreeGcMachine, StepRecorder stepsStepRecorder) = RestoredIn(GcState.Merged, contextGcCtx);

    worktreeGcMachine.Send(new GcRequest());

    contextGcCtx.Log.ShouldBe(["ReleaseClaim", "RemoveWorktree", "DeleteLocalBranch", "entry Collected"]);
    worktreeGcMachine.MachineConfiguration.ActiveStates.ShouldBe(["Collected"]);
    contextGcCtx.ClaimHeld.ShouldBeFalse();
    contextGcCtx.PathPresent.ShouldBeFalse();
    contextGcCtx.BranchExists.ShouldBeFalse();
    MachineStep machineStep = stepsStepRecorder.Steps.ShouldHaveSingleItem();
    machineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Taken);
    machineStep.MachineConfiguration.ActiveStates.ShouldBe(["Collected"]);
    machineStep.Violations.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task A2_Deferral_Should_RecallTheRequestAfterMergeAndCheckInvariantsThen()
  {
    GcCtx contextGcCtx = new() { ProofRead = ProofRead.Unknown };
    (WorktreeGcMachine worktreeGcMachine, StepRecorder stepsStepRecorder) = RestoredIn(GcState.PrOpen, contextGcCtx);

    worktreeGcMachine.Send(new GcRequest());

    worktreeGcMachine.MachineConfiguration.ActiveStates.ShouldBe(["PrOpen"]);
    worktreeGcMachine.Deferred.ShouldHaveSingleItem().ShouldBeOfType<GcRequest>();
    contextGcCtx.Log.ShouldBeEmpty();
    stepsStepRecorder.Steps.ShouldHaveSingleItem().MachineStepOutcome.ShouldBe(MachineStepOutcome.Deferred);

    contextGcCtx.ProofRead = ProofRead.Proven;
    worktreeGcMachine.Send(new PrMerged());

    worktreeGcMachine.MachineConfiguration.ActiveStates.ShouldBe(["Collected"]);
    worktreeGcMachine.Deferred.ShouldBeEmpty();
    contextGcCtx.Log.ShouldBe(["ReleaseClaim", "RemoveWorktree", "DeleteLocalBranch", "entry Collected"]);
    stepsStepRecorder.Steps.Count.ShouldBe(3);
    stepsStepRecorder.Steps[1].Signal.ShouldBeOfType<PrMerged>();
    stepsStepRecorder.Steps[1].MachineConfiguration.ActiveStates.ShouldBe(["Merged"]);
    stepsStepRecorder.Steps[1].Deferred.ShouldHaveSingleItem().ShouldBeOfType<GcRequest>();
    stepsStepRecorder.Steps[2].Signal.ShouldBeOfType<GcRequest>();
    stepsStepRecorder.Steps[2].MachineStepOutcome.ShouldBe(MachineStepOutcome.Taken);
    stepsStepRecorder.Steps[2].Deferred.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task A2_ClosedUnmerged_Should_KeepTheRequestUntilAbandonReplacesIt()
  {
    GcCtx contextGcCtx = new();
    (WorktreeGcMachine worktreeGcMachine, _) = RestoredIn(GcState.PrOpen, contextGcCtx);

    worktreeGcMachine.Send(new GcRequest());
    worktreeGcMachine.Send(new PrClosedUnmerged());

    worktreeGcMachine.MachineConfiguration.ActiveStates.ShouldBe(["Abandonable"]);
    worktreeGcMachine.Deferred.ShouldHaveSingleItem().ShouldBeOfType<GcRequest>();
    contextGcCtx.Log.ShouldBeEmpty();

    worktreeGcMachine.Send(new AbandonRequest());

    worktreeGcMachine.MachineConfiguration.ActiveStates.ShouldBe(["Archived"]);
    worktreeGcMachine.IsCompleted.ShouldBeTrue();
    worktreeGcMachine.Deferred.ShouldBeEmpty();
    contextGcCtx.Log.ShouldBe(["unhandled GcRequest in Archived"]);
    contextGcCtx.ClaimHeld.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task A3_PathMissingWithoutProof_Should_RefuseBeforeReleasingTheClaim()
  {
    GcCtx contextGcCtx = new() { PathPresent = false, ProofRead = ProofRead.Failed };
    (WorktreeGcMachine worktreeGcMachine, StepRecorder stepsStepRecorder) = RestoredIn(GcState.Merged, contextGcCtx);

    worktreeGcMachine.Send(new GcRequest());

    contextGcCtx.Log.ShouldBe
    ([
      "violation Collecting.NoReleaseWithoutProof",
      "refused: worktree missing and branch 'task/123-x' is not proven merged into origin/master",
    ]);
    contextGcCtx.ClaimHeld.ShouldBeTrue();
    contextGcCtx.BranchExists.ShouldBeTrue();
    worktreeGcMachine.MachineConfiguration.ActiveStates.ShouldBe(["Merged"]);
    MachineStep machineStep = stepsStepRecorder.Steps.ShouldHaveSingleItem();
    machineStep.Violations.ShouldBe([new InvariantViolated("Collecting", "NoReleaseWithoutProof")]);
    await Task.CompletedTask;
  }

  public static async Task A4_PathMissingWithProof_Should_ReleaseAndDeleteWithoutRemove()
  {
    GcCtx contextGcCtx = new() { PathPresent = false, Dirty = true };
    (WorktreeGcMachine worktreeGcMachine, _) = RestoredIn(GcState.Merged, contextGcCtx);

    worktreeGcMachine.Send(new GcRequest());

    contextGcCtx.Log.ShouldBe(["ReleaseClaim", "DeleteLocalBranch", "entry Collected"]);
    worktreeGcMachine.MachineConfiguration.ActiveStates.ShouldBe(["Collected"]);
    await Task.CompletedTask;
  }

  public static async Task A5_Dirty_Should_RefuseBeforeReleasingTheClaim()
  {
    GcCtx contextGcCtx = new() { Dirty = true };
    (WorktreeGcMachine worktreeGcMachine, _) = RestoredIn(GcState.Merged, contextGcCtx);

    worktreeGcMachine.Send(new GcRequest());

    contextGcCtx.Log.ShouldBe(["violation Collecting.CleanTree", "refused: worktree has uncommitted changes"]);
    contextGcCtx.ClaimHeld.ShouldBeTrue();
    contextGcCtx.PathPresent.ShouldBeTrue();
    worktreeGcMachine.MachineConfiguration.ActiveStates.ShouldBe(["Merged"]);
    await Task.CompletedTask;
  }

  public static async Task UnknownProof_Should_RefuseLikeAFailedProof()
  {
    GcCtx contextGcCtx = new() { ProofRead = ProofRead.Unknown };
    (WorktreeGcMachine worktreeGcMachine, _) = RestoredIn(GcState.Merged, contextGcCtx);

    worktreeGcMachine.Send(new GcRequest());

    contextGcCtx.Log.ShouldBe(["violation Collecting.NoReleaseWithoutProof", "refused: branch 'task/123-x' is not proven merged into origin/master"]);
    contextGcCtx.ClaimHeld.ShouldBeTrue();
    worktreeGcMachine.MachineConfiguration.ActiveStates.ShouldBe(["Merged"]);
    await Task.CompletedTask;
  }

  public static async Task SkipProofWithUnknownRead_Should_RefuseOnProofIsNotUnknown()
  {
    GcCtx contextGcCtx = new() { ProofRead = ProofRead.Unknown, SkipProof = true };
    (WorktreeGcMachine worktreeGcMachine, _) = RestoredIn(GcState.Merged, contextGcCtx);

    worktreeGcMachine.Send(new GcRequest());

    contextGcCtx.Log.ShouldBe(["violation Collecting.ProofIsNotUnknown", "refused: merge proof is unknown; refusing"]);
    worktreeGcMachine.MachineConfiguration.ActiveStates.ShouldBe(["Merged"]);
    await Task.CompletedTask;
  }

  public static async Task RefusedThenFixed_Should_CollectOnTheNextRequest()
  {
    GcCtx contextGcCtx = new() { Dirty = true };
    (WorktreeGcMachine worktreeGcMachine, _) = RestoredIn(GcState.Merged, contextGcCtx);
    worktreeGcMachine.Send(new GcRequest());
    contextGcCtx.Log.Clear();

    contextGcCtx.Dirty = false;
    worktreeGcMachine.Send(new GcRequest());

    contextGcCtx.Log.ShouldBe(["ReleaseClaim", "RemoveWorktree", "DeleteLocalBranch", "entry Collected"]);
    worktreeGcMachine.MachineConfiguration.ActiveStates.ShouldBe(["Collected"]);
    await Task.CompletedTask;
  }

  public static async Task A6_ForeignClaim_Should_SkipWithoutSideEffects()
  {
    GcCtx contextGcCtx = new() { Foreign = true };
    (WorktreeGcMachine worktreeGcMachine, _) = RestoredIn(GcState.Merged, contextGcCtx);

    worktreeGcMachine.Send(new GcRequest());

    contextGcCtx.Log.ShouldBe(["Skip foreign claim"]);
    worktreeGcMachine.MachineConfiguration.ActiveStates.ShouldBe(["Merged"]);
    contextGcCtx.ClaimHeld.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task A7_WriteAfterCollected_Should_BeDroppedAndReported()
  {
    GcCtx contextGcCtx = new() { PathPresent = false, ClaimHeld = false };
    (WorktreeGcMachine worktreeGcMachine, _) = RestoredIn(GcState.Collected, contextGcCtx);

    worktreeGcMachine.Send(new ProgressWrite("task-123-x/task-work.progress.log"));
    worktreeGcMachine.Send(new GcRequest());

    contextGcCtx.Log.ShouldBe(["dropped write under removed worktree: task-123-x/task-work.progress.log", "already gone"]);
    worktreeGcMachine.MachineConfiguration.ActiveStates.ShouldBe(["Collected"]);
    await Task.CompletedTask;
  }

  public static async Task FullLifecycle_Should_HoldTheEarlyRequestUntilMerged()
  {
    GcCtx contextGcCtx = new();
    WorktreeGcMachine worktreeGcMachine = new();
    TraceCoverageScope.Track(worktreeGcMachine);
    worktreeGcMachine.Start(contextGcCtx);

    worktreeGcMachine.Send(new GcRequest());
    worktreeGcMachine.Send(new PrOpened());
    worktreeGcMachine.Deferred.ShouldHaveSingleItem().ShouldBeOfType<GcRequest>();
    worktreeGcMachine.Send(new PrMerged());

    worktreeGcMachine.MachineConfiguration.ActiveStates.ShouldBe(["Collected"]);
    contextGcCtx.Log.ShouldBe(["ReleaseClaim", "RemoveWorktree", "DeleteLocalBranch", "entry Collected"]);
    await Task.CompletedTask;
  }

  public static async Task AbandonWhileMerged_Should_BeRefusedByState()
  {
    GcCtx contextGcCtx = new();
    (WorktreeGcMachine worktreeGcMachine, _) = RestoredIn(GcState.Merged, contextGcCtx);

    worktreeGcMachine.Send(new AbandonRequest());

    contextGcCtx.Log.ShouldBe(["unhandled AbandonRequest in Merged"]);
    worktreeGcMachine.MachineConfiguration.ActiveStates.ShouldBe(["Merged"]);
    await Task.CompletedTask;
  }

  public static async Task DeferredRequest_Should_SurviveRestore()
  {
    GcCtx contextGcCtx = new();
    (WorktreeGcMachine firstWorktreeGcMachine, _) = RestoredIn(GcState.PrOpen, contextGcCtx);
    firstWorktreeGcMachine.Send(new GcRequest());
    MachineSnapshot machineSnapshot = new(WorktreeGcMachine.DefinitionHash, firstWorktreeGcMachine.MachineConfiguration) { Deferred = firstWorktreeGcMachine.Deferred };

    WorktreeGcMachine secondWorktreeGcMachine = new();
    secondWorktreeGcMachine.Restore(machineSnapshot, contextGcCtx);
    TraceCoverageScope.Track(secondWorktreeGcMachine);
    secondWorktreeGcMachine.Deferred.ShouldHaveSingleItem().ShouldBeOfType<GcRequest>();
    secondWorktreeGcMachine.Send(new PrMerged());

    secondWorktreeGcMachine.MachineConfiguration.ActiveStates.ShouldBe(["Collected"]);
    contextGcCtx.Log.ShouldBe(["ReleaseClaim", "RemoveWorktree", "DeleteLocalBranch", "entry Collected"]);
    await Task.CompletedTask;
  }
}
