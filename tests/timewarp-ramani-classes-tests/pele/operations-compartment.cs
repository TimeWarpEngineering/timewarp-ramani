#region Purpose
// The class diagram draws an operations compartment, and a constrained operation carries a marker.
// Since task 023 the lines are ClassDb members drawn by PeleRenderer.RenderClass.
#endregion
#region Design
// The ledger's Post() is constrained and guarded. The valve model is built from a variable rather than
// one chain, so the generator does not emit it and the hand-written Valve record stands in. Its Turn()
// shows the parameter and return text, and Close() has no conditions, so it has no marker.
#endregion

using TimeWarp.Pele;
using TimeWarp.Pele.Diagrams.Class;
using TimeWarp.Ramani.Classes.Examples;
using TimeWarp.Ramani.Classes.Pele;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Pele")]
public class OperationsCompartment_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<OperationsCompartment_Given_>();

  public static async Task Ledger_Should_DrawPostWithItsConditions()
  {
    RenderResult result = RamaniClassDiagram.Render(LedgerModel.Definition());
    ClassDb db = RamaniClassDiagram.ToClassDb(LedgerModel.Definition());

    Lines(db.Classes["JournalEntry"].Methods).ShouldContain("Post() : JournalEntry [1] {pre, post, guarded}");
    result.Svg.ShouldContain("Post() : JournalEntry [1] {pre, post, guarded}");
    result.Svg.ShouldContain("pre Post.Balanced");
    result.Svg.ShouldContain("pre Post.PeriodOpen");
    result.Svg.ShouldContain("post Post.BalancesMoved");
    result.Svg.ShouldContain("post Post.Immutable");
    await Task.CompletedTask;
  }

  public static async Task Operations_Should_FollowTheAttributesAndRoles()
  {
    ClassDb db = RamaniClassDiagram.ToClassDb(ValveModel(), new ClassDiagramOptions { ShowTitle = false });
    ClassNode valve = db.Classes["Valve"];

    Lines(valve.Members).ShouldBe(["Open : bool [1]"]);
    Lines(valve.Methods).ShouldBe
    (
      [
        "Turn(by : int [1], tags : string [0..*]) : bool [1] {pre}",
        "Close()",
        "pre Turn.Shut",
      ]
    );
    await Task.CompletedTask;
  }

  private static string[] Lines(List<ClassMember> members) =>
    [.. members.Select(static member => member.GetDisplayDetails().DisplayText)];

  private static ClassModelDefinition ValveModel()
  {
    ClassModelBuilder model = ClassModel.Named("valves")
      .Class("Valve", static valve => valve
        .Attribute("Open", "bool")
        .Operation<Valve>("Turn", static turn => turn
          .Parameter("by", "int")
          .Parameter("tags", "string", "0..*")
          .Returns("bool")
          .Pre("Shut", static before => !before.Open))
        .Operation<Valve>("Close", static _ => { }));
    return model.Build();
  }

  private sealed record Valve : IModelRecord<Valve>
  {
    public bool Open { get; init; }

    static string IModelRecord<Valve>.ClassName => "Valve";

    static Valve IModelRecord<Valve>.Materialize(InstanceReader reader) => new();

    static IReadOnlyList<InvariantViolation> IModelRecord<Valve>.Violations(Valve record) => [];
  }
}
