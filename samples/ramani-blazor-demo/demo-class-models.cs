#region Purpose
// The class models the demo page can draw.
#endregion
#region Design
// TaskPhaseModel lives in this sample and pairs with TaskPhaseMachine. Ledger and roster are the
// conformance models under the class-model tests, compiled from that source so the page cannot
// drift from them. The list is fixed. The page does not discover models by reflection.
//
// DemoClassModels:
// The class models the class page lists.
//
// All:
// Gets the models in list order. The task-phase pair is first.
#endregion

namespace RamaniBlazorDemo;

public static class DemoClassModels
{
  public static IReadOnlyList<DemoExample<ClassModelDefinition>> All { get; } =
  [
    new("TaskPhaseModel", TaskPhaseModel.Definition),
    new("LedgerModel", LedgerModel.Definition),
    new("RosterModel", RosterModel.Definition),
  ];
}
