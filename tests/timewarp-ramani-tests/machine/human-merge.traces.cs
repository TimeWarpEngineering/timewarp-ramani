#region Purpose
// The 060-007 acceptance traces for part B: every trace in example.md "Part B: human-merge gate"
// (B1-B4) runs against the generated HumanMergeMachine (examples/human-merge-machine.cs).
#endregion
#region Design
// The gate parks, the process exits, and a later process restores the machine and sends MergeVerb:
// each "new process" is a snapshot of the configuration (deferred queue included) restored into a new
// machine with a context rebuilt from the host's stores. The resume rule (RootAwaitsHumanMerge) is
// checked on the journal at each prefix, as example B1 asks. The merge tail (Merging -> KanbanDone
// -> LandDone -> Gc -> Finished) is completion transitions, so it runs inside the MergeVerb step.
//
// B1_Normal_Should_ParkThenMergeThroughTheTail:
// B1: the walk reaches the gate (branch pushed), parks; a later MergeVerb runs the whole tail.
//
// B2_EarlySignal_Should_BeDeferredUntilTheGateParks:
// B2: MergeVerb arrives while the walk is still working. It is deferred, not merged mechanically,
// and recalled when the gate parks (after branch-pushed was checked).
//
// B2_EarlySignal_Should_SurviveAProcessExit:
// B2 across processes: the early MergeVerb is in the snapshot, so a later process that reaches the
// gate still merges.
//
// B2_EarlySignalWithUnpushedBranch_Should_NotMerge:
// B2 when branch-pushed fails: the gate refuses, and the early MergeVerb stays unprocessed by the
// merge tail (Refused does not defer it, so it is discarded).
//
// B3_DuplicateSignal_Should_BeDiscardedInFinished:
// B3: a duplicate MergeVerb after Finished: the final state has no transitions; it is reported, not merged again.
//
// B4_WorktreeMissing_Should_RefuseBeforeMerging:
// B4: the claim worktree was removed while the gate was parked, PR not merged. The invariant is
// checked at the start of the MergeVerb step, so Merging's entry never runs: the walk is refused.
//
// B4_WorktreeMissingButMerged_Should_RunTheTailWithoutReclaiming:
// B4 with the PR already merged elsewhere: the guarded violation handler takes the merged tail
// without re-claiming (human-merge-resume.cs 17-20).
#endregion

using RamaniExamples;

namespace RamaniMachineTests;

