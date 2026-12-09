#region Purpose
// A class named like a Pele state keyword, or with a reserved suffix, keeps its name as the class-diagram id.
#endregion
#region Design
// Task 023 moved the class diagram to Pele's ClassDb, which no state parser reads, so a class named after a
// state keyword (State) or with a reserved suffix (Order_end) keeps its name as the id. The object diagram
// is still drawn as state statements and still suffixes ids (see LedgerObjectDiagram_Given_).
#endregion

using TimeWarp.Pele.Diagrams.Class;
using TimeWarp.Ramani.Classes;
using TimeWarp.Ramani.Classes.Pele;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Pele")]
public class UnsafeId_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<UnsafeId_Given_>();

  public static async Task KeywordAndReservedSuffix_Should_KeepTheClassName()
  {
    ClassDb classDb = RamaniClassDiagram.ToClassDb(Ids());

    classDb.ClassesOrderedDictionary.ContainsKey("State").ShouldBeTrue();
    classDb.ClassesOrderedDictionary.ContainsKey("Order_end").ShouldBeTrue();
    RamaniClassDiagram.Render(Ids()).Svg.ShouldContain("data-id=\"Order_end\"");
    await Task.CompletedTask;
  }

  private static ClassModelDefinition Ids() =>
    ClassModel.Named("ids")
      .Class("State").Done()
      .Class("Order_end").Done()
      .Build();
}
