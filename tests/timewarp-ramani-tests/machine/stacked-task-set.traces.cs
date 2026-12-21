#region Purpose
// The 060-009 acceptance traces: example.md's Trace 1 (three children, the second parks blocked, the
// third lands) and Trace 2 (a later resume of the parked child through the resume entry point) run
// against the generated StackedTaskSetMachine and its TaskWorkMachine submachine
// (examples/stacked-task-set-machine.cs), plus the other exit points and a journal round trip.
#endregion
#region Design
// "The traces are the tests." Each step sends one signal to the parent and checks the parent's state,
// the submachine's configuration inside the parent's Configuration (the journaled form), and the
// actions logged in that step, in order. Every entry behavior logs, so a step's log shows the order of
// the submachine's entry, its completion steps, the exit point binding's effect and the next entry.
// Trace step numbers follow example.md; "child completes gc" is the oracle answers and the merge
// approval the host sends (Answer(Done) twice, MergeApproved).
//
// ChildCompletes:
// Answer(Done) from the implementer and the reviewer, then the merge approval: the child walk reaches gc.
//
// TraceOne:
// 1: start, child 10 enters via claim; Claiming completes at once (land-claim) into Implementing.
// 2-3: child 10 exits through done; the parent merges it and re-enters Walking for child 11 via claim.
// 4-5: the implementer answers Blocked; child 11 exits through blocked, the parent parks it and continues.
// 6-8: child 12 lands; no next child, so Summarizing; something landed, so the master PR opens.
//
// TraceTwo_Should_ResumeElevenThroughTheResumeEntryPoint:
// Trace 2: the operator fixes the block and reruns with --resume. The host rebuilds the ledger; 10
// and 12 are skipped (ShouldRewalk false), 11 has a journal, so it enters through resume and the
// claim is not run again.
//
// MergeWithheld_Should_ParkTheOnlyChildAndStop:
// The non-stacked human-merge park: the only child leaves through parked, nothing landed, so the
// walk stops (compute.cs:781-798, WalkParkedException).
//
// NodeFailedWithFailFast_Should_Stop:
// Failed from any node of the child (the composite Running's transition): with FailFast the set stops.
//
// NodeFailedWithoutFailFast_Should_ParkAndContinue:
// Without FailFast the failed child is parked and the next one walks.
//
// UnhandledSignal_Should_BeDiscardedWithoutAStateChange:
// A signal neither machine handles: the submachine answers NotHandled, the parent has no row, and the
// signal is discarded; nothing changes.
//
// Snapshot_Should_RestoreTheChildConfigurationAndContinue:
// The journal stores the step's configuration, which holds the submachine's. A new walk
// restores both from the snapshot, runs no behavior, and continues where the child was.
//
// DefinitionHash_Should_DifferBetweenParentAndChild:
// The parent's definition hash covers the child's: they differ, and both are pinned by the generator.
//
// Definition_Should_BuildTheConnectionPointsAndReferences:
// The same chains build at run time into the UML model: connection points on the child, a submachine
// state with connection point references on the parent, and the ViaExit transitions leaving them.
#endregion

using RamaniExamples;

namespace RamaniMachineTests;

