#region Purpose
// UML 2.5.1 conformance: FinalState (14.2.3.6, 14.5.2.5 constraints).
#endregion

#region Design
// FinalState_no_outgoing_transitions_Should_Hold:
// UML 2.5.1 14.5.2.5 FinalState constraint no_outgoing_transitions.
//
// FinalState_no_entry_behavior_Should_Hold:
// UML 2.5.1 14.5.2.5 FinalState constraint no_entry_behavior.
//
// FinalState_no_exit_behavior_Should_Hold:
// UML 2.5.1 14.5.2.5 FinalState constraint no_exit_behavior.
//
// FinalState_no_regions_Should_Hold:
// UML 2.5.1 14.5.2.5 FinalState constraint no_regions.
//
// FinalState_cannot_reference_submachine_Should_Hold:
// UML 2.5.1 14.5.2.5 FinalState constraint cannot_reference_submachine.
#endregion

using RamaniExamples;

namespace RamaniUmlConformance;

[TestTag("Uml")]
public class FinalState_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<FinalState_Given_>();

  private static (Region Region, FinalState Final) BuildFinal()
  {
    Region region = PowerMachine.Definition().Regions[0];
    return (region, region.Subvertices.OfType<FinalState>().Single());
  }

  public static async Task FinalState_no_outgoing_transitions_Should_Hold()
  {
    (Region region, FinalState finalState) = BuildFinal();

    region.Outgoing(finalState).ShouldBeEmpty();
    region.Incoming(finalState).ShouldNotBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task FinalState_no_entry_behavior_Should_Hold()
  {
    BuildFinal().Final.EntryDelegate.ShouldBeNull();
    await Task.CompletedTask;
  }

  public static async Task FinalState_no_exit_behavior_Should_Hold()
  {
    BuildFinal().Final.ExitDelegate.ShouldBeNull();
    await Task.CompletedTask;
  }

  public static async Task FinalState_no_regions_Should_Hold()
  {
    BuildFinal().Final.IsComposite.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task FinalState_cannot_reference_submachine_Should_Hold()
  {
    BuildFinal().Final.IsSubmachineState.ShouldBeFalse();
    await Task.CompletedTask;
  }
}
