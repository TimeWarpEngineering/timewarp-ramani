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

    public void OnStep(MachineStep step) => Steps.Add(step);
  }

  private static MachineConfiguration WalkingIn(params string[] child) =>
    new(Walking, submachines: [new MachineSubmachineSlot("Walking", new MachineConfiguration(child))]);

  private static (StackedTaskSetMachine Machine, StackCtx Context) Started(StackCtx context, string[] log)
  {
    StackedTaskSetMachine machine = new();
    TraceCoverageScope.Track(machine);
    machine.Start(context);
    context.Log.ShouldBe(log);
    return (machine, context);
  }

  private static void Step(StackedTaskSetMachine machine, StackCtx context, ISignal signal, MachineConfiguration configuration, string[] actions)
  {
    context.Log.Clear();
    machine.Send(signal);
    machine.Configuration.ShouldBe(configuration);
    context.Log.ShouldBe(actions);
  }

  private static void ChildCompletes(StackedTaskSetMachine machine, StackCtx context, int id, MachineConfiguration after, string[] afterMerge)
  {
    Step(machine, context, new Answer(Continue.Done), WalkingIn("Running", "Reviewing"), [$"review {id}"]);
    Step(machine, context, new Answer(Continue.Done), WalkingIn("Running", "AwaitingMerge"), [$"open-pr {id}", $"human-merge {id}"]);
    Step
    (
      machine,
      context,
      new MergeApproved(),
      after,
      [$"merge {id} onto feature/x", $"kanban-done {id}", $"gc {id}", .. afterMerge]
    );
  }

  private static (StackedTaskSetMachine Machine, StackCtx Context) TraceOne()
  {
    (StackedTaskSetMachine machine, StackCtx context) = Started
    (
      new StackCtx { Ids = [10, 11, 12] },
      ["walk 10", "claim 10", "land-claim 10", "implement 10"]
    );
    machine.Configuration.ShouldBe(WalkingIn("Running", "Implementing"));

    ChildCompletes(machine, context, 10, WalkingIn("Running", "Implementing"), ["landed 10 on feature/x", "walk 11", "claim 11", "land-claim 11", "implement 11"]);

    Step
    (
      machine,
      context,
      new Answer(Continue.Blocked),
      WalkingIn("Running", "Implementing"),
      ["task-work 11: walk-set parked (blocked). The set continues.", "walk 12", "claim 12", "land-claim 12", "implement 12"]
    );
    context.Parked.ShouldBe([(11, true)]);

    ChildCompletes
    (
      machine,
      context,
      12,
      new MachineConfiguration(["AwaitingMasterMerge"]),
      ["landed 12 on feature/x", "summary landed [10, 12] parked [11]", "master PR [10, 12]"]
    );
    context.Landed.ShouldBe([10, 12]);
    context.Journaled.ShouldBe([10, 11, 12], ignoreOrder: true);
    return (machine, context);
  }

  public static async Task TraceOne_Should_LandTenAndTwelveAndParkElevenBlocked()
  {
    (StackedTaskSetMachine machine, _) = TraceOne();
    machine.State.ShouldBe(SetState.AwaitingMasterMerge);
    machine.Configuration.Submachines.ShouldBeNull();
    await Task.CompletedTask;
  }

  public static async Task TraceTwo_Should_ResumeElevenThroughTheResumeEntryPoint()
  {
    (_, StackCtx first) = TraceOne();
    StackCtx context = new() { Ids = [10, 11, 12] };
    context.Landed.AddRange(first.Landed);
    context.Parked.AddRange(first.Parked);
    context.Journaled.UnionWith(first.Journaled);

    (StackedTaskSetMachine machine, _) = Started(context, ["walk 11", "implement 11"]);
    machine.Configuration.ShouldBe(WalkingIn("Running", "Implementing"));

    ChildCompletes
    (
      machine,
      context,
      11,
      new MachineConfiguration(["AwaitingMasterMerge"]),
      ["landed 11 on feature/x", "summary landed [10, 11, 12] parked []", "master PR [10, 11, 12]"]
    );
    context.Parked.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task MasterMerge_Should_CascadeAndComplete()
  {
    (StackedTaskSetMachine machine, StackCtx context) = TraceOne();
    Step(machine, context, new MasterMerged(), new MachineConfiguration(["Done"]), ["cascade done [10, 12]"]);
    machine.IsCompleted.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task MergeWithheld_Should_ParkTheOnlyChildAndStop()
  {
    (StackedTaskSetMachine machine, StackCtx context) = Started(new StackCtx { Ids = [10] }, ["walk 10", "claim 10", "land-claim 10", "implement 10"]);
    Step(machine, context, new Answer(Continue.Done), WalkingIn("Running", "Reviewing"), ["review 10"]);
    Step(machine, context, new Answer(Continue.Done), WalkingIn("Running", "AwaitingMerge"), ["open-pr 10", "human-merge 10"]);
    Step
    (
      machine,
      context,
      new MergeWithheld(),
      new MachineConfiguration(["Stopped"]),
      ["task-work 10: walk-set parked. The set continues.", "summary landed [] parked [10]"]
    );
    machine.IsCompleted.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task NodeFailedWithFailFast_Should_Stop()
  {
    (StackedTaskSetMachine machine, StackCtx context) = Started(new StackCtx { Ids = [10, 11], FailFast = true }, ["walk 10", "claim 10", "land-claim 10", "implement 10"]);
    Step(machine, context, new Answer(Continue.Done), WalkingIn("Running", "Reviewing"), ["review 10"]);
    Step(machine, context, new NodeFailed("no CI"), new MachineConfiguration(["Stopped"]), ["failed 10: no CI"]);
    context.Parked.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task NodeFailedWithoutFailFast_Should_ParkAndContinue()
  {
    (StackedTaskSetMachine machine, StackCtx context) = Started(new StackCtx { Ids = [10, 11] }, ["walk 10", "claim 10", "land-claim 10", "implement 10"]);
    Step
    (
      machine,
      context,
      new NodeFailed("stale branch"),
      WalkingIn("Running", "Implementing"),
      ["failed 10: stale branch", "task-work 10: walk-set parked. The set continues.", "walk 11", "claim 11", "land-claim 11", "implement 11"]
    );
    await Task.CompletedTask;
  }

  public static async Task UnhandledSignal_Should_BeDiscardedWithoutAStateChange()
  {
    (StackedTaskSetMachine machine, StackCtx context) = Started(new StackCtx { Ids = [10] }, ["walk 10", "claim 10", "land-claim 10", "implement 10"]);
    StepLog steps = new();
    machine.StepObserver = steps;
    TraceCoverageScope.Track(machine);
    Step(machine, context, new MasterMerged(), WalkingIn("Running", "Implementing"), []);
    steps.Steps.ShouldHaveSingleItem().Outcome.ShouldBe(MachineStepOutcome.Ignored);
    await Task.CompletedTask;
  }

  public static async Task Snapshot_Should_RestoreTheChildConfigurationAndContinue()
  {
    (StackedTaskSetMachine first, StackCtx context) = Started(new StackCtx { Ids = [10, 11] }, ["walk 10", "claim 10", "land-claim 10", "implement 10"]);
    StepLog steps = new();
    first.StepObserver = steps;
    TraceCoverageScope.Track(first);
    Step(first, context, new Answer(Continue.Done), WalkingIn("Running", "Reviewing"), ["review 10"]);
    MachineStep journaled = steps.Steps.ShouldHaveSingleItem();
    journaled.Configuration.ShouldBe(WalkingIn("Running", "Reviewing"));

    StackCtx rebuilt = new() { Ids = [10, 11], Index = context.Index };
    rebuilt.Journaled.UnionWith(context.Journaled);
    StackedTaskSetMachine machine = new();
    machine.Restore(new MachineSnapshot(StackedTaskSetMachine.DefinitionHash, journaled.Configuration), rebuilt);
    TraceCoverageScope.Track(machine);
    machine.Configuration.ShouldBe(journaled.Configuration);
    rebuilt.Log.ShouldBeEmpty();

    Step(machine, rebuilt, new Answer(Continue.Done), WalkingIn("Running", "AwaitingMerge"), ["open-pr 10", "human-merge 10"]);
    Step
    (
      machine,
      rebuilt,
      new MergeApproved(),
      WalkingIn("Running", "Implementing"),
      ["merge 10 onto feature/x", "kanban-done 10", "gc 10", "landed 10 on feature/x", "walk 11", "claim 11", "land-claim 11", "implement 11"]
    );
    await Task.CompletedTask;
  }

  public static async Task Snapshot_Should_RefuseAnActiveSubmachineStateWithoutItsSlot()
  {
    StackedTaskSetMachine machine = new();
    MachineSnapshot snapshot = new(StackedTaskSetMachine.DefinitionHash, new MachineConfiguration(Walking));
    Should.Throw<MachineConfigurationNotValidException>(() => machine.Restore(snapshot, new StackCtx { Ids = [10] }))
      .Message.ShouldContain("submachine state 'Walking' is active");
    machine.IsStarted.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Snapshot_Should_RefuseASubmachineConfigurationTheChildDoesNotHave()
  {
    StackedTaskSetMachine machine = new();
    MachineSnapshot snapshot = new(StackedTaskSetMachine.DefinitionHash, WalkingIn("Running", "Walking"));
    Should.Throw<MachineConfigurationNotValidException>(() => machine.Restore(snapshot, new StackCtx { Ids = [10] }));
    machine.IsStarted.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Snapshot_Should_RefuseASlotForAStateThatIsNotActive()
  {
    StackedTaskSetMachine machine = new();
    MachineConfiguration configuration = new(["Summarizing"], submachines: [new MachineSubmachineSlot("Walking", new MachineConfiguration(["Running", "Reviewing"]))]);
    Should.Throw<MachineConfigurationNotValidException>(() => machine.Restore(new MachineSnapshot(StackedTaskSetMachine.DefinitionHash, configuration), new StackCtx { Ids = [10] }))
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
    StateMachineDefinition child = TaskWorkMachine.Definition();
    child.ConnectionPoints.Select(static point => (point.Name, point.Kind)).ShouldBe
    ([
      ("claim", PseudostateKind.EntryPoint),
      ("resume", PseudostateKind.EntryPoint),
      ("done", PseudostateKind.ExitPoint),
      ("parked", PseudostateKind.ExitPoint),
      ("blocked", PseudostateKind.ExitPoint),
      ("failed", PseudostateKind.ExitPoint),
    ]);
    Region top = child.Regions[0];
    top.Outgoing(child.ConnectionPoints[1]).ShouldHaveSingleItem().Target.Name.ShouldBe("Implementing");

    StateMachineDefinition parent = StackedTaskSetMachine.Definition();
    State walking = parent.Regions[0].Subvertices.OfType<State>().First();
    walking.IsSubmachineState.ShouldBeTrue();
    walking.IsSimple.ShouldBeFalse();
    walking.Submachine.ShouldBe(typeof(TaskWorkMachine));
    walking.Connections.Select(static reference => (reference.Name, reference.Kind)).ShouldBe
    ([
      ("claim", PseudostateKind.EntryPoint),
      ("resume", PseudostateKind.EntryPoint),
      ("done", PseudostateKind.ExitPoint),
      ("parked", PseudostateKind.ExitPoint),
      ("blocked", PseudostateKind.ExitPoint),
      ("failed", PseudostateKind.ExitPoint),
    ]);
    walking.Connections[1].Guard.ShouldNotBeNull();
    ConnectionPointReference done = walking.Connections[2];
    parent.Regions[0].Outgoing(done).Select(static transition => transition.Target.Name).ShouldBe(["Walking", "Summarizing"]);
    await Task.CompletedTask;
  }
}
