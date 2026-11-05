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
    StateMachineDefinition definition = PowerMachine.Definition();

    definition.Name.ShouldBe("power");
    definition.StateType.ShouldBe(typeof(Power));
    definition.ContextType.ShouldBe(typeof(Lamp));

    Region region = definition.Regions.ShouldHaveSingleItem();
    region.Name.ShouldBe("power");
    region.Subvertices.Select(static vertex => vertex.Name).ShouldBe([null, "Off", "On", "Broken"]);
    region.Subvertices[0].ShouldBeSameAs(region.Initial);

    State off = (State)region.Subvertices[1];
    State on = (State)region.Subvertices[2];
    region.Subvertices[3].ShouldBeOfType<FinalState>();
    off.Id.ShouldBe(Power.Off);

    region.Outgoing(region.Initial).ShouldHaveSingleItem().Target.ShouldBeSameAs(off);

    Transition offToOn = region.Outgoing(off).ShouldHaveSingleItem();
    offToOn.Target.ShouldBeSameAs(on);
    offToOn.Triggers.ShouldHaveSingleItem().SignalType.ShouldBe(typeof(Toggle));

    region.Outgoing(on).Select(static t => t.Triggers[0].Name).ShouldBe(["Toggle", "Smash"]);
    region.Incoming(on).ShouldHaveSingleItem().Source.ShouldBeSameAs(off);
    await Task.CompletedTask;
  }

  public static async Task EntryAndExit_Should_KeepTheAuthorsBehaviors()
  {
    StateMachineDefinition definition = PowerMachine.Definition();
    State on = definition.Regions[0].Subvertices.OfType<State>().Single(static s => s.Id.Equals(Power.On));
    Lamp lamp = new();

    on.Entry.ShouldBeOfType<Action<Lamp>>()(lamp);
    on.Exit.ShouldBeOfType<Action<Lamp>>()(lamp);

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
