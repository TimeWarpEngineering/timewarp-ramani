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
    ObjectModelBuilder objectModelBuilder = ObjectModel.Of(RosterModel.Definition())
      .Instance<Member>("ada", static memberInstanceBuilder => memberInstanceBuilder.Slot("Name", "Ada"));

    Should.Throw<InvalidOperationException>(() => objectModelBuilder.Instance<Member>("ada").Done()).Message.ShouldContain("already declared");
    await Task.CompletedTask;
  }

  public static async Task DuplicateSlot_Should_Throw()
  {
    InstanceBuilder adaInstanceBuilder = ObjectModel.Of(RosterModel.Definition()).Instance<Member>("ada").Slot("Name", "Ada");

    Should.Throw<InvalidOperationException>(() => adaInstanceBuilder.Slot("Name", "Bo")).Message.ShouldContain("already has a slot");
    await Task.CompletedTask;
  }

  public static async Task DoneInsideTheLambda_Should_Throw()
  {
    Should.Throw<InvalidOperationException>
    (
      static () => ObjectModel.Of(RosterModel.Definition()).Instance<Member>("ada", static memberInstanceBuilder => memberInstanceBuilder.Done())
    ).Message.ShouldContain("lambda");
    await Task.CompletedTask;
  }

  public static async Task CompletedInstance_Should_RefuseMoreSlots()
  {
    InstanceBuilder adaInstanceBuilder = ObjectModel.Of(RosterModel.Definition()).Instance<Member>("ada").Slot("Name", "Ada");
    adaInstanceBuilder.Done();

    Should.Throw<InvalidOperationException>(() => adaInstanceBuilder.Slot("Position", Position.Striker)).Message.ShouldContain("already complete");
    Should.Throw<InvalidOperationException>(() => adaInstanceBuilder.Done()).Message.ShouldContain("already complete");
    await Task.CompletedTask;
  }

  public static async Task UnfinishedInstance_Should_NotBeInTheModel()
  {
    ObjectModelBuilder objectModelBuilder = ObjectModel.Of(RosterModel.Definition());
    objectModelBuilder.Instance<Member>("ghost").Slot("Name", "Ghost");

    objectModelBuilder.Build().Instances.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task LaterInstance_Should_NotChangeABuiltDefinition()
  {
    ObjectModelBuilder objectModelBuilder = ObjectModel.Of(RosterModel.Definition())
      .Instance<Member>("ada", static memberInstanceBuilder => memberInstanceBuilder.Slot("Name", "Ada"));
    ObjectModelDefinition objectModelDefinition = objectModelBuilder.Build();

    objectModelBuilder.Instance<Member>("bo", static memberInstanceBuilder => memberInstanceBuilder.Slot("Name", "Bo"));

    objectModelDefinition.Instances.ShouldHaveSingleItem().Name.ShouldBe("ada");
    objectModelDefinition.Instances[0].ClassName.ShouldBe("Member");
    objectModelDefinition.Instances[0].Slots.ShouldHaveSingleItem().Values.ShouldBe(["Ada"]);
    await Task.CompletedTask;
  }

  public static async Task NullClassModel_Should_Throw()
  {
    Should.Throw<ArgumentNullException>(static () => ObjectModel.Of(null!));
    Should.Throw<ArgumentException>(static () => ObjectModel.Ref(""));
    await Task.CompletedTask;
  }
}
