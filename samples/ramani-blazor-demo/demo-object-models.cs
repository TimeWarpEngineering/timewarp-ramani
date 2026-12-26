#region Purpose
// The object models the demo page can draw.
#endregion
#region Design
// The ledger objects are the conformance instances under the class-model tests, compiled from that
// source so the page cannot drift from it. The list is fixed. The page does not discover models by
// reflection.
//
// DemoObjectModels:
// The object models the object page lists.
//
// All:
// Gets the models in list order.
#endregion

namespace RamaniBlazorDemo;

public static class DemoObjectModels
{
  public static IReadOnlyList<DemoExample<ObjectModelDefinition>> All { get; } =
  [
    new("Balanced", LedgerObjects.Balanced),
    new("Unbalanced", LedgerObjects.Unbalanced),
    new("ClosedPeriod", LedgerObjects.ClosedPeriod),
  ];
}
