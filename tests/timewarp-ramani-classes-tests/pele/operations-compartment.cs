#region Purpose
// The class diagram draws an operations compartment, and a constrained operation carries a marker.
#endregion
#region Design
// The ledger's Post() is constrained and guarded. The valve model is built from a variable rather than
// one chain, so the generator does not emit it and the hand-written Valve record stands in. Its Turn()
// shows the parameter and return text, and Close() has no conditions, so it has no marker.
#endregion

using TimeWarp.Pele;
using TimeWarp.Pele.Diagrams.State;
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
    StateDb db = RamaniClassDiagram.ToStateDb(LedgerModel.Definition());

    Lines(db, "JournalEntry").ShouldContain("Post() &#58; JournalEntry [1] {pre, post, guarded}");
    result.Svg.ShouldContain("Post()");
    result.Svg.ShouldContain("pre Post.Balanced");
    result.Svg.ShouldContain("pre Post.PeriodOpen");
    result.Svg.ShouldContain("post Post.BalancesMoved");
    result.Svg.ShouldContain("post Post.Immutable");
    await Task.CompletedTask;
  }

  public static async Task Operations_Should_FollowTheAttributesAndRoles()
  {
    StateDb db = RamaniClassDiagram.ToStateDb(ValveModel(), new ClassDiagramOptions { ShowTitle = false });

    string[] lines = Lines(db, "Valve");
    lines.ShouldBe
    (
      [
        "Open &#58; bool [1]",
        "Turn(by &#58; int [1], tags &#58; string [0..&#42;]) &#58; bool [1] {pre}",
        "Close()",
        "pre Turn.Shut",
      ]
    );
    await Task.CompletedTask;
  }

  private static string[] Lines(StateDb db, string id) =>
    [.. db.States[id].Descriptions.ShouldNotBeNull().Skip(1)];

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
