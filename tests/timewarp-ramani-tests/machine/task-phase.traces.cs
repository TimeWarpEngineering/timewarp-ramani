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
    TaskPhaseMachine taskPhaseMachine = new();
    TaskContext taskContext = new();
    TraceCoverageScope.Track(taskPhaseMachine);
    taskPhaseMachine.Start(taskContext);
    taskPhaseMachine.State.ShouldBe(TaskPhase.Backlog);
    return (taskPhaseMachine, taskContext);
  }

  private static (TaskPhaseMachine Machine, TaskContext Context) Restored(TaskPhase taskPhase)
  {
    TaskPhaseMachine taskPhaseMachine = new();
    TaskContext taskContext = new();
    taskPhaseMachine.Restore(taskPhase, taskContext);
    TraceCoverageScope.Track(taskPhaseMachine);
    taskPhaseMachine.State.ShouldBe(taskPhase);
    return (taskPhaseMachine, taskContext);
  }

  private static void Step(TaskPhaseMachine taskPhaseMachine, ISignal signal, TaskPhase expectedTaskPhase)
  {
    taskPhaseMachine.Send(signal);
    taskPhaseMachine.State.ShouldBe(expectedTaskPhase);
  }

  public static async Task Trace1_Should_MoveBacklogToDoClaimInProgressArchived()
  {
    (TaskPhaseMachine taskPhaseMachine, TaskContext taskContext) = Started();

    Step(taskPhaseMachine, new MoveToDo(), TaskPhase.ToDo);
    Step(taskPhaseMachine, new Claim(), TaskPhase.Claimed);
    Step(taskPhaseMachine, new MoveInProgress(), TaskPhase.InProgress);
    taskContext.Log.ShouldBe(["write in-progress column"]);
    taskPhaseMachine.IsCompleted.ShouldBeFalse();
    Step(taskPhaseMachine, new Archive(), TaskPhase.Archived);

    taskPhaseMachine.IsCompleted.ShouldBeTrue();
    taskPhaseMachine.Discarded.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace2_Should_ClaimThenReleaseBackToBacklog()
  {
    (TaskPhaseMachine taskPhaseMachine, _) = Started();

    Step(taskPhaseMachine, new Claim(), TaskPhase.Claimed);
    Step(taskPhaseMachine, new MoveToDo(), TaskPhase.ToDo);
    Step(taskPhaseMachine, new MoveBacklog(), TaskPhase.Backlog);

    taskPhaseMachine.Discarded.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace3_Should_DiscardMoveInProgressFromBacklogAndToDo()
  {
    (TaskPhaseMachine taskPhaseMachine, TaskContext taskContext) = Started();

    Step(taskPhaseMachine, new MoveInProgress(), TaskPhase.Backlog);
    Step(taskPhaseMachine, new MoveToDo(), TaskPhase.ToDo);
    Step(taskPhaseMachine, new MoveInProgress(), TaskPhase.ToDo);

    taskPhaseMachine.Discarded.ShouldBe
    ([
      "Backlog + MoveInProgress (legal: MoveToDo, Claim, Archive)",
      "ToDo + MoveInProgress (legal: MoveBacklog, Claim, Archive)",
    ]);
    taskContext.Log.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace4_Should_DiscardASecondClaim()
  {
    (TaskPhaseMachine taskPhaseMachine, _) = Started();

    Step(taskPhaseMachine, new Claim(), TaskPhase.Claimed);
    Step(taskPhaseMachine, new Claim(), TaskPhase.Claimed);

    taskPhaseMachine.Discarded.ShouldBe(["Claimed + Claim (legal: MoveBacklog, MoveToDo, MoveInProgress, Archive)"]);
    await Task.CompletedTask;
  }

  public static async Task Trace5_Should_CollectThenDiscardMoveInProgressThenArchive()
  {
    (TaskPhaseMachine taskPhaseMachine, TaskContext taskContext) = Restored(TaskPhase.Done);

    Step(taskPhaseMachine, new Collect(), TaskPhase.Collected);
    taskContext.Log.ShouldBe(["release claim and remove worktree"]);
    Step(taskPhaseMachine, new MoveInProgress(), TaskPhase.Collected);
    Step(taskPhaseMachine, new Archive(), TaskPhase.Archived);

    taskPhaseMachine.Discarded.ShouldBe(["Collected + MoveInProgress (legal: Archive)"]);
    taskPhaseMachine.IsCompleted.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task Trace6_Should_DiscardEverySignalOnceArchived()
  {
    (TaskPhaseMachine taskPhaseMachine, _) = Restored(TaskPhase.Archived);
    taskPhaseMachine.IsCompleted.ShouldBeTrue();

    Step(taskPhaseMachine, new MoveToDo(), TaskPhase.Archived);

    taskPhaseMachine.Discarded.ShouldBe(["Archived + MoveToDo (legal: )"]);
    await Task.CompletedTask;
  }

  public static async Task Trace7_Should_MoveRestoredPrOpenToInProgress()
  {
    (TaskPhaseMachine taskPhaseMachine, TaskContext taskContext) = Restored(TaskPhase.PrOpen);

    Step(taskPhaseMachine, new MoveInProgress(), TaskPhase.InProgress);

    taskContext.Log.ShouldBe(["write in-progress column"]);
    taskPhaseMachine.Discarded.ShouldBeEmpty();
    await Task.CompletedTask;
  }
}
