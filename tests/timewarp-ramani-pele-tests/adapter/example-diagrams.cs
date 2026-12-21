#region Purpose
// Adapter snapshots for the 060 example machines: each machine -> Pele statements -> SVG, compared
// with committed snapshots. One machine per Ramani feature, the same set as 063-001's Mermaid snapshots.
#endregion
#region Design
// Each example is drawn from its run-time Definition(), as a Blazor page would draw it. Two snapshots per
// machine: <name>.statements.verified.txt (the statements, readable) and <name>.verified.svg (Pele's
// drawing). Without a label lookup every guard and behavior shows `…`; review-loop also has a labelled
// snapshot to cover DescribeBehavior with method groups (a method group equals a new delegate over the same
// method and of the same delegate type, so the lookup keys are cast to the builder's parameter types).
// Rendering is deterministic (064 Results, section 5), so the SVG is compared byte for byte.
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
    await Match(TaskPhaseMachine.Definition(), "task-phase-machine");

  public static async Task TaskTransition_Should_MatchVerifiedDrawing() =>
    await Match(TaskTransitionMachine.Definition(), "task-transition-machine");

  public static async Task ReviewLoop_Should_MatchVerifiedDrawing() =>
    await Match(ReviewLoopMachine.Definition(), "review-loop-machine");

  public static async Task WorktreeGc_Should_MatchVerifiedDrawing() =>
    await Match(WorktreeGcMachine.Definition(), "worktree-gc-machine");

  public static async Task HumanMerge_Should_MatchVerifiedDrawing() =>
    await Match(HumanMergeMachine.Definition(), "human-merge-machine");

  public static async Task OracleRun_Should_MatchVerifiedDrawing() =>
    await Match(OracleRunMachine.Definition(), "oracle-run-machine");

  public static async Task TaskWork_Should_MatchVerifiedDrawing() =>
    await Match(TaskWorkMachine.Definition(), "task-work-submachine");

  public static async Task StackedTaskSet_Should_MatchVerifiedDrawing() =>
    await Match(StackedTaskSetMachine.Definition(), "stacked-task-set-machine");

  public static async Task TaskStores_Should_MatchVerifiedDrawing() =>
    await Match(RamaniExamples.TaskStores.TaskStoresMachine.Definition(), "task-stores-machine");

  public static async Task Claim_Should_MatchVerifiedDrawing() =>
    await Match(RamaniExamples.Claims.ClaimMachine.Definition(), "claim-machine");

  public static async Task ReviewLoopWithLabels_Should_MatchVerifiedDrawing()
  {
    Dictionary<Delegate, string> labels = new()
    {
      [(Action<ReviewCtx>)ReviewActions.LaunchReview] = "ReviewActions.LaunchReview",
      [(Action<ReviewCtx>)ReviewActions.LaunchFix] = "ReviewActions.LaunchFix",
      [(Action<ReviewCtx>)ReviewActions.NoteRoundLeft] = "ReviewActions.NoteRoundLeft",
      [(Action<ReviewCtx, ReviewReturned>)ReviewActions.RecordReview] = "ReviewActions.RecordReview",
      [(Action<ReviewCtx, Evaluate>)ReviewActions.CloseDone] = "ReviewActions.CloseDone",
      [(Action<ReviewCtx, Evaluate>)ReviewActions.CloseForFix] = "ReviewActions.CloseForFix",
      [(Action<ReviewCtx, Evaluate>)ReviewActions.CloseExhausted] = "ReviewActions.CloseExhausted",
      [(Action<ReviewCtx, Evaluate>)ReviewActions.CloseIfMerged] = "ReviewActions.CloseIfMerged",
      [(Action<ReviewCtx, FixReturned>)ReviewActions.JournalFixDone] = "ReviewActions.JournalFixDone",
      [(Action<ReviewCtx, Resume>)ReviewActions.MovePastClosed] = "ReviewActions.MovePastClosed",
      [(Func<ReviewCtx, Evaluate, bool>)ReviewGuards.ReviewDone] = "ReviewGuards.ReviewDone",
      [(Func<ReviewCtx, Evaluate, bool>)ReviewGuards.FixPassLeft] = "ReviewGuards.FixPassLeft",
      [(Func<ReviewCtx, Evaluate, bool>)ReviewGuards.Exhausted] = "ReviewGuards.Exhausted",
      [(Func<ReviewCtx, FixReturned, bool>)ReviewGuards.FixBlocked] = "ReviewGuards.FixBlocked",
    };
    RamaniDiagramOptions ramaniDiagramOptions = new() { DescribeBehavior = behaviorDelegate => labels.GetValueOrDefault(behaviorDelegate) };

    await Match(ReviewLoopMachine.Definition(), "review-loop-machine.labelled", ramaniDiagramOptions);

    string svg = RamaniStateDiagram.Render(ReviewLoopMachine.Definition(), ramaniDiagramOptions).Svg;
    svg.ShouldContain("ReviewGuards.FixPassLeft");
    svg.ShouldContain("ReviewActions.LaunchReview");
  }

  private static async Task Match(StateMachineDefinition stateMachineDefinition, string name, RamaniDiagramOptions? ramaniDiagramOptions = null)
  {
    ramaniDiagramOptions ??= new RamaniDiagramOptions();
    List<Stmt> statements = RamaniStateDiagram.Statements(stateMachineDefinition, new StateDb(), ramaniDiagramOptions);
    await Snapshots.Match(Snapshots.Dump(statements), name + ".statements", "txt");

    RenderResult renderResult = RamaniStateDiagram.Render(stateMachineDefinition, ramaniDiagramOptions);
    renderResult.Type.ShouldBe("state");
    renderResult.Width.ShouldBeGreaterThan(0);
    renderResult.Height.ShouldBeGreaterThan(0);
    await Snapshots.Match(renderResult.Svg + "\n", name, "svg");
  }
}
