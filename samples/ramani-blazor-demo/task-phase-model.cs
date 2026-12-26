#region Purpose
// The class model behind TaskPhaseMachine, so the state page and the class page tell one story.
#endregion
#region Design
// TaskPhaseMachine moves a task through columns. This model is that task: its phase, the claim
// on it, the worktree that claim owns, and the pull request that belongs to the task. The phase
// enumeration uses the same names as the machine's TaskPhase. The demo draws the definition
// directly. The class-model generator also emits a Task record in this namespace.
//
// Definition:
// The task, claim, worktree and pull request.
#endregion

namespace RamaniBlazorDemo;

public static class TaskPhaseModel
{
  public static ClassModelDefinition Definition() =>
    ClassModel.Named("task-phase")
      .Enumeration("TaskPhase", static phaseEnumerationBuilder => phaseEnumerationBuilder
        .Literal("Backlog")
        .Literal("ToDo")
        .Literal("Claimed")
        .Literal("InProgress")
        .Literal("PrOpen")
        .Literal("Merged")
        .Literal("Done")
        .Literal("Collected")
        .Literal("Archived"))
      .Class("Task", static taskClassBuilder => taskClassBuilder
        .Attribute("Title", "string")
        .Attribute("Phase", "TaskPhase"))
      .Class("Claim", static claimClassBuilder => claimClassBuilder
        .Attribute("Holder", "string"))
      .Class("Worktree", static worktreeClassBuilder => worktreeClassBuilder
        .Attribute("Path", "string"))
      .Class("PullRequest", static pullRequestClassBuilder => pullRequestClassBuilder
        .Attribute("Number", "int"))
      .Association("Task", "Claim", "0..1", "Claim", "Task", "1")
      .Composition("Claim", "Checkout", "0..1", "Worktree", "Claim", "1")
      .Association("Task", "PullRequest", "0..1", "PullRequest", "Task", "0..1")
      .Build();
}
