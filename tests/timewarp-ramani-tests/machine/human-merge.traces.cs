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

  private static HumanMergeMachine NewProcess(HumanMergeMachine previousHumanMergeMachine, MergeCtx contextMergeCtx)
  {
    MachineSnapshot machineSnapshot = new(HumanMergeMachine.DefinitionHash, previousHumanMergeMachine.MachineConfiguration) { Deferred = previousHumanMergeMachine.Deferred };
    HumanMergeMachine humanMergeMachine = new();
    humanMergeMachine.Restore(machineSnapshot, contextMergeCtx);
    TraceCoverageScope.Track(humanMergeMachine);
    return humanMergeMachine;
  }

  public static async Task B1_Normal_Should_ParkThenMergeThroughTheTail()
  {
    MergeCtx contextMergeCtx = new();
    HumanMergeMachine walkHumanMergeMachine = new();
    TraceCoverageScope.Track(walkHumanMergeMachine);
    walkHumanMergeMachine.Start(contextMergeCtx);
    contextMergeCtx.RootAwaitsHumanMerge.ShouldBeFalse();

    walkHumanMergeMachine.Send(new WalkReachedGate());

    walkHumanMergeMachine.MachineConfiguration.ActiveStates.ShouldBe(["AwaitingHumanMerge"]);
    contextMergeCtx.Journal.ShouldBe(["human-merge"]);
    contextMergeCtx.RootAwaitsHumanMerge.ShouldBeTrue();

    HumanMergeMachine resumeHumanMergeMachine = NewProcess(walkHumanMergeMachine, contextMergeCtx);
    contextMergeCtx.Log.Clear();
    resumeHumanMergeMachine.Send(new MergeVerb());

    contextMergeCtx.Log.ShouldBe(["Merge", "MoveDone", "LandKitchen", "Collect"]);
    resumeHumanMergeMachine.MachineConfiguration.ActiveStates.ShouldBe(["Finished"]);
    resumeHumanMergeMachine.IsCompleted.ShouldBeTrue();
    contextMergeCtx.Journal.ShouldBe(["human-merge", "gc"]);
    contextMergeCtx.RootAwaitsHumanMerge.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task B2_EarlySignal_Should_BeDeferredUntilTheGateParks()
  {
    MergeCtx contextMergeCtx = new();
    HumanMergeMachine walkHumanMergeMachine = new();
    TraceCoverageScope.Track(walkHumanMergeMachine);
    walkHumanMergeMachine.Start(contextMergeCtx);

    walkHumanMergeMachine.Send(new MergeVerb());

    walkHumanMergeMachine.MachineConfiguration.ActiveStates.ShouldBe(["Working"]);
    walkHumanMergeMachine.Deferred.ShouldHaveSingleItem().ShouldBeOfType<MergeVerb>();
    contextMergeCtx.Log.ShouldBeEmpty();

    walkHumanMergeMachine.Send(new WalkReachedGate());

    contextMergeCtx.Log.ShouldBe(["RecordPark", "Merge", "MoveDone", "LandKitchen", "Collect"]);
    walkHumanMergeMachine.MachineConfiguration.ActiveStates.ShouldBe(["Finished"]);
    walkHumanMergeMachine.Deferred.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task B2_EarlySignal_Should_SurviveAProcessExit()
  {
    MergeCtx contextMergeCtx = new();
    HumanMergeMachine walkHumanMergeMachine = new();
    TraceCoverageScope.Track(walkHumanMergeMachine);
    walkHumanMergeMachine.Start(contextMergeCtx);
    walkHumanMergeMachine.Send(new MergeVerb());

    HumanMergeMachine laterHumanMergeMachine = NewProcess(walkHumanMergeMachine, contextMergeCtx);
    laterHumanMergeMachine.Send(new WalkReachedGate());

    laterHumanMergeMachine.MachineConfiguration.ActiveStates.ShouldBe(["Finished"]);
    contextMergeCtx.Journal.ShouldBe(["human-merge", "gc"]);
    await Task.CompletedTask;
  }

  public static async Task B2_EarlySignalWithUnpushedBranch_Should_NotMerge()
  {
    MergeCtx contextMergeCtx = new() { BranchPushed = false };
    HumanMergeMachine walkHumanMergeMachine = new();
    TraceCoverageScope.Track(walkHumanMergeMachine);
    walkHumanMergeMachine.Start(contextMergeCtx);
    walkHumanMergeMachine.Send(new MergeVerb());

    walkHumanMergeMachine.Send(new WalkReachedGate());

    walkHumanMergeMachine.MachineConfiguration.ActiveStates.ShouldBe(["Refused"]);
    contextMergeCtx.Log.ShouldBe(["ReportRefusal", "unhandled MergeVerb in Refused"]);
    contextMergeCtx.PrMerged.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task B3_DuplicateSignal_Should_BeDiscardedInFinished()
  {
    MergeCtx contextMergeCtx = new();
    HumanMergeMachine walkHumanMergeMachine = new();
    TraceCoverageScope.Track(walkHumanMergeMachine);
    walkHumanMergeMachine.Start(contextMergeCtx);
    walkHumanMergeMachine.Send(new WalkReachedGate());
    walkHumanMergeMachine.Send(new MergeVerb());
    contextMergeCtx.Log.Clear();

    walkHumanMergeMachine.Send(new MergeVerb());

    contextMergeCtx.Log.ShouldBe(["unhandled MergeVerb in Finished"]);
    contextMergeCtx.Journal.ShouldBe(["human-merge", "gc"]);
    walkHumanMergeMachine.IsCompleted.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task B4_WorktreeMissing_Should_RefuseBeforeMerging()
  {
    MergeCtx contextMergeCtx = new();
    HumanMergeMachine walkHumanMergeMachine = new();
    TraceCoverageScope.Track(walkHumanMergeMachine);
    walkHumanMergeMachine.Start(contextMergeCtx);
    walkHumanMergeMachine.Send(new WalkReachedGate());

    MergeCtx rebuiltMergeCtx = new() { ClaimWorktreeExists = false };
    rebuiltMergeCtx.Journal.AddRange(contextMergeCtx.Journal);
    HumanMergeMachine resumeHumanMergeMachine = NewProcess(walkHumanMergeMachine, rebuiltMergeCtx);
    resumeHumanMergeMachine.MachineStepObserver = new Recorder(out List<MachineStep> steps);
    TraceCoverageScope.Track(resumeHumanMergeMachine);
    resumeHumanMergeMachine.Send(new MergeVerb());

    rebuiltMergeCtx.Log.ShouldBe(["ReportRefusal", "unhandled MergeVerb in Refused"]);
    rebuiltMergeCtx.PrMerged.ShouldBeFalse();
    resumeHumanMergeMachine.MachineConfiguration.ActiveStates.ShouldBe(["Refused"]);
    steps.ShouldHaveSingleItem().Violations.ShouldBe([new InvariantViolated("AwaitingHumanMerge", "ClaimWorktreeExists")]);
    await Task.CompletedTask;
  }

  public static async Task B4_WorktreeMissingButMerged_Should_RunTheTailWithoutReclaiming()
  {
    MergeCtx contextMergeCtx = new();
    HumanMergeMachine walkHumanMergeMachine = new();
    TraceCoverageScope.Track(walkHumanMergeMachine);
    walkHumanMergeMachine.Start(contextMergeCtx);
    walkHumanMergeMachine.Send(new WalkReachedGate());

    MergeCtx rebuiltMergeCtx = new() { ClaimWorktreeExists = false, PrMerged = true };
    rebuiltMergeCtx.Journal.AddRange(contextMergeCtx.Journal);
    HumanMergeMachine resumeHumanMergeMachine = NewProcess(walkHumanMergeMachine, rebuiltMergeCtx);
    resumeHumanMergeMachine.Send(new MergeVerb());

    rebuiltMergeCtx.Log.ShouldBe(["merged elsewhere: no re-claim", "Merge", "MoveDone", "LandKitchen", "Collect", "unhandled MergeVerb in Finished"]);
    resumeHumanMergeMachine.MachineConfiguration.ActiveStates.ShouldBe(["Finished"]);
    rebuiltMergeCtx.Journal.ShouldBe(["human-merge", "gc"]);
    await Task.CompletedTask;
  }

  private sealed class Recorder : IMachineStepObserver
  {
    private readonly List<MachineStep> Steps = [];

    public Recorder(out List<MachineStep> steps)
    {
      steps = Steps;
    }

    public void OnStep(MachineStep machineStep) => Steps.Add(machineStep);
  }
}
