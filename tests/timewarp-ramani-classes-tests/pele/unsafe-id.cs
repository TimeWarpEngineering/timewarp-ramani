#region Purpose
// An unsafe Pele id is stored as a suffixed candidate, not as the name itself.
#endregion

using TimeWarp.Pele.Diagrams.State;
using TimeWarp.Ramani.Classes;
using TimeWarp.Ramani.Classes.Pele;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Pele")]
public class UnsafeId_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<UnsafeId_Given_>();

  public static async Task KeywordAndReservedSuffix_Should_UseASuffixedId()
  {
    ClassModelDefinition definition = ClassModel.Named("ids")
      .Class("State").Done()
      .Class("Order_end").Done()
      .Build();

    StateDb db = RamaniClassDiagram.ToStateDb(definition);

    db.States.ContainsKey("State").ShouldBeFalse();
    db.States.ContainsKey("State_c").ShouldBeTrue();
    db.States.ContainsKey("Order_end").ShouldBeFalse();
    db.States.ContainsKey("Order_end_c").ShouldBeTrue();
    await Task.CompletedTask;
  }
}
