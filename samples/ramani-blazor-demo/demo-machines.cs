#region Purpose
// The machines the demo page can draw.
#endregion
#region Design
// Each entry uses the generated Diagram property of a linked machine, so the page shows the
// same models the conformance tests pin. DoorMachine is the AOT host sample: it is not under
// tests/examples, and the manual check asks for its drawing, so it is linked beside the others.
// The list is fixed. The page does not discover machines by reflection (the library is AOT-safe
// and this host does not need a scanner).
//
// DemoMachines:
// The machines the home page lists.
//
// All:
// Gets the machines in list order. Task phase and the door are first.
#endregion

namespace RamaniBlazorDemo;

public static class DemoMachines
{
  public static IReadOnlyList<DemoExample<TimeWarp.Ramani.Pele.StateDiagramDefinition>> All { get; } =
  [
    new("TaskPhaseMachine", static () => TaskPhaseMachine.Diagram),
    new("DoorMachine", static () => DoorMachine.Diagram),
    new("ReviewLoopMachine", static () => ReviewLoopMachine.Diagram),
    new("ClaimMachine", static () => ClaimMachine.Diagram),
    new("HumanMergeMachine", static () => HumanMergeMachine.Diagram),
    new("OracleRunMachine", static () => OracleRunMachine.Diagram),
    new("StackedTaskSetMachine", static () => StackedTaskSetMachine.Diagram),
    new("TaskStoresMachine", static () => TaskStoresMachine.Diagram),
    new("TaskTransitionMachine", static () => TaskTransitionMachine.Diagram),
    new("TaskWorkMachine", static () => TaskWorkMachine.Diagram),
    new("WorktreeGcMachine", static () => WorktreeGcMachine.Diagram),
  ];
}
