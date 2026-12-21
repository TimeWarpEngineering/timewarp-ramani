#region Purpose
// Materialize covers the shapes the ledger lacks: multi-valued and optional slots, inline record values,
// and a one-to-one pair of required ends.
#endregion

using TimeWarp.Ramani.Classes;
using TimeWarp.Ramani.Classes.Examples.Roster;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Objects")]
public class RosterMaterialize_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<RosterMaterialize_Given_>();

  public static async Task MultiValuedSlots_Should_BecomeLists()
  {
    Team team = ObjectModel.Of(RosterModel.Definition())
      .Instance<Colour>("navy", static colourInstanceBuilder => colourInstanceBuilder.Slot("Hex", "#000080"))
      .Instance<Team>("blues", static teamInstanceBuilder => teamInstanceBuilder
        .Slot("Name", "Blues")
        .Slot("Tags", "north", "founded-1900")
        .Slot("Colours", ObjectModel.Ref("navy"), new Colour { Hex = "#FFFFFF" })
        .Link("Members", "ada", "bo"))
      .Instance<Member>("ada", static memberInstanceBuilder => memberInstanceBuilder.Slot("Name", "Ada").Slot("Position", Position.Keeper))
      .Instance<Member>("bo", static memberInstanceBuilder => memberInstanceBuilder.Slot("Name", "Bo"))
      .Build()
      .Materialize<Team>("blues");

    team.Tags.ShouldBe(["north", "founded-1900"]);
    team.Motto.ShouldBeNull();
    team.Colours.Select(static colour => colour.Hex).ShouldBe(["#000080", "#FFFFFF"]);
    team.Members.Select(static member => member.Name).ShouldBe(["Ada", "Bo"]);
    team.Members[0].Position.ShouldBe(Position.Keeper);
    team.Members[1].Position.ShouldBeNull();
    team.Members[0].Team!.Name.ShouldBe("Blues");
    team.Members[0].Team!.Members.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task RequiredOneToOne_Should_MaterializeWithAShell()
  {
    Captain captain = ObjectModel.Of(RosterModel.Definition())
      .Instance<Captain>("cap", static captainInstanceBuilder => captainInstanceBuilder.Slot("Name", "Cap").Link("Badge", "badge"))
      .Instance<Badge>("badge", static badgeInstanceBuilder => badgeInstanceBuilder.Slot("Code", "C1"))
      .Build()
      .Materialize<Captain>("cap");

    captain.Badge.Code.ShouldBe("C1");
    captain.Badge.Holder.Name.ShouldBe("Cap");
    captain.Badge.Holder.ShouldNotBeSameAs(captain);
    await Task.CompletedTask;
  }
}
