#region Purpose
// The 060-002 acceptance traces: every trace in example.md (d) runs against the generated
// TaskPhaseMachine (examples/task-phase-machine.cs), one test per trace.
#endregion
#region Design
// "The traces are the tests" (task 060-002). Each step sends one signal and checks the state after.
// A "(no row ..., discarded)" step must leave the state unchanged and reach the OnUnhandled hook,
// which records the state and the signals legal there. Traces that start elsewhere than Backlog
// ("Done", "Archived", "PrOpen (restored)") use Restore, as the example says.
//
// Trace5_Should_CollectThenDiscardMoveInProgressThenArchive:
// Ganda: `Collected + move:in-progress` refuses with "Legal command: ganda kanban archive <id>."
#endregion

using RamaniExamples;

namespace RamaniMachineTests;

[TestTag("Machine")]
public class TaskPhaseTrace_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<TaskPhaseTrace_Given_>();

  private static (TaskPhaseMachine Machine, TaskContext Context) Started()
  {
    TaskPhaseMachine machine = new();
    TaskContext context = new();
    TraceCoverageScope.Track(machine);
    machine.Start(context);
    machine.State.ShouldBe(TaskPhase.Backlog);
    return (machine, context);
  }

  private static (TaskPhaseMachine Machine, TaskContext Context) Restored(TaskPhase phase)
  {
    TaskPhaseMachine machine = new();
    TaskContext context = new();
    machine.Restore(phase, context);
    TraceCoverageScope.Track(machine);
    machine.State.ShouldBe(phase);
    return (machine, context);
  }

  private static void Step(TaskPhaseMachine machine, ISignal signal, TaskPhase expected)
  {
    machine.Send(signal);
    machine.State.ShouldBe(expected);
  }

  public static async Task Trace1_Should_MoveBacklogToDoClaimInProgressArchived()
  {
    (TaskPhaseMachine machine, TaskContext context) = Started();

    Step(machine, new MoveToDo(), TaskPhase.ToDo);
    Step(machine, new Claim(), TaskPhase.Claimed);
    Step(machine, new MoveInProgress(), TaskPhase.InProgress);
    context.Log.ShouldBe(["write in-progress column"]);
    machine.IsCompleted.ShouldBeFalse();
    Step(machine, new Archive(), TaskPhase.Archived);

    machine.IsCompleted.ShouldBeTrue();
    machine.Discarded.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace2_Should_ClaimThenReleaseBackToBacklog()
  {
    (TaskPhaseMachine machine, _) = Started();

    Step(machine, new Claim(), TaskPhase.Claimed);
    Step(machine, new MoveToDo(), TaskPhase.ToDo);
    Step(machine, new MoveBacklog(), TaskPhase.Backlog);

    machine.Discarded.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace3_Should_DiscardMoveInProgressFromBacklogAndToDo()
  {
    (TaskPhaseMachine machine, TaskContext context) = Started();

    Step(machine, new MoveInProgress(), TaskPhase.Backlog);
    Step(machine, new MoveToDo(), TaskPhase.ToDo);
    Step(machine, new MoveInProgress(), TaskPhase.ToDo);

    machine.Discarded.ShouldBe
    ([
      "Backlog + MoveInProgress (legal: MoveToDo, Claim, Archive)",
      "ToDo + MoveInProgress (legal: MoveBacklog, Claim, Archive)",
    ]);
    context.Log.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace4_Should_DiscardASecondClaim()
  {
    (TaskPhaseMachine machine, _) = Started();

    Step(machine, new Claim(), TaskPhase.Claimed);
    Step(machine, new Claim(), TaskPhase.Claimed);

    machine.Discarded.ShouldBe(["Claimed + Claim (legal: MoveBacklog, MoveToDo, MoveInProgress, Archive)"]);
    await Task.CompletedTask;
  }

  public static async Task Trace5_Should_CollectThenDiscardMoveInProgressThenArchive()
  {
    (TaskPhaseMachine machine, TaskContext context) = Restored(TaskPhase.Done);

    Step(machine, new Collect(), TaskPhase.Collected);
    context.Log.ShouldBe(["release claim and remove worktree"]);
    Step(machine, new MoveInProgress(), TaskPhase.Collected);
    Step(machine, new Archive(), TaskPhase.Archived);

    machine.Discarded.ShouldBe(["Collected + MoveInProgress (legal: Archive)"]);
    machine.IsCompleted.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task Trace6_Should_DiscardEverySignalOnceArchived()
  {
    (TaskPhaseMachine machine, _) = Restored(TaskPhase.Archived);
    machine.IsCompleted.ShouldBeTrue();

    Step(machine, new MoveToDo(), TaskPhase.Archived);

    machine.Discarded.ShouldBe(["Archived + MoveToDo (legal: )"]);
    await Task.CompletedTask;
  }

  public static async Task Trace7_Should_MoveRestoredPrOpenToInProgress()
  {
    (TaskPhaseMachine machine, TaskContext context) = Restored(TaskPhase.PrOpen);

    Step(machine, new MoveInProgress(), TaskPhase.InProgress);

    context.Log.ShouldBe(["write in-progress column"]);
    machine.Discarded.ShouldBeEmpty();
    await Task.CompletedTask;
  }
}
