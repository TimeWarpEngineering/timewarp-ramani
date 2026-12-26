#region Purpose
// The use case models the demo page can draw.
#endregion
#region Design
// LedgerUseCases is the conformance model under the use case tests, compiled from that source so
// the page cannot drift from it. The list is fixed. The page does not discover models by reflection.
//
// DemoUseCaseModels:
// The use case models the use case page lists.
//
// All:
// Gets the models in list order.
#endregion

namespace RamaniBlazorDemo;

public static class DemoUseCaseModels
{
  public static IReadOnlyList<DemoExample<UseCaseModelDefinition>> All { get; } =
  [
    new("LedgerUseCases", LedgerUseCases.Definition),
  ];
}
