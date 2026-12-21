#region Purpose
// UML 2.5.1 conformance: State (14.2.3.4, Figure 14.1).
#endregion

#region Design
// State_kinds_Should_ClassifyPhaseOneStatesAsSimple:
// UML 2.5.1 14.2.3.4.1 kinds of States: a simple State has no internal Vertices or Transitions.
// Phase-1 states have no regions and no submachine, so each is simple and not composite,
// orthogonal or a submachine state.
//
// State_entry_multiplicity_Should_RejectASecondEntry:
// UML 2.5.1 14.2.2 Figure 14.1: State entry 0..1.
//
// State_exit_multiplicity_Should_RejectASecondExit:
// UML 2.5.1 14.2.2 Figure 14.1: State exit 0..1.
#endregion

using RamaniExamples;

namespace RamaniUmlConformance;

[TestTag("Uml")]
public class State_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<State_Given_>();

  public static async Task State_kinds_Should_ClassifyPhaseOneStatesAsSimple()
  {
    IEnumerable<State> states = PowerMachine.Definition().Regions[0].Subvertices.OfType<State>();

    states.ShouldAllBe(static state => state.IsSimple && !state.IsComposite && !state.IsOrthogonal && !state.IsSubmachineState);
    await Task.CompletedTask;
  }

  public static async Task State_entry_multiplicity_Should_RejectASecondEntry()
  {
    StateBuilder<Power, Lamp> stateBuilder = Machine.Named<Power, Lamp>("power").State(Power.On).Entry(static _ => { });

    Should.Throw<InvalidOperationException>(() => stateBuilder.Entry(static _ => { }));
    await Task.CompletedTask;
  }

  public static async Task State_exit_multiplicity_Should_RejectASecondExit()
  {
    StateBuilder<Power, Lamp> stateBuilder = Machine.Named<Power, Lamp>("power").State(Power.On).Exit(static _ => { });

    Should.Throw<InvalidOperationException>(() => stateBuilder.Exit(static _ => { }));
    await Task.CompletedTask;
  }
}
