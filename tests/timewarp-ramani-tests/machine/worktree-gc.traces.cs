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

    public void OnStep(MachineStep step) => Steps.Add(step);
  }

  private static (WorktreeGcMachine Machine, StepRecorder Steps) RestoredIn(GcState state, GcCtx context)
  {
    WorktreeGcMachine machine = new();
    StepRecorder steps = new();
    machine.StepObserver = steps;
    machine.Restore(state, context);
    TraceCoverageScope.Track(machine);
    return (machine, steps);
  }

  public static async Task A1_Normal_Should_ReleaseRemoveDeleteAndCollect()
  {
    GcCtx context = new();
    (WorktreeGcMachine machine, StepRecorder steps) = RestoredIn(GcState.Merged, context);

    machine.Send(new GcRequest());

    context.Log.ShouldBe(["ReleaseClaim", "RemoveWorktree", "DeleteLocalBranch", "entry Collected"]);
    machine.Configuration.ActiveStates.ShouldBe(["Collected"]);
    context.ClaimHeld.ShouldBeFalse();
    context.PathPresent.ShouldBeFalse();
    context.BranchExists.ShouldBeFalse();
    MachineStep step = steps.Steps.ShouldHaveSingleItem();
    step.Outcome.ShouldBe(MachineStepOutcome.Taken);
    step.Configuration.ActiveStates.ShouldBe(["Collected"]);
    step.Violations.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task A2_Deferral_Should_RecallTheRequestAfterMergeAndCheckInvariantsThen()
  {
    GcCtx context = new() { Proof = ProofRead.Unknown };
    (WorktreeGcMachine machine, StepRecorder steps) = RestoredIn(GcState.PrOpen, context);

    machine.Send(new GcRequest());

    machine.Configuration.ActiveStates.ShouldBe(["PrOpen"]);
    machine.Deferred.ShouldHaveSingleItem().ShouldBeOfType<GcRequest>();
    context.Log.ShouldBeEmpty();
    steps.Steps.ShouldHaveSingleItem().Outcome.ShouldBe(MachineStepOutcome.Deferred);

    context.Proof = ProofRead.Proven;
    machine.Send(new PrMerged());

    machine.Configuration.ActiveStates.ShouldBe(["Collected"]);
    machine.Deferred.ShouldBeEmpty();
    context.Log.ShouldBe(["ReleaseClaim", "RemoveWorktree", "DeleteLocalBranch", "entry Collected"]);
    steps.Steps.Count.ShouldBe(3);
    steps.Steps[1].Signal.ShouldBeOfType<PrMerged>();
    steps.Steps[1].Configuration.ActiveStates.ShouldBe(["Merged"]);
    steps.Steps[1].Deferred.ShouldHaveSingleItem().ShouldBeOfType<GcRequest>();
    steps.Steps[2].Signal.ShouldBeOfType<GcRequest>();
    steps.Steps[2].Outcome.ShouldBe(MachineStepOutcome.Taken);
    steps.Steps[2].Deferred.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task A2_ClosedUnmerged_Should_KeepTheRequestUntilAbandonReplacesIt()
  {
    GcCtx context = new();
    (WorktreeGcMachine machine, _) = RestoredIn(GcState.PrOpen, context);

    machine.Send(new GcRequest());
    machine.Send(new PrClosedUnmerged());

    machine.Configuration.ActiveStates.ShouldBe(["Abandonable"]);
    machine.Deferred.ShouldHaveSingleItem().ShouldBeOfType<GcRequest>();
    context.Log.ShouldBeEmpty();

    machine.Send(new AbandonRequest());

    machine.Configuration.ActiveStates.ShouldBe(["Archived"]);
    machine.IsCompleted.ShouldBeTrue();
    machine.Deferred.ShouldBeEmpty();
    context.Log.ShouldBe(["unhandled GcRequest in Archived"]);
    context.ClaimHeld.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task A3_PathMissingWithoutProof_Should_RefuseBeforeReleasingTheClaim()
  {
    GcCtx context = new() { PathPresent = false, Proof = ProofRead.Failed };
    (WorktreeGcMachine machine, StepRecorder steps) = RestoredIn(GcState.Merged, context);

    machine.Send(new GcRequest());

    context.Log.ShouldBe
    ([
      "violation Collecting.NoReleaseWithoutProof",
      "refused: worktree missing and branch 'task/123-x' is not proven merged into origin/master",
    ]);
    context.ClaimHeld.ShouldBeTrue();
    context.BranchExists.ShouldBeTrue();
    machine.Configuration.ActiveStates.ShouldBe(["Merged"]);
    MachineStep step = steps.Steps.ShouldHaveSingleItem();
    step.Violations.ShouldBe([new InvariantViolated("Collecting", "NoReleaseWithoutProof")]);
    await Task.CompletedTask;
  }

  public static async Task A4_PathMissingWithProof_Should_ReleaseAndDeleteWithoutRemove()
  {
    GcCtx context = new() { PathPresent = false, Dirty = true };
    (WorktreeGcMachine machine, _) = RestoredIn(GcState.Merged, context);

    machine.Send(new GcRequest());

    context.Log.ShouldBe(["ReleaseClaim", "DeleteLocalBranch", "entry Collected"]);
    machine.Configuration.ActiveStates.ShouldBe(["Collected"]);
    await Task.CompletedTask;
  }

  public static async Task A5_Dirty_Should_RefuseBeforeReleasingTheClaim()
  {
    GcCtx context = new() { Dirty = true };
    (WorktreeGcMachine machine, _) = RestoredIn(GcState.Merged, context);

    machine.Send(new GcRequest());

    context.Log.ShouldBe(["violation Collecting.CleanTree", "refused: worktree has uncommitted changes"]);
    context.ClaimHeld.ShouldBeTrue();
    context.PathPresent.ShouldBeTrue();
    machine.Configuration.ActiveStates.ShouldBe(["Merged"]);
    await Task.CompletedTask;
  }

  public static async Task UnknownProof_Should_RefuseLikeAFailedProof()
  {
    GcCtx context = new() { Proof = ProofRead.Unknown };
    (WorktreeGcMachine machine, _) = RestoredIn(GcState.Merged, context);

    machine.Send(new GcRequest());

    context.Log.ShouldBe(["violation Collecting.NoReleaseWithoutProof", "refused: branch 'task/123-x' is not proven merged into origin/master"]);
    context.ClaimHeld.ShouldBeTrue();
    machine.Configuration.ActiveStates.ShouldBe(["Merged"]);
    await Task.CompletedTask;
  }

  public static async Task SkipProofWithUnknownRead_Should_RefuseOnProofIsNotUnknown()
  {
    GcCtx context = new() { Proof = ProofRead.Unknown, SkipProof = true };
    (WorktreeGcMachine machine, _) = RestoredIn(GcState.Merged, context);

    machine.Send(new GcRequest());

    context.Log.ShouldBe(["violation Collecting.ProofIsNotUnknown", "refused: merge proof is unknown; refusing"]);
    machine.Configuration.ActiveStates.ShouldBe(["Merged"]);
    await Task.CompletedTask;
  }

  public static async Task RefusedThenFixed_Should_CollectOnTheNextRequest()
  {
    GcCtx context = new() { Dirty = true };
    (WorktreeGcMachine machine, _) = RestoredIn(GcState.Merged, context);
    machine.Send(new GcRequest());
    context.Log.Clear();

    context.Dirty = false;
    machine.Send(new GcRequest());

    context.Log.ShouldBe(["ReleaseClaim", "RemoveWorktree", "DeleteLocalBranch", "entry Collected"]);
    machine.Configuration.ActiveStates.ShouldBe(["Collected"]);
    await Task.CompletedTask;
  }

  public static async Task A6_ForeignClaim_Should_SkipWithoutSideEffects()
  {
    GcCtx context = new() { Foreign = true };
    (WorktreeGcMachine machine, _) = RestoredIn(GcState.Merged, context);

    machine.Send(new GcRequest());

    context.Log.ShouldBe(["Skip foreign claim"]);
    machine.Configuration.ActiveStates.ShouldBe(["Merged"]);
    context.ClaimHeld.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task A7_WriteAfterCollected_Should_BeDroppedAndReported()
  {
    GcCtx context = new() { PathPresent = false, ClaimHeld = false };
    (WorktreeGcMachine machine, _) = RestoredIn(GcState.Collected, context);

    machine.Send(new ProgressWrite("task-123-x/task-work.progress.log"));
    machine.Send(new GcRequest());

    context.Log.ShouldBe(["dropped write under removed worktree: task-123-x/task-work.progress.log", "already gone"]);
    machine.Configuration.ActiveStates.ShouldBe(["Collected"]);
    await Task.CompletedTask;
  }

  public static async Task FullLifecycle_Should_HoldTheEarlyRequestUntilMerged()
  {
    GcCtx context = new();
    WorktreeGcMachine machine = new();
    TraceCoverageScope.Track(machine);
    machine.Start(context);

    machine.Send(new GcRequest());
    machine.Send(new PrOpened());
    machine.Deferred.ShouldHaveSingleItem().ShouldBeOfType<GcRequest>();
    machine.Send(new PrMerged());

    machine.Configuration.ActiveStates.ShouldBe(["Collected"]);
    context.Log.ShouldBe(["ReleaseClaim", "RemoveWorktree", "DeleteLocalBranch", "entry Collected"]);
    await Task.CompletedTask;
  }

  public static async Task AbandonWhileMerged_Should_BeRefusedByState()
  {
    GcCtx context = new();
    (WorktreeGcMachine machine, _) = RestoredIn(GcState.Merged, context);

    machine.Send(new AbandonRequest());

    context.Log.ShouldBe(["unhandled AbandonRequest in Merged"]);
    machine.Configuration.ActiveStates.ShouldBe(["Merged"]);
    await Task.CompletedTask;
  }

  public static async Task DeferredRequest_Should_SurviveRestore()
  {
    GcCtx context = new();
    (WorktreeGcMachine first, _) = RestoredIn(GcState.PrOpen, context);
    first.Send(new GcRequest());
    MachineSnapshot snapshot = new(WorktreeGcMachine.DefinitionHash, first.Configuration) { Deferred = first.Deferred };

    WorktreeGcMachine second = new();
    second.Restore(snapshot, context);
    TraceCoverageScope.Track(second);
    second.Deferred.ShouldHaveSingleItem().ShouldBeOfType<GcRequest>();
    second.Send(new PrMerged());

    second.Configuration.ActiveStates.ShouldBe(["Collected"]);
    context.Log.ShouldBe(["ReleaseClaim", "RemoveWorktree", "DeleteLocalBranch", "entry Collected"]);
    await Task.CompletedTask;
  }
}
