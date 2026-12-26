#region Purpose
// Compare each generated diagram's statements and SVG with the committed snapshots.
#endregion

using RamaniExamples;
using RamaniPeleTests.Fixture;

namespace RamaniPeleTests.Adapter;

[TestTag("Adapter")]
public class ExampleDiagram_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ExampleDiagram_Given_>();

  public static async Task TaskPhase_Should_MatchVerifiedDrawing() =>
    await Match(TaskPhaseMachine.Diagram, "task-phase-machine");

  public static async Task TaskTransition_Should_MatchVerifiedDrawing() =>
    await Match(TaskTransitionMachine.Diagram, "task-transition-machine");

  public static async Task ReviewLoop_Should_MatchVerifiedDrawing() =>
    await Match(ReviewLoopMachine.Diagram, "review-loop-machine");

  public static async Task WorktreeGc_Should_MatchVerifiedDrawing() =>
    await Match(WorktreeGcMachine.Diagram, "worktree-gc-machine");

  public static async Task HumanMerge_Should_MatchVerifiedDrawing() =>
    await Match(HumanMergeMachine.Diagram, "human-merge-machine");

  public static async Task OracleRun_Should_MatchVerifiedDrawing() =>
    await Match(OracleRunMachine.Diagram, "oracle-run-machine");

  public static async Task TaskWork_Should_MatchVerifiedDrawing() =>
    await Match(TaskWorkMachine.Diagram, "task-work-submachine");

  public static async Task StackedTaskSet_Should_MatchVerifiedDrawing() =>
    await Match(StackedTaskSetMachine.Diagram, "stacked-task-set-machine");

  public static async Task TaskStores_Should_MatchVerifiedDrawing() =>
    await Match(RamaniExamples.TaskStores.TaskStoresMachine.Diagram, "task-stores-machine");

  public static async Task Claim_Should_MatchVerifiedDrawing() =>
    await Match(RamaniExamples.Claims.ClaimMachine.Diagram, "claim-machine");

  public static async Task ReviewLoop_Should_ShowGuardAndActionNames()
  {
    string svg = RamaniStateDiagram.Render(ReviewLoopMachine.Diagram).Svg;
    svg.ShouldContain("ReviewGuards.FixPassLeft");
    svg.ShouldContain("ReviewActions.LaunchReview");
  }

  public static async Task Lambda_Should_EscapeMarkupInTheGeneratedLabel()
  {
    string statements = Snapshots.Dump(RamaniExamples.TaskStores.TaskStoresMachine.Diagram.CreateStatements(new StateDb()));
    statements.ShouldContain("taskFacts.RemainingAfter(kanbanPathRemoved).Length &gt; 1");
    await Task.CompletedTask;
  }

  private static async Task Match(StateDiagramDefinition stateDiagramDefinition, string name)
  {
    List<Stmt> statements = stateDiagramDefinition.CreateStatements(new StateDb());
    await Snapshots.Match(Snapshots.Dump(statements), name + ".statements", "txt");

    RenderResult renderResult = RamaniStateDiagram.Render(stateDiagramDefinition);
    renderResult.Type.ShouldBe("state");
    renderResult.Width.ShouldBeGreaterThan(0);
    renderResult.Height.ShouldBeGreaterThan(0);
    await Snapshots.Match(renderResult.Svg + "\n", name, "svg");
  }
}
