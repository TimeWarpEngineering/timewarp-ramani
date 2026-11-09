#region Purpose
// The class models the demo page can draw.
#endregion
#region Design
// TaskPhaseModel lives in this sample and pairs with TaskPhaseMachine. Ledger and roster are the
// conformance models under the class-model tests, compiled from that source so the page cannot
// drift from them. The list is fixed. The page does not discover models by reflection.
#endregion

namespace RamaniBlazorDemo;

/// <summary>One class model the class page can draw.</summary>
public sealed class DemoClassModel
{
  /// <summary>Gets the name shown in the list.</summary>
  public required string Name { get; init; }

  /// <summary>Gets the builder for this model's definition.</summary>
  public required Func<ClassModelDefinition> Build { get; init; }
}

/// <summary>The class models the class page lists.</summary>
public static class DemoClassModels
{
  /// <summary>Gets the models in list order. The task-phase pair is first.</summary>
  public static IReadOnlyList<DemoClassModel> All { get; } =
  [
    Model("TaskPhaseModel", TaskPhaseModel.Definition),
    Model("LedgerModel", LedgerModel.Definition),
    Model("RosterModel", RosterModel.Definition),
  ];

  private static DemoClassModel Model(string name, Func<ClassModelDefinition> build)
  {
    return new DemoClassModel
    {
      Name = name,
      Build = build,
    };
  }
}
