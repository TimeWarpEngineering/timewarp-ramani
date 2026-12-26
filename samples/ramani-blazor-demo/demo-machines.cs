#region Purpose
// The machines the demo page can draw.
#endregion
#region Design
// Each entry calls the static Definition method on a linked machine, so the page shows the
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
  public static IReadOnlyList<DemoExample<StateMachineDefinition>> All { get; } =
  [
    new("TaskPhaseMachine", TaskPhaseMachine.Definition),
    new("DoorMachine", DoorMachine.Definition),
    new("ReviewLoopMachine", ReviewLoopMachine.Definition),
    new("ClaimMachine", ClaimMachine.Definition),
    new("HumanMergeMachine", HumanMergeMachine.Definition),
    new("OracleRunMachine", OracleRunMachine.Definition),
    new("StackedTaskSetMachine", StackedTaskSetMachine.Definition),
    new("TaskStoresMachine", TaskStoresMachine.Definition),
    new("TaskTransitionMachine", TaskTransitionMachine.Definition),
    new("TaskWorkMachine", TaskWorkMachine.Definition),
    new("WorktreeGcMachine", WorktreeGcMachine.Definition),
  ];
}
