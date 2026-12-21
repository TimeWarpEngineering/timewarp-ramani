#region Purpose
// The class diagram draws an operations compartment, and a constrained operation carries a marker.
// Since task 023 the lines are ClassDb members drawn by PeleRenderer.RenderClass.
#endregion
#region Design
// The ledger's Post() is constrained and guarded. The valve model is built from a variable rather than
// one chain, so the generator does not emit it and the hand-written Valve record stands in. Its Turn()
// shows the parameter and return text, and Close() has no conditions, so it has no marker.
// An untyped operation (records off, task 047) prints the same signature from the TypeName as written.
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
    RenderResult renderResult = RamaniClassDiagram.Render(LedgerModel.Definition());
    ClassDb classDb = RamaniClassDiagram.ToClassDb(LedgerModel.Definition());

    Lines(classDb.ClassesOrderedDictionary["JournalEntry"].Methods).ShouldContain("Post() : JournalEntry [1] {pre, post, guarded}");
    renderResult.Svg.ShouldContain("Post() : JournalEntry [1] {pre, post, guarded}");
    renderResult.Svg.ShouldContain("pre Post.Balanced");
    renderResult.Svg.ShouldContain("pre Post.PeriodOpen");
    renderResult.Svg.ShouldContain("post Post.BalancesMoved");
    renderResult.Svg.ShouldContain("post Post.Immutable");
    await Task.CompletedTask;
  }

  public static async Task Operations_Should_FollowTheAttributesAndRoles()
  {
    ClassDb classDb = RamaniClassDiagram.ToClassDb(ValveModel(), new ClassDiagramOptions { ShowTitle = false });
    ClassNode valveClassNode = classDb.ClassesOrderedDictionary["Valve"];

    Lines(valveClassNode.Members).ShouldBe(["Open : bool [1]"]);
    Lines(valveClassNode.Methods).ShouldBe
    (
      [
        "Turn(by : int [1], tags : string [0..*]) : bool [1] {pre}",
        "Close()",
        "pre Turn.Shut",
      ]
    );
    await Task.CompletedTask;
  }

  public static async Task UntypedOperations_Should_PrintTheirSignatures()
  {
    ClassDb classDb = RamaniClassDiagram.ToClassDb(UntypedRolesModel.Definition(), new ClassDiagramOptions { ShowTitle = false });

    Lines(classDb.ClassesOrderedDictionary["Role"].Methods).ShouldBe
    (
      [
        "Rename(name : string [1], reason : string? [0..1])",
        "Grants() : RoleKind [0..*]",
      ]
    );
    await Task.CompletedTask;
  }

  private static string[] Lines(List<ClassMember> members) =>
    [.. members.Select(static classMember => classMember.GetDisplayDetails().DisplayText)];

  private static ClassModelDefinition ValveModel()
  {
    ClassModelBuilder classModelBuilder = ClassModel.Named("valves")
      .Class("Valve", static valveClassBuilder => valveClassBuilder
        .Attribute("Open", "bool")
        .Operation<Valve>("Turn", static turnOperationBuilder => turnOperationBuilder
          .Parameter("by", "int")
          .Parameter("tags", "string", "0..*")
          .Returns("bool")
          .Pre("Shut", static beforeValve => !beforeValve.Open))
        .Operation<Valve>("Close", static _ => { }));
    return classModelBuilder.Build();
  }

  private sealed record Valve : IModelRecord<Valve>
  {
    public bool Open { get; init; }

    static string IModelRecord<Valve>.ClassName => "Valve";

    static Valve IModelRecord<Valve>.Materialize(InstanceReader instanceReader) => new();

    static IReadOnlyList<InvariantViolation> IModelRecord<Valve>.Violations(Valve record) => [];
  }
}
