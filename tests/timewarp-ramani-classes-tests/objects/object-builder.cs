#region Purpose
// The object-model builder rejects an ambiguous chain at once and hands out an immutable definition.
#endregion

using TimeWarp.Ramani.Classes;
using TimeWarp.Ramani.Classes.Examples.Roster;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Objects")]
public class ObjectBuilder_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ObjectBuilder_Given_>();

  public static async Task DuplicateInstanceName_Should_Throw()
  {
    ObjectModelBuilder builder = ObjectModel.Of(RosterModel.Definition())
      .Instance<Member>("ada", static member => member.Slot("Name", "Ada"));

    Should.Throw<InvalidOperationException>(() => builder.Instance<Member>("ada").Done()).Message.ShouldContain("already declared");
    await Task.CompletedTask;
  }

  public static async Task DuplicateSlot_Should_Throw()
  {
    InstanceBuilder ada = ObjectModel.Of(RosterModel.Definition()).Instance<Member>("ada").Slot("Name", "Ada");

    Should.Throw<InvalidOperationException>(() => ada.Slot("Name", "Bo")).Message.ShouldContain("already has a slot");
    await Task.CompletedTask;
  }

  public static async Task DoneInsideTheLambda_Should_Throw()
  {
    Should.Throw<InvalidOperationException>
    (
      static () => ObjectModel.Of(RosterModel.Definition()).Instance<Member>("ada", static member => member.Done())
    ).Message.ShouldContain("lambda");
    await Task.CompletedTask;
  }

  public static async Task CompletedInstance_Should_RefuseMoreSlots()
  {
    InstanceBuilder ada = ObjectModel.Of(RosterModel.Definition()).Instance<Member>("ada").Slot("Name", "Ada");
    ada.Done();

    Should.Throw<InvalidOperationException>(() => ada.Slot("Position", Position.Striker)).Message.ShouldContain("already complete");
    Should.Throw<InvalidOperationException>(() => ada.Done()).Message.ShouldContain("already complete");
    await Task.CompletedTask;
  }

  public static async Task UnfinishedInstance_Should_NotBeInTheModel()
  {
    ObjectModelBuilder builder = ObjectModel.Of(RosterModel.Definition());
    builder.Instance<Member>("ghost").Slot("Name", "Ghost");

    builder.Build().Instances.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task LaterInstance_Should_NotChangeABuiltDefinition()
  {
    ObjectModelBuilder builder = ObjectModel.Of(RosterModel.Definition())
      .Instance<Member>("ada", static member => member.Slot("Name", "Ada"));
    ObjectModelDefinition built = builder.Build();

    builder.Instance<Member>("bo", static member => member.Slot("Name", "Bo"));

    built.Instances.ShouldHaveSingleItem().Name.ShouldBe("ada");
    built.Instances[0].ClassName.ShouldBe("Member");
    built.Instances[0].Slots.ShouldHaveSingleItem().Values.ShouldBe(["Ada"]);
    await Task.CompletedTask;
  }

  public static async Task NullClassModel_Should_Throw()
  {
    Should.Throw<ArgumentNullException>(static () => ObjectModel.Of(null!));
    Should.Throw<ArgumentException>(static () => ObjectModel.Ref(""));
    await Task.CompletedTask;
  }
}
