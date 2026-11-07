#region Purpose
// The machines the demo page can draw.
#endregion
#region Design
// Each entry calls the static Definition method on a linked machine, so the page shows the
// same models the conformance tests pin. DoorMachine is the AOT host sample: it is not under
// tests/examples, and the manual check asks for its drawing, so it is linked beside the others.
// The list is fixed. The page does not discover machines by reflection (the library is AOT-safe
// and this host does not need a scanner).
#endregion

namespace RamaniBlazorDemo;

/// <summary>One machine the home page can draw.</summary>
public sealed class DemoMachine
{
  /// <summary>Gets the type name shown in the list.</summary>
  public required string Name { get; init; }

  /// <summary>Gets the builder for this machine's definition.</summary>
  public required Func<StateMachineDefinition> Build { get; init; }
}

/// <summary>The machines the home page lists.</summary>
public static class DemoMachines
{
  /// <summary>Gets the machines in list order. Task phase and the door are first.</summary>
  public static IReadOnlyList<DemoMachine> All { get; } =
  [
    Machine("TaskPhaseMachine", TaskPhaseMachine.Definition),
    Machine("DoorMachine", DoorMachine.Definition),
    Machine("ReviewLoopMachine", ReviewLoopMachine.Definition),
    Machine("ClaimMachine", ClaimMachine.Definition),
    Machine("HumanMergeMachine", HumanMergeMachine.Definition),
    Machine("OracleRunMachine", OracleRunMachine.Definition),
    Machine("StackedTaskSetMachine", StackedTaskSetMachine.Definition),
    Machine("TaskStoresMachine", TaskStoresMachine.Definition),
    Machine("TaskTransitionMachine", TaskTransitionMachine.Definition),
    Machine("TaskWorkMachine", TaskWorkMachine.Definition),
    Machine("WorktreeGcMachine", WorktreeGcMachine.Definition),
  ];

  private static DemoMachine Machine(string name, Func<StateMachineDefinition> build)
  {
    return new DemoMachine
    {
      Name = name,
      Build = build,
    };
  }
}
