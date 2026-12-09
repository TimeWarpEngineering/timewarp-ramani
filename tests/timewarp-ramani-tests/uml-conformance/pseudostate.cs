#region Purpose
// UML 2.5.1 conformance: Pseudostate kind initial (14.2.3.7, 14.5.6).
#endregion

#region Design
// Pseudostate_initial_vertex_Should_HaveExactlyOneOutgoingTransition:
// UML 2.5.1 14.5.6.7 Pseudostate constraint initial_vertex: an initial Vertex can have at most
// one outgoing Transition. Ramani always gives it exactly one.
//
// Pseudostate_outgoing_from_initial_Should_HaveNoTrigger:
// UML 2.5.1 14.5.6.7 Pseudostate constraint outgoing_from_initial: the outgoing Transition from an
// initial vertex may have a behavior, but not a trigger or a guard. The phase-1 builder has no
// guard surface, so only the trigger is observable.
#endregion

using RamaniExamples;

namespace RamaniUmlConformance;

[TestTag("Uml")]
public class Pseudostate_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Pseudostate_Given_>();

  public static async Task Pseudostate_initial_vertex_Should_HaveExactlyOneOutgoingTransition()
  {
    Region region = PowerMachine.Definition().Regions[0];

    region.InitialPseudostate.PseudostateKind.ShouldBe(PseudostateKind.Initial);
    region.Outgoing(region.InitialPseudostate).Count.ShouldBe(1);
    await Task.CompletedTask;
  }

  public static async Task Pseudostate_outgoing_from_initial_Should_HaveNoTrigger()
  {
    Region region = PowerMachine.Definition().Regions[0];

    region.Outgoing(region.InitialPseudostate).Single().Triggers.ShouldBeEmpty();
    await Task.CompletedTask;
  }
}