[TestTag("Machine")]
public class StackedTaskSetTrace_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<StackedTaskSetTrace_Given_>();

  private static readonly string[] Walking = ["Walking"];

  private sealed class StepLog : IMachineStepObserver
  {
    public List<MachineStep> Steps { get; } = [];

    public void OnStep(MachineStep machineStep) => Steps.Add(machineStep);
  }

  private static MachineConfiguration WalkingIn(params string[] child) =>
    new(Walking, submachines: [new MachineSubmachineSlot("Walking", new MachineConfiguration(child))]);

  private static (StackedTaskSetMachine Machine, StackCtx Context) Started(StackCtx contextStackCtx, string[] log)
  {
    StackedTaskSetMachine stackedTaskSetMachine = new();
    TraceCoverageScope.Track(stackedTaskSetMachine);
    stackedTaskSetMachine.Start(contextStackCtx);
    contextStackCtx.Log.ShouldBe(log);
    return (stackedTaskSetMachine, contextStackCtx);
  }

  private static void Step(StackedTaskSetMachine stackedTaskSetMachine, StackCtx contextStackCtx, ISignal signal, MachineConfiguration machineConfiguration, string[] actions)
  {
    contextStackCtx.Log.Clear();
    stackedTaskSetMachine.Send(signal);
    stackedTaskSetMachine.MachineConfiguration.ShouldBe(machineConfiguration);
    contextStackCtx.Log.ShouldBe(actions);
  }

  private static void ChildCompletes(StackedTaskSetMachine stackedTaskSetMachine, StackCtx contextStackCtx, int id, MachineConfiguration afterMachineConfiguration, string[] afterMerge)
  {
    Step(stackedTaskSetMachine, contextStackCtx, new Answer(Continue.Done), WalkingIn("Running", "Reviewing"), [$"review {id}"]);
    Step(stackedTaskSetMachine, contextStackCtx, new Answer(Continue.Done), WalkingIn("Running", "AwaitingMerge"), [$"open-pr {id}", $"human-merge {id}"]);
    Step
    (
      stackedTaskSetMachine,
      contextStackCtx,
      new MergeApproved(),
      afterMachineConfiguration,
      [$"merge {id} onto feature/x", $"kanban-done {id}", $"gc {id}", .. afterMerge]
    );
  }

  private static (StackedTaskSetMachine Machine, StackCtx Context) TraceOne()
  {
    (StackedTaskSetMachine stackedTaskSetMachine, StackCtx contextStackCtx) = Started
    (
      new StackCtx { Ids = [10, 11, 12] },
      ["walk 10", "claim 10", "land-claim 10", "implement 10"]
    );
    stackedTaskSetMachine.MachineConfiguration.ShouldBe(WalkingIn("Running", "Implementing"));

    ChildCompletes(stackedTaskSetMachine, contextStackCtx, 10, WalkingIn("Running", "Implementing"), ["landed 10 on feature/x", "walk 11", "claim 11", "land-claim 11", "implement 11"]);

    Step
    (
      stackedTaskSetMachine,
      contextStackCtx,
      new Answer(Continue.Blocked),
      WalkingIn("Running", "Implementing"),
      ["task-work 11: walk-set parked (blocked). The set continues.", "walk 12", "claim 12", "land-claim 12", "implement 12"]
    );
    contextStackCtx.Parked.ShouldBe([(11, true)]);

    ChildCompletes
    (
      stackedTaskSetMachine,
      contextStackCtx,
      12,
      new MachineConfiguration(["AwaitingMasterMerge"]),
      ["landed 12 on feature/x", "summary landed [10, 12] parked [11]", "master PR [10, 12]"]
    );
    contextStackCtx.Landed.ShouldBe([10, 12]);
    contextStackCtx.Journaled.ShouldBe([10, 11, 12], ignoreOrder: true);
    return (stackedTaskSetMachine, contextStackCtx);
  }

  public static async Task TraceOne_Should_LandTenAndTwelveAndParkElevenBlocked()
  {
    (StackedTaskSetMachine stackedTaskSetMachine, _) = TraceOne();
    stackedTaskSetMachine.State.ShouldBe(SetState.AwaitingMasterMerge);
    stackedTaskSetMachine.MachineConfiguration.Submachines.ShouldBeNull();
    await Task.CompletedTask;
  }

  public static async Task TraceTwo_Should_ResumeElevenThroughTheResumeEntryPoint()
  {
    (_, StackCtx firstStackCtx) = TraceOne();
    StackCtx contextStackCtx = new() { Ids = [10, 11, 12] };
    contextStackCtx.Landed.AddRange(firstStackCtx.Landed);
    contextStackCtx.Parked.AddRange(firstStackCtx.Parked);
    contextStackCtx.Journaled.UnionWith(firstStackCtx.Journaled);

    (StackedTaskSetMachine stackedTaskSetMachine, _) = Started(contextStackCtx, ["walk 11", "implement 11"]);
    stackedTaskSetMachine.MachineConfiguration.ShouldBe(WalkingIn("Running", "Implementing"));

    ChildCompletes
    (
      stackedTaskSetMachine,
      contextStackCtx,
      11,
      new MachineConfiguration(["AwaitingMasterMerge"]),
      ["landed 11 on feature/x", "summary landed [10, 11, 12] parked []", "master PR [10, 11, 12]"]
    );
    contextStackCtx.Parked.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task MasterMerge_Should_CascadeAndComplete()
  {
    (StackedTaskSetMachine stackedTaskSetMachine, StackCtx contextStackCtx) = TraceOne();
    Step(stackedTaskSetMachine, contextStackCtx, new MasterMerged(), new MachineConfiguration(["Done"]), ["cascade done [10, 12]"]);
    stackedTaskSetMachine.IsCompleted.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task MergeWithheld_Should_ParkTheOnlyChildAndStop()
  {
    (StackedTaskSetMachine stackedTaskSetMachine, StackCtx contextStackCtx) = Started(new StackCtx { Ids = [10] }, ["walk 10", "claim 10", "land-claim 10", "implement 10"]);
    Step(stackedTaskSetMachine, contextStackCtx, new Answer(Continue.Done), WalkingIn("Running", "Reviewing"), ["review 10"]);
    Step(stackedTaskSetMachine, contextStackCtx, new Answer(Continue.Done), WalkingIn("Running", "AwaitingMerge"), ["open-pr 10", "human-merge 10"]);
    Step
    (
      stackedTaskSetMachine,
      contextStackCtx,
      new MergeWithheld(),
      new MachineConfiguration(["Stopped"]),
      ["task-work 10: walk-set parked. The set continues.", "summary landed [] parked [10]"]
    );
    stackedTaskSetMachine.IsCompleted.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task NodeFailedWithFailFast_Should_Stop()
  {
    (StackedTaskSetMachine stackedTaskSetMachine, StackCtx contextStackCtx) = Started(new StackCtx { Ids = [10, 11], FailFast = true }, ["walk 10", "claim 10", "land-claim 10", "implement 10"]);
    Step(stackedTaskSetMachine, contextStackCtx, new Answer(Continue.Done), WalkingIn("Running", "Reviewing"), ["review 10"]);
    Step(stackedTaskSetMachine, contextStackCtx, new NodeFailed("no CI"), new MachineConfiguration(["Stopped"]), ["failed 10: no CI"]);
    contextStackCtx.Parked.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task NodeFailedWithoutFailFast_Should_ParkAndContinue()
  {
    (StackedTaskSetMachine stackedTaskSetMachine, StackCtx contextStackCtx) = Started(new StackCtx { Ids = [10, 11] }, ["walk 10", "claim 10", "land-claim 10", "implement 10"]);
    Step
    (
      stackedTaskSetMachine,
      contextStackCtx,
      new NodeFailed("stale branch"),
      WalkingIn("Running", "Implementing"),
      ["failed 10: stale branch", "task-work 10: walk-set parked. The set continues.", "walk 11", "claim 11", "land-claim 11", "implement 11"]
    );
    await Task.CompletedTask;
  }

  public static async Task UnhandledSignal_Should_BeDiscardedWithoutAStateChange()
  {
    (StackedTaskSetMachine stackedTaskSetMachine, StackCtx contextStackCtx) = Started(new StackCtx { Ids = [10] }, ["walk 10", "claim 10", "land-claim 10", "implement 10"]);
    StepLog stepsStepLog = new();
    stackedTaskSetMachine.MachineStepObserver = stepsStepLog;
    TraceCoverageScope.Track(stackedTaskSetMachine);
    Step(stackedTaskSetMachine, contextStackCtx, new MasterMerged(), WalkingIn("Running", "Implementing"), []);
    stepsStepLog.Steps.ShouldHaveSingleItem().MachineStepOutcome.ShouldBe(MachineStepOutcome.Ignored);
    await Task.CompletedTask;
  }

  public static async Task Snapshot_Should_RestoreTheChildConfigurationAndContinue()
  {
    (StackedTaskSetMachine firstStackedTaskSetMachine, StackCtx contextStackCtx) = Started(new StackCtx { Ids = [10, 11] }, ["walk 10", "claim 10", "land-claim 10", "implement 10"]);
    StepLog stepsStepLog = new();
    firstStackedTaskSetMachine.MachineStepObserver = stepsStepLog;
    TraceCoverageScope.Track(firstStackedTaskSetMachine);
    Step(firstStackedTaskSetMachine, contextStackCtx, new Answer(Continue.Done), WalkingIn("Running", "Reviewing"), ["review 10"]);
    MachineStep journaledMachineStep = stepsStepLog.Steps.ShouldHaveSingleItem();
    journaledMachineStep.MachineConfiguration.ShouldBe(WalkingIn("Running", "Reviewing"));

    StackCtx rebuiltStackCtx = new() { Ids = [10, 11], Index = contextStackCtx.Index };
    rebuiltStackCtx.Journaled.UnionWith(contextStackCtx.Journaled);
    StackedTaskSetMachine stackedTaskSetMachine = new();
    stackedTaskSetMachine.Restore(new MachineSnapshot(StackedTaskSetMachine.DefinitionHash, journaledMachineStep.MachineConfiguration), rebuiltStackCtx);
    TraceCoverageScope.Track(stackedTaskSetMachine);
    stackedTaskSetMachine.MachineConfiguration.ShouldBe(journaledMachineStep.MachineConfiguration);
    rebuiltStackCtx.Log.ShouldBeEmpty();

    Step(stackedTaskSetMachine, rebuiltStackCtx, new Answer(Continue.Done), WalkingIn("Running", "AwaitingMerge"), ["open-pr 10", "human-merge 10"]);
    Step
    (
      stackedTaskSetMachine,
      rebuiltStackCtx,
      new MergeApproved(),
      WalkingIn("Running", "Implementing"),
      ["merge 10 onto feature/x", "kanban-done 10", "gc 10", "landed 10 on feature/x", "walk 11", "claim 11", "land-claim 11", "implement 11"]
    );
    await Task.CompletedTask;
  }

  public static async Task Snapshot_Should_RefuseAnActiveSubmachineStateWithoutItsSlot()
  {
    StackedTaskSetMachine stackedTaskSetMachine = new();
    MachineSnapshot machineSnapshot = new(StackedTaskSetMachine.DefinitionHash, new MachineConfiguration(Walking));
    Should.Throw<MachineConfigurationNotValidException>(() => stackedTaskSetMachine.Restore(machineSnapshot, new StackCtx { Ids = [10] }))
      .Message.ShouldContain("submachine state 'Walking' is active");
    stackedTaskSetMachine.IsStarted.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Snapshot_Should_RefuseASubmachineConfigurationTheChildDoesNotHave()
  {
    StackedTaskSetMachine stackedTaskSetMachine = new();
    MachineSnapshot machineSnapshot = new(StackedTaskSetMachine.DefinitionHash, WalkingIn("Running", "Walking"));
    Should.Throw<MachineConfigurationNotValidException>(() => stackedTaskSetMachine.Restore(machineSnapshot, new StackCtx { Ids = [10] }));
    stackedTaskSetMachine.IsStarted.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Snapshot_Should_RefuseASlotForAStateThatIsNotActive()
  {
    StackedTaskSetMachine stackedTaskSetMachine = new();
    MachineConfiguration machineConfiguration = new(["Summarizing"], submachines: [new MachineSubmachineSlot("Walking", new MachineConfiguration(["Running", "Reviewing"]))]);
    Should.Throw<MachineConfigurationNotValidException>(() => stackedTaskSetMachine.Restore(new MachineSnapshot(StackedTaskSetMachine.DefinitionHash, machineConfiguration), new StackCtx { Ids = [10] }))
      .Message.ShouldContain("'Walking' is not an active submachine state");
    await Task.CompletedTask;
  }

  public static async Task DefinitionHash_Should_DifferBetweenParentAndChild()
  {
    StackedTaskSetMachine.DefinitionHash.ShouldNotBe(TaskWorkMachine.DefinitionHash);
    StackedTaskSetMachine.DefinitionHash.Length.ShouldBe(64);
    await Task.CompletedTask;
  }

  public static async Task Definition_Should_BuildTheConnectionPointsAndReferences()
  {
    StateMachineDefinition childStateMachineDefinition = TaskWorkMachine.Definition();
    childStateMachineDefinition.ConnectionPoints.Select(static pointPseudostate => (pointPseudostate.Name, pointPseudostate.PseudostateKind)).ShouldBe
    ([
      ("claim", PseudostateKind.EntryPoint),
      ("resume", PseudostateKind.EntryPoint),
      ("done", PseudostateKind.ExitPoint),
      ("parked", PseudostateKind.ExitPoint),
      ("blocked", PseudostateKind.ExitPoint),
      ("failed", PseudostateKind.ExitPoint),
    ]);
    Region topRegion = childStateMachineDefinition.Regions[0];
    topRegion.Outgoing(childStateMachineDefinition.ConnectionPoints[1]).ShouldHaveSingleItem().TargetVertex.Name.ShouldBe("Implementing");

    StateMachineDefinition parentStateMachineDefinition = StackedTaskSetMachine.Definition();
    State walkingState = parentStateMachineDefinition.Regions[0].Subvertices.OfType<State>().First();
    walkingState.IsSubmachineState.ShouldBeTrue();
    walkingState.IsSimple.ShouldBeFalse();
    walkingState.SubmachineType.ShouldBe(typeof(TaskWorkMachine));
    walkingState.Connections.Select(static connectionPointReference => (connectionPointReference.Name, connectionPointReference.PseudostateKind)).ShouldBe
    ([
      ("claim", PseudostateKind.EntryPoint),
      ("resume", PseudostateKind.EntryPoint),
      ("done", PseudostateKind.ExitPoint),
      ("parked", PseudostateKind.ExitPoint),
      ("blocked", PseudostateKind.ExitPoint),
      ("failed", PseudostateKind.ExitPoint),
    ]);
    walkingState.Connections[1].GuardDelegate.ShouldNotBeNull();
    ConnectionPointReference doneConnectionPointReference = walkingState.Connections[2];
    parentStateMachineDefinition.Regions[0].Outgoing(doneConnectionPointReference).Select(static transition => transition.TargetVertex.Name).ShouldBe(["Walking", "Summarizing"]);
    await Task.CompletedTask;
  }
}
