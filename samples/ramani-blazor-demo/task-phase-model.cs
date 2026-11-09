#region Purpose
// The class model behind TaskPhaseMachine, so the state page and the class page tell one story.
#endregion
#region Design
// TaskPhaseMachine moves a task through columns. This model is that task: its phase, the claim
// on it, the worktree that claim owns, and the pull request that belongs to the task. The phase
// enumeration uses the same names as the machine's TaskPhase. No operation or invariant, so the
// demo can draw it without the class-model generator.
#endregion

namespace RamaniBlazorDemo;

/// <summary>
/// The class model paired with <c>TaskPhaseMachine</c>.
/// </summary>
public static class TaskPhaseModel
{
  /// <summary>
  /// The task, claim, worktree and pull request.
  /// </summary>
  /// <returns>The built definition.</returns>
  public static ClassModelDefinition Definition() =>
    ClassModel.Named("task-phase")
      .Enumeration("TaskPhase", static phase => phase
        .Literal("Backlog")
        .Literal("ToDo")
        .Literal("Claimed")
        .Literal("InProgress")
        .Literal("PrOpen")
        .Literal("Merged")
        .Literal("Done")
        .Literal("Collected")
        .Literal("Archived"))
      .Class("Task", static task => task
        .Attribute("Title", "string")
        .Attribute("Phase", "TaskPhase"))
      .Class("Claim", static claim => claim
        .Attribute("Holder", "string"))
      .Class("Worktree", static worktree => worktree
        .Attribute("Path", "string"))
      .Class("PullRequest", static pullRequest => pullRequest
        .Attribute("Number", "int"))
      .Association("Task", "Claim", "0..1", "Claim", "Task", "1")
      .Composition("Claim", "Checkout", "0..1", "Worktree", "Claim", "1")
      .Association("Task", "PullRequest", "0..1", "PullRequest", "Task", "0..1")
      .Build();
}
