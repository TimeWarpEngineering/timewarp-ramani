#region Purpose
// The use case models the demo page can draw.
#endregion
#region Design
// LedgerUseCases is the conformance model under the use case tests, compiled from that source so
// the page cannot drift from it. The list is fixed. The page does not discover models by reflection.
#endregion

namespace RamaniBlazorDemo;

/// <summary>One use case model the use case page can draw.</summary>
public sealed class DemoUseCaseModel
{
  /// <summary>Gets the name shown in the list.</summary>
  public required string Name { get; init; }

  /// <summary>Gets the builder for this model's definition.</summary>
  public required Func<UseCaseModelDefinition> Build { get; init; }
}

/// <summary>The use case models the use case page lists.</summary>
public static class DemoUseCaseModels
{
  /// <summary>Gets the models in list order.</summary>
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
