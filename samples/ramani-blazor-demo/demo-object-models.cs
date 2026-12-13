#region Purpose
// The object models the demo page can draw.
#endregion
#region Design
// The ledger objects are the conformance instances under the class-model tests, compiled from that
// source so the page cannot drift from it. The list is fixed. The page does not discover models by
// reflection.
//
// DemoObjectModel:
// One object model the object page can draw.
//
// Name:
// Gets the name shown in the list.
//
// Build:
// Gets the builder for this model's definition.
//
// DemoObjectModels:
// The object models the object page lists.
//
// All:
// Gets the models in list order.
#endregion

namespace RamaniBlazorDemo;

public sealed class DemoObjectModel
{
  public required string Name { get; init; }

  public required Func<ObjectModelDefinition> Build { get; init; }
}

public static class DemoObjectModels
{
  public static IReadOnlyList<DemoObjectModel> All { get; } =
  [
    Model("Balanced", LedgerObjects.Balanced),
    Model("Unbalanced", LedgerObjects.Unbalanced),
    Model("ClosedPeriod", LedgerObjects.ClosedPeriod),
  ];

  private static DemoObjectModel Model(string name, Func<ObjectModelDefinition> build)
  {
    return new DemoObjectModel
    {
      Name = name,
      Build = build,
    };
  }
}