[TestTag("Machine")]
public class HumanMergeTrace_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<HumanMergeTrace_Given_>();

  private static HumanMergeMachine NewProcess(HumanMergeMachine previous, MergeCtx context)
  {
    MachineSnapshot snapshot = new(HumanMergeMachine.DefinitionHash, previous.Configuration) { Deferred = previous.Deferred };
    HumanMergeMachine machine = new();
    machine.Restore(snapshot, context);
    TraceCoverageScope.Track(machine);
    return machine;
  }

  public static async Task B1_Normal_Should_ParkThenMergeThroughTheTail()
  {
    MergeCtx context = new();
    HumanMergeMachine walk = new();
    TraceCoverageScope.Track(walk);
    walk.Start(context);
    context.RootAwaitsHumanMerge.ShouldBeFalse();

    walk.Send(new WalkReachedGate());

    walk.Configuration.ActiveStates.ShouldBe(["AwaitingHumanMerge"]);
    context.Journal.ShouldBe(["human-merge"]);
    context.RootAwaitsHumanMerge.ShouldBeTrue();

    HumanMergeMachine resume = NewProcess(walk, context);
    context.Log.Clear();
    resume.Send(new MergeVerb());

    context.Log.ShouldBe(["Merge", "MoveDone", "LandKitchen", "Collect"]);
    resume.Configuration.ActiveStates.ShouldBe(["Finished"]);
    resume.IsCompleted.ShouldBeTrue();
    context.Journal.ShouldBe(["human-merge", "gc"]);
    context.RootAwaitsHumanMerge.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task B2_EarlySignal_Should_BeDeferredUntilTheGateParks()
  {
    MergeCtx context = new();
    HumanMergeMachine walk = new();
    TraceCoverageScope.Track(walk);
    walk.Start(context);

    walk.Send(new MergeVerb());

    walk.Configuration.ActiveStates.ShouldBe(["Working"]);
    walk.Deferred.ShouldHaveSingleItem().ShouldBeOfType<MergeVerb>();
    context.Log.ShouldBeEmpty();

    walk.Send(new WalkReachedGate());

    context.Log.ShouldBe(["RecordPark", "Merge", "MoveDone", "LandKitchen", "Collect"]);
    walk.Configuration.ActiveStates.ShouldBe(["Finished"]);
    walk.Deferred.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task B2_EarlySignal_Should_SurviveAProcessExit()
  {
    MergeCtx context = new();
    HumanMergeMachine walk = new();
    TraceCoverageScope.Track(walk);
    walk.Start(context);
    walk.Send(new MergeVerb());

    HumanMergeMachine later = NewProcess(walk, context);
    later.Send(new WalkReachedGate());

    later.Configuration.ActiveStates.ShouldBe(["Finished"]);
    context.Journal.ShouldBe(["human-merge", "gc"]);
    await Task.CompletedTask;
  }

  public static async Task B2_EarlySignalWithUnpushedBranch_Should_NotMerge()
  {
    MergeCtx context = new() { BranchPushed = false };
    HumanMergeMachine walk = new();
    TraceCoverageScope.Track(walk);
    walk.Start(context);
    walk.Send(new MergeVerb());

    walk.Send(new WalkReachedGate());

    walk.Configuration.ActiveStates.ShouldBe(["Refused"]);
    context.Log.ShouldBe(["ReportRefusal", "unhandled MergeVerb in Refused"]);
    context.PrMerged.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task B3_DuplicateSignal_Should_BeDiscardedInFinished()
  {
    MergeCtx context = new();
    HumanMergeMachine walk = new();
    TraceCoverageScope.Track(walk);
    walk.Start(context);
    walk.Send(new WalkReachedGate());
    walk.Send(new MergeVerb());
    context.Log.Clear();

    walk.Send(new MergeVerb());

    context.Log.ShouldBe(["unhandled MergeVerb in Finished"]);
    context.Journal.ShouldBe(["human-merge", "gc"]);
    walk.IsCompleted.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task B4_WorktreeMissing_Should_RefuseBeforeMerging()
  {
    MergeCtx context = new();
    HumanMergeMachine walk = new();
    TraceCoverageScope.Track(walk);
    walk.Start(context);
    walk.Send(new WalkReachedGate());

    MergeCtx rebuilt = new() { ClaimWorktreeExists = false };
    rebuilt.Journal.AddRange(context.Journal);
    HumanMergeMachine resume = NewProcess(walk, rebuilt);
    resume.StepObserver = new Recorder(out List<MachineStep> steps);
    TraceCoverageScope.Track(resume);
    resume.Send(new MergeVerb());

    rebuilt.Log.ShouldBe(["ReportRefusal", "unhandled MergeVerb in Refused"]);
    rebuilt.PrMerged.ShouldBeFalse();
    resume.Configuration.ActiveStates.ShouldBe(["Refused"]);
    steps.ShouldHaveSingleItem().Violations.ShouldBe([new InvariantViolated("AwaitingHumanMerge", "ClaimWorktreeExists")]);
    await Task.CompletedTask;
  }

  public static async Task B4_WorktreeMissingButMerged_Should_RunTheTailWithoutReclaiming()
  {
    MergeCtx context = new();
    HumanMergeMachine walk = new();
    TraceCoverageScope.Track(walk);
    walk.Start(context);
    walk.Send(new WalkReachedGate());

    MergeCtx rebuilt = new() { ClaimWorktreeExists = false, PrMerged = true };
    rebuilt.Journal.AddRange(context.Journal);
    HumanMergeMachine resume = NewProcess(walk, rebuilt);
    resume.Send(new MergeVerb());

    rebuilt.Log.ShouldBe(["merged elsewhere: no re-claim", "Merge", "MoveDone", "LandKitchen", "Collect", "unhandled MergeVerb in Finished"]);
    resume.Configuration.ActiveStates.ShouldBe(["Finished"]);
    rebuilt.Journal.ShouldBe(["human-merge", "gc"]);
    await Task.CompletedTask;
  }

  private sealed class Recorder : IMachineStepObserver
  {
    private readonly List<MachineStep> Steps = [];

    public Recorder(out List<MachineStep> steps)
    {
      steps = Steps;
    }

    public void OnStep(MachineStep step) => Steps.Add(step);
  }
}
