#region Purpose
// Run-time builder tests: the on/off chain lowers into the expected UML object model.
#endregion

using RamaniExamples;

namespace RamaniBuilderTests;

[TestTag("Builder")]
public class Build_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Build_Given_>();

  public static async Task OnOffChain_Should_BuildOneRegionWithStatesAndTransitions()
  {
    StateMachineDefinition stateMachineDefinition = PowerMachine.Definition();

    stateMachineDefinition.Name.ShouldBe("power");
    stateMachineDefinition.StateType.ShouldBe(typeof(Power));
    stateMachineDefinition.ContextType.ShouldBe(typeof(Lamp));

    Region region = stateMachineDefinition.Regions.ShouldHaveSingleItem();
    region.Name.ShouldBe("power");
    region.Subvertices.Select(static vertex => vertex.Name).ShouldBe([null, "Off", "On", "Broken"]);
    region.Subvertices[0].ShouldBeSameAs(region.InitialPseudostate);

    State offState = (State)region.Subvertices[1];
    State onState = (State)region.Subvertices[2];
    region.Subvertices[3].ShouldBeOfType<FinalState>();
    offState.IdEnum.ShouldBe(Power.Off);

    region.Outgoing(region.InitialPseudostate).ShouldHaveSingleItem().TargetVertex.ShouldBeSameAs(offState);

    Transition offToOnTransition = region.Outgoing(offState).ShouldHaveSingleItem();
    offToOnTransition.TargetVertex.ShouldBeSameAs(onState);
    offToOnTransition.Triggers.ShouldHaveSingleItem().SignalType.ShouldBe(typeof(Toggle));

    region.Outgoing(onState).Select(static transition => transition.Triggers[0].Name).ShouldBe(["Toggle", "Smash"]);
    region.Incoming(onState).ShouldHaveSingleItem().SourceVertex.ShouldBeSameAs(offState);
    await Task.CompletedTask;
  }

  public static async Task EntryAndExit_Should_KeepTheAuthorsBehaviors()
  {
    StateMachineDefinition stateMachineDefinition = PowerMachine.Definition();
    State onState = stateMachineDefinition.Regions[0].Subvertices.OfType<State>().Single(static state => state.IdEnum.Equals(Power.On));
    Lamp lamp = new();

    onState.EntryDelegate.ShouldBeOfType<Action<Lamp>>()(lamp);
    onState.ExitDelegate.ShouldBeOfType<Action<Lamp>>()(lamp);

    lamp.Entries.ShouldBe(1);
    lamp.Exits.ShouldBe(1);
    await Task.CompletedTask;
  }

  public static async Task EmptyName_Should_Throw()
  {
    Should.Throw<ArgumentException>(static () => Machine.Named<Power, Lamp>(""));
    await Task.CompletedTask;
  }
}
