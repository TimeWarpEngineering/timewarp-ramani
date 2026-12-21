#region Purpose
// Mapping tests for the adapter: ids, text escaping, the UML rows the examples do not reach, and the
// options (labels, title, direction, font).
#endregion
#region Design
// Ids are checked against 063-001's Mermaid snapshots of the same chains (odd-names, nest-keyword): a state
// has the same id in the Mermaid text and in Pele's drawing. Escaping is checked end to end: the statements
// carry entities, and the SVG shows the original text (XML-escaped by Pele). The RenderOptions copy test sets
// every property, so a property added to RenderOptions fails it until PinFont copies it too.
//
// MachineWideRefuseOthers_Should_BeOneMachineLevelNote:
// A machine-wide RefuseOthers is one machine-level note left of the initial state; the state-level
// one stays a line of its state, and no other state gets a synthesized line.
#endregion

using System.Reflection;
using RamaniPeleTests.Fixture;
using RamaniPeleTests.Machines;

namespace RamaniPeleTests.Adapter;

[TestTag("Adapter")]
public class StatementWriter_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<StatementWriter_Given_>();

  public static async Task OddNames_Should_MatchVerifiedDrawing() =>
    await Match(OddMachine.Definition(), "odd-names-machine");

  public static async Task NestedKeyword_Should_MatchVerifiedDrawing() =>
    await Match(NestMachine.Definition(), "nest-keyword-machine");

  public static async Task OddNames_Should_UseTheMermaidIds()
  {
    List<Stmt> statements = Statements(OddMachine.Definition());
    string[] declared = [.. statements.OfType<StateStmt>().Where(static stateStmt => stateStmt.StateDescription is { Text: { Length: > 0 } }).Select(static stateStmt => stateStmt.Id).Distinct()];

    declared.ShouldBe(["State_2", "Note_2", "end_2", "_coute", "Run_start_2", "Class_2", "Done", "JQ"]);
    await Task.CompletedTask;
  }

  public static async Task NestedKeyword_Should_DrawShallowHistoryLocalAndInternal()
  {
    List<Stmt> statements = Statements(NestMachine.Definition());
    StateStmt compositeStateStmt = statements.OfType<StateStmt>().Single(static stateStmt => stateStmt.Doc is not null);
    compositeStateStmt.Id.ShouldBe("Style_2");
    compositeStateStmt.Doc!.OfType<StateStmt>().ShouldContain(static stateStmt => stateStmt.Id == "Style_H" && stateStmt.StateDescription!.Text == "H");
    compositeStateStmt.Doc!.OfType<StateStmt>().ShouldContain(static stateStmt => stateStmt.Id == "Leaf" && stateStmt.StateDescription!.Text == "Back");
    statements.OfType<StateStmt>().Single(static stateStmt => stateStmt.StateNote is not null).StateNote!.Text.ShouldBe("entry / …\nexit / …");
    RelationStmt[] relations = [.. statements.OfType<RelationStmt>()];
    relations.ShouldContain(static relationStmt => relationStmt.State1StateStmt.Id == "Style_2" && relationStmt.State2StateStmt.Id == "Other" && relationStmt.Description == "«local» Enter");
    relations.ShouldContain(static relationStmt => relationStmt.State1StateStmt.Id == "Away" && relationStmt.State2StateStmt.Id == "Style_H" && relationStmt.Description == "Enter");
    relations.ShouldContain(static relationStmt => relationStmt.State1StateStmt.Id == "Style_H" && relationStmt.State2StateStmt.Id == "Leaf" && relationStmt.Description == null);
    statements.OfType<ApplyClassStmt>().ShouldContain(static applyClassStmt => applyClassStmt.Id == "Style_H" && applyClassStmt.StyleClass == "history");
    await Task.CompletedTask;
  }

  public static async Task Junction_Should_BeAFilledStateWithGuardedBranches()
  {
    RamaniDiagramOptions ramaniDiagramOptions = new() { DescribeBehavior = Describe };
    List<Stmt> statements = Statements(OddMachine.Definition(), ramaniDiagramOptions);

    statements.OfType<StateStmt>().ShouldContain(static stateStmt => stateStmt.Id == "JQ" && stateStmt.StateDescription!.Text == "«junction»");
    statements.OfType<RelationStmt>().ShouldContain(static relationStmt => relationStmt.State1StateStmt.Id == "JQ" && relationStmt.State2StateStmt.Id == "Run_start_2" && relationStmt.Description == "[OddBehaviors.Many]");
    statements.OfType<RelationStmt>().ShouldContain(static relationStmt => relationStmt.State1StateStmt.Id == "JQ" && relationStmt.State2StateStmt.Id == "Class_2" && relationStmt.Description == "[else]");
    statements.OfType<ClassDefStmt>().ShouldContain(static classDefStmt => classDefStmt.Id == "junction" && classDefStmt.Classes == "fill:black,color:white");
    await Task.CompletedTask;
  }

  public static async Task MachineWideRefuseOthers_Should_BeOneMachineLevelNote()
  {
    List<Stmt> statements = Statements(WideMachine.Definition());

    StateStmt noteStateStmt = statements.OfType<StateStmt>().Single(static stateStmt => stateStmt.StateNote is not null);
    noteStateStmt.Id.ShouldBe("Open");
    noteStateStmt.StateNote!.Position.ShouldBe("left of");
    noteStateStmt.StateNote.Text.ShouldBe("«machine» others / refuse");
    statements.OfType<StateStmt>().Where(static stateStmt => stateStmt.StateDescription?.Text == "others / refuse").Select(static stateStmt => stateStmt.Id).ShouldBe(["Shut"]);
    await Task.CompletedTask;
  }

  public static async Task Text_Should_EscapeWhatPeleReadsAsMarkup()
  {
    StatementWriter.Text(" a & <b> \\n *c* _d_ $$e$$ fa:fa-car ﬂ\tf ").ShouldBe(
      "a &amp; &lt;b&gt; &#92;n &#42;c&#42; &#95;d&#95; &#36;&#36;e&#36;&#36; fa&#58;fa-car &#64258; f");
    await Task.CompletedTask;
  }

  public static async Task Svg_Should_ShowTheOriginalText()
  {
    RamaniDiagramOptions ramaniDiagramOptions = new()
    {
      DescribeBehavior = static behaviorDelegate =>
        behaviorDelegate.Equals((Action<OddCtx>)OddBehaviors.Remember) ? "<b>x</b> & *y*"
        : behaviorDelegate.Equals((Func<OddCtx, Go, bool>)OddBehaviors.HasText) ? "$$z$$ fa:fa-car \\n"
        : null,
    };

    string svg = RamaniStateDiagram.Render(OddMachine.Definition(), ramaniDiagramOptions).Svg;

    svg.ShouldContain(">entry / &lt;b&gt;x&lt;/b&gt; &amp; *y*<");
    svg.ShouldContain(">Go [$$z$$ fa:fa-car \\n] / …<");
    svg.ShouldContain(">Run_start<");
    svg.ShouldContain(">Écoute<");
    svg.ShouldContain(">odd &quot;name&quot; #1: {x}<");
    svg.ShouldContain(">j &quot;q&quot; #: {}<");
    svg.ShouldNotContain("<b>");
    await Task.CompletedTask;
  }

  public static async Task DescribeBehavior_Should_CollapseWhitespaceAndCut()
  {
    string longText = "Do(" + new string('x', 100) + ")";
    RamaniDiagramOptions ramaniDiagramOptions = new() { DescribeBehavior = behaviorDelegate => behaviorDelegate.Equals((Action<OddCtx>)OddBehaviors.Remember) ? "a \n\t b" : longText };
    List<Stmt> statements = Statements(OddMachine.Definition(), ramaniDiagramOptions);

    statements.OfType<StateStmt>().ShouldContain(static stateStmt => stateStmt.Id == "State_2" && stateStmt.StateDescription!.Text == "entry / a b");
    RelationStmt guardedRelationStmt = statements.OfType<RelationStmt>().First(static relationStmt => relationStmt.State1StateStmt.Id == "State_2");
    guardedRelationStmt.Description.ShouldBe($"Go [{longText[..79]}…] / {longText[..79]}…");
    await Task.CompletedTask;
  }

  public static async Task NoLabels_Should_DrawAnEllipsis()
  {
    List<Stmt> statements = Statements(OddMachine.Definition());
    statements.OfType<RelationStmt>().First(static relationStmt => relationStmt.State1StateStmt.Id == "State_2").Description.ShouldBe("Go […] / …");
    await Task.CompletedTask;
  }

  public static async Task Options_Should_SetDirectionAndTitle()
  {
    StateDb acrossStateDb = RamaniStateDiagram.ToStateDb(NestMachine.Definition(), new RamaniDiagramOptions { Direction = "LR", ShowTitle = false });
    acrossStateDb.Title.ShouldBeNull();
    acrossStateDb.Direction.ShouldBe("LR");
    RamaniStateDiagram.ToStateDb(NestMachine.Definition()).Title.ShouldBe("nest");
    await Task.CompletedTask;
  }

  public static async Task Render_Should_PinTheFontToArial()
  {
    RamaniStateDiagram.Render(NestMachine.Definition()).Svg.ShouldContain("font-family:var(--pele-font,Arial, Liberation Sans, sans-serif)");
    RamaniStateDiagram.Render(NestMachine.Definition(), renderOptions: new RenderOptions { FontFamily = "Georgia" }).Svg
      .ShouldContain("font-family:var(--pele-font,Georgia)");
    await Task.CompletedTask;
  }

  public static async Task PinFont_Should_CopyEveryRenderOption()
  {
    RenderOptions sourceRenderOptions = new()
    {
      TextMeasurer = MetricsMeasurer.InstanceMetricsMeasurer,
      FontSize = 12,
      MaxWidth = 500,
      AutoDirection = false,
      DirectionBreakpoint = 300,
      Padding = 4,
      OutputLimit = 1000,
      IconResolver = static _ => null,
      MathResolver = static (_, _) => null,
      PeleConfig = new PeleConfig(),
      FontFamilyMono = "Courier",
      Monospace = ["members"],
      IdPrefix = "x",
      Responsive = false,
      LinkSchemes = ["https"],
      ImageSchemes = ["https"],
      Links = false,
      Images = false,
      LinkRel = "",
    };

    RenderOptions pinnedRenderOptions = RamaniStateDiagram.PinFont(sourceRenderOptions);

    pinnedRenderOptions.FontFamily.ShouldBe(RamaniStateDiagram.FontFamily);
    foreach (PropertyInfo propertyInfo in typeof(RenderOptions).GetProperties(BindingFlags.Public | BindingFlags.Instance))
    {
      if (propertyInfo.Name == nameof(RenderOptions.FontFamily)) continue;
      propertyInfo.GetValue(sourceRenderOptions).ShouldNotBeNull($"Set {propertyInfo.Name} in this test so PinFont's copy of it is checked.");
      propertyInfo.GetValue(pinnedRenderOptions).ShouldBe(propertyInfo.GetValue(sourceRenderOptions), propertyInfo.Name);
    }

    RamaniStateDiagram.PinFont(null).FontFamily.ShouldBe(RamaniStateDiagram.FontFamily);
    RenderOptions namedRenderOptions = new() { FontFamily = "Georgia" };
    RamaniStateDiagram.PinFont(namedRenderOptions).ShouldBeSameAs(namedRenderOptions);
    await Task.CompletedTask;
  }

  private static string? Describe(Delegate behaviorDelegate) =>
    behaviorDelegate.Equals((Func<OddCtx, ISignal, bool>)OddBehaviors.Many) ? "OddBehaviors.Many"
    : behaviorDelegate.Equals((Func<OddCtx, Go, bool>)OddBehaviors.HasText) ? "OddBehaviors.HasText"
    : null;

  private static List<Stmt> Statements(StateMachineDefinition stateMachineDefinition, RamaniDiagramOptions? ramaniDiagramOptions = null) =>
    RamaniStateDiagram.Statements(stateMachineDefinition, new StateDb(), ramaniDiagramOptions ?? new RamaniDiagramOptions());

  private static async Task Match(StateMachineDefinition stateMachineDefinition, string name)
  {
    RamaniDiagramOptions ramaniDiagramOptions = new() { DescribeBehavior = Describe };
    await Snapshots.Match(Snapshots.Dump(Statements(stateMachineDefinition, ramaniDiagramOptions)), name + ".statements", "txt");
    await Snapshots.Match(RamaniStateDiagram.Render(stateMachineDefinition, ramaniDiagramOptions).Svg + "\n", name, "svg");
  }
}
