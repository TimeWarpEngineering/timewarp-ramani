#region Purpose
// The use case models the demo page can draw.
#endregion
#region Design
// LedgerUseCases is the conformance model under the use case tests, compiled from that source so
// the page cannot drift from it. The list is fixed. The page does not discover models by reflection.
//
// DemoUseCaseModel:
// One use case model the use case page can draw.
//
// Name:
// Gets the name shown in the list.
//
// Build:
// Gets the builder for this model's definition.
//
// DemoUseCaseModels:
// The use case models the use case page lists.
//
// All:
// Gets the models in list order.
#endregion

namespace RamaniBlazorDemo;

public sealed class DemoUseCaseModel
{
  public required string Name { get; init; }

  public required Func<UseCaseModelDefinition> Build { get; init; }
}

public static class DemoUseCaseModels
{
  public static IReadOnlyList<DemoUseCaseModel> All { get; } =
  [
    Model("LedgerUseCases", LedgerUseCases.Definition),
  ];

  private static DemoUseCaseModel Model(string name, Func<UseCaseModelDefinition> build)
  {
    return new DemoUseCaseModel
    {
      Name = name,
      Build = build,
    };
  }
}
