#region Purpose
// UML 2.5.1 conformance: StateMachine (14.2.3.1, Figure 14.1).
#endregion

#region Design
// StateMachine_region_one_or_more_Should_HoldForABuiltMachine:
// UML 2.5.1 14.2.2 Figure 14.1 (StateMachine region 1..*) and 14.2.3.1:
// "A behavior StateMachine comprises one or more Regions".
#endregion

using RamaniExamples;

namespace RamaniUmlConformance;

[TestTag("Uml")]
public class StateMachine_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<StateMachine_Given_>();

  public static async Task StateMachine_region_one_or_more_Should_HoldForABuiltMachine()
  {
    StateMachineDefinition stateMachineDefinition = PowerMachine.Definition();

    stateMachineDefinition.Regions.Count.ShouldBeGreaterThanOrEqualTo(1);
    await Task.CompletedTask;
  }
}
