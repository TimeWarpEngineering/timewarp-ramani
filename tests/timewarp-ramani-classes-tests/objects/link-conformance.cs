#region Purpose
// Failing inputs for the link rules: OM006 (resolvable, once), OM007 (end multiplicity), OM008 (composite owner).
#endregion

using TimeWarp.Ramani.Classes;
using TimeWarp.Ramani.Classes.Examples.Roster;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Objects")]
public class LinkConformance_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<LinkConformance_Given_>();

  public static async Task UnknownRole_Should_FailOm006()
  {
    string message = Fail(static roster => Blues(roster, static team => team.Link("Coach", "ada")));

    message.ShouldStartWith("OM006");
    message.ShouldContain("class 'Team' has no association end 'Coach'");
    await Task.CompletedTask;
  }

  public static async Task AttributeAsLink_Should_FailOm006WithASlotHint()
  {
    string message = Fail(static roster => Blues(roster, static team => team.Link("Motto", "ada")));

    message.ShouldStartWith("OM006");
    message.ShouldContain("Write it as a Slot");
    await Task.CompletedTask;
  }

  public static async Task UnknownTarget_Should_FailOm006()
  {
    string message = Fail(static roster => Blues(roster, static team => team.Link("Members", "ghost")));

    message.ShouldStartWith("OM006");
    message.ShouldContain("no instance named 'ghost'");
    await Task.CompletedTask;
  }

  public static async Task TargetOfTheWrongClass_Should_FailOm006()
  {
    string message = Fail
    (
      static roster => Blues(roster, static team => team.Link("Members", "kit"))
        .Instance<Kit>("kit", static kit => kit.Slot("Number", 9))
    );

    message.ShouldStartWith("OM006");
    message.ShouldContain("'kit' is a 'Kit', not a 'Member'");
    await Task.CompletedTask;
  }

  public static async Task BothDirections_Should_FailOm006AsADuplicate()
  {
    string message = Fail
    (
      static roster => Blues(roster, static team => team.Link("Members", "ada"))
        .Instance<Member>("ada", static member => member.Slot("Name", "Ada").Link("Team", "blues"))
    );

    message.ShouldStartWith("OM006");
    message.ShouldContain("already linked");
    await Task.CompletedTask;
  }

  public static async Task MissingRequiredLink_Should_FailOm007()
  {
    string message = Fail(static roster => roster.Instance<Captain>("cap", static captain => captain.Slot("Name", "Cap")));

    message.ShouldStartWith("OM007");
    message.ShouldContain("has 0 'Badge' link(s); 'Captain.Badge' is [1]");
    await Task.CompletedTask;
  }

  public static async Task TooManyLinks_Should_FailOm007()
  {
    string message = Fail
    (
      static roster => Blues(roster, static team => team.Link("Captain", "cap-1", "cap-2"))
        .Instance<Captain>("cap-1", static captain => captain.Slot("Name", "One").Link("Badge", "badge-1"))
        .Instance<Captain>("cap-2", static captain => captain.Slot("Name", "Two").Link("Badge", "badge-2"))
        .Instance<Badge>("badge-1", static badge => badge.Slot("Code", "B1"))
        .Instance<Badge>("badge-2", static badge => badge.Slot("Code", "B2"))
    );

    message.ShouldStartWith("OM007");
    message.ShouldContain("'blues' has 2 'Captain' link(s); 'Team.Captain' is [0..1]");
    await Task.CompletedTask;
  }

  public static async Task PartWithoutItsRequiredOwner_Should_FailOm008()
  {
    string message = Fail(static roster => roster.Instance<Kit>("kit", static kit => kit.Slot("Number", 9)));

    message.ShouldStartWith("OM008");
    message.ShouldContain("'kit' has no composite owner; 'Kit.Team' is [1]");
    await Task.CompletedTask;
  }

  public static async Task PartWithTwoOwners_Should_FailOm008()
  {
    string message = Fail
    (
      static roster => Blues(roster, static team => team.Link("Members", "ada"))
        .Instance<Team>("reds", static team => team.Slot("Name", "Reds").Link("Members", "ada"))
        .Instance<Member>("ada", static member => member.Slot("Name", "Ada"))
    );

    message.ShouldStartWith("OM008");
    message.ShouldContain("'ada' has 2 composite owners (blues, reds)");
    await Task.CompletedTask;
  }

  public static async Task OwnershipCycle_Should_FailOm008()
  {
    string message = Fail
    (
      static roster => roster
        .Instance<Folder>("a", static folder => folder.Slot("Title", "A").Link("Children", "b"))
        .Instance<Folder>("b", static folder => folder.Slot("Title", "B").Link("Children", "a"))
    );

    message.ShouldStartWith("OM008");
    message.ShouldContain("owns itself");
    await Task.CompletedTask;
  }

  public static async Task OptionalOwner_Should_Conform()
  {
    ObjectModelDefinition objectModelDefinition = ObjectModel.Of(RosterModel.Definition())
      .Instance<Member>("ada", static member => member.Slot("Name", "Ada"))
      .Build();

    objectModelDefinition.Diagnostics.ShouldBeEmpty();
    objectModelDefinition.Materialize<Member>("ada").Team.ShouldBeNull();
    await Task.CompletedTask;
  }

  private static ObjectModelBuilder Blues(ObjectModelBuilder rosterObjectModelBuilder, Action<InstanceBuilder> configure) =>
    rosterObjectModelBuilder.Instance<Team>("blues", team =>
    {
      team.Slot("Name", "Blues");
      configure(team);
    });

  private static string Fail(Func<ObjectModelBuilder, ObjectModelBuilder> configure) =>
    Should.Throw<InvalidOperationException>(() => configure(ObjectModel.Of(RosterModel.Definition())).Build()).Message;
}
