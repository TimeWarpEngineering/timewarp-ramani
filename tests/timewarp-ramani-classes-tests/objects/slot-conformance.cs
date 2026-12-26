#region Purpose
// Conformance cases for the slot rules: OM003 (declared attribute), OM004 (value type), OM005 (multiplicity).
#endregion

using TimeWarp.Ramani.Classes;
using TimeWarp.Ramani.Classes.Examples;
using TimeWarp.Ramani.Classes.Examples.Roster;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Objects")]
public class SlotConformance_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<SlotConformance_Given_>();

  public static async Task UnknownAttribute_Should_FailOm003()
  {
    string message = Fail(static rosterObjectModelBuilder => rosterObjectModelBuilder.Instance<Kit>("kit", static kitInstanceBuilder => kitInstanceBuilder.Slot("Number", 9).Slot("Size", "L")));

    message.ShouldStartWith("OM003");
    message.ShouldContain("class 'Kit' has no attribute 'Size'");
    await Task.CompletedTask;
  }

  public static async Task RoleAsSlot_Should_FailOm003WithALinkHint()
  {
    string message = Fail
    (
      static rosterObjectModelBuilder => rosterObjectModelBuilder.Instance<Member>("ada", static memberInstanceBuilder => memberInstanceBuilder.Slot("Name", "Ada").Slot("Team", ObjectModel.Ref("blues")))
    );

    message.ShouldStartWith("OM003");
    message.ShouldContain("Write it as a Link");
    await Task.CompletedTask;
  }

  public static async Task WrongPrimitive_Should_FailOm004()
  {
    string message = Fail(static rosterObjectModelBuilder => rosterObjectModelBuilder.Instance<Kit>("kit", static kitInstanceBuilder => kitInstanceBuilder.Slot("Number", "nine")));

    message.ShouldStartWith("OM004");
    message.ShouldContain("\"nine\" is a 'String', not a 'int'");
    await Task.CompletedTask;
  }

  public static async Task GloballyQualifiedDateOnly_Should_AcceptADateAndRejectAString()
  {
    ClassModelDefinition classModelDefinition = ClassModel.Named("calendar")
      .Class("Appointment", static appointmentClassBuilder => appointmentClassBuilder.Attribute("Day", "global::System.DateOnly"))
      .Build();

    ObjectModelDefinition objectModelDefinition = ObjectModel.Of(classModelDefinition)
      .Instance<Appointment>("visit", static appointmentInstanceBuilder => appointmentInstanceBuilder.Slot("Day", new DateOnly(2026, 11, 6)))
      .Build();

    objectModelDefinition.Diagnostics.ShouldBeEmpty();
    objectModelDefinition.Materialize<Appointment>("visit").Day.ShouldBe(new DateOnly(2026, 11, 6));

    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      () => ObjectModel.Of(classModelDefinition)
        .Instance<Appointment>("visit", static appointmentInstanceBuilder => appointmentInstanceBuilder.Slot("Day", "2026-11-06"))
        .Build()
    );

    invalidOperationException.Message.ShouldStartWith("OM004");
    invalidOperationException.Message.ShouldContain("not a 'global::System.DateOnly'");
    await Task.CompletedTask;
  }

  public static async Task IntForDecimal_Should_FailOm004()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => ObjectModel.Of(LedgerModel.Definition())
        .Instance<Money>("money", static moneyInstanceBuilder => moneyInstanceBuilder.Slot("Amount", 100).Slot("Currency", "EUR"))
        .Build()
    );

    invalidOperationException.Message.ShouldStartWith("OM004");
    invalidOperationException.Message.ShouldContain("not a 'decimal'");
    await Task.CompletedTask;
  }

  public static async Task WrongEnumeration_Should_FailOm004()
  {
    string message = Fail(static rosterObjectModelBuilder => rosterObjectModelBuilder.Instance<Member>("ada", static memberInstanceBuilder => memberInstanceBuilder.Slot("Name", "Ada").Slot("Position", EntrySide.Debit)));

    message.ShouldStartWith("OM004");
    message.ShouldContain("not a literal of enumeration 'Position'");
    await Task.CompletedTask;
  }

  public static async Task UndefinedLiteral_Should_FailOm004()
  {
    string message = Fail(static rosterObjectModelBuilder => rosterObjectModelBuilder.Instance<Member>("ada", static memberInstanceBuilder => memberInstanceBuilder.Slot("Name", "Ada").Slot("Position", (Position)42)));

    message.ShouldStartWith("OM004");
    await Task.CompletedTask;
  }

  public static async Task ReferenceToTheWrongClass_Should_FailOm004()
  {
    string message = Fail
    (
      static rosterObjectModelBuilder => rosterObjectModelBuilder
        .Instance<Member>("ada", static memberInstanceBuilder => memberInstanceBuilder.Slot("Name", "Ada"))
        .Instance<Team>("blues", static teamInstanceBuilder => teamInstanceBuilder.Slot("Name", "Blues").Slot("Colours", ObjectModel.Ref("ada")))
    );

    message.ShouldStartWith("OM004");
    message.ShouldContain("'ada' is a 'Member', not a 'Colour'");
    await Task.CompletedTask;
  }

  public static async Task ReferenceToNoInstance_Should_FailOm004()
  {
    string message = Fail(static rosterObjectModelBuilder => rosterObjectModelBuilder.Instance<Team>("blues", static teamInstanceBuilder => teamInstanceBuilder.Slot("Name", "Blues").Slot("Colours", ObjectModel.Ref("navy"))));

    message.ShouldStartWith("OM004");
    message.ShouldContain("'navy' names no declared instance");
    await Task.CompletedTask;
  }

  public static async Task NullAmongValues_Should_FailOm004()
  {
    string message = Fail(static rosterObjectModelBuilder => rosterObjectModelBuilder.Instance<Team>("blues", static teamInstanceBuilder => teamInstanceBuilder.Slot("Name", "Blues").Slot("Tags", "a", null)));

    message.ShouldStartWith("OM004");
    message.ShouldContain("null is not a value");
    await Task.CompletedTask;
  }

  public static async Task MissingRequiredSlot_Should_FailOm005()
  {
    string message = Fail(static rosterObjectModelBuilder => rosterObjectModelBuilder.Instance<Member>("ada").Done());

    message.ShouldStartWith("OM005");
    message.ShouldContain("no slot for 'Member.Name' [1]");
    await Task.CompletedTask;
  }

  public static async Task TooManyValues_Should_FailOm005()
  {
    string message = Fail(static rosterObjectModelBuilder => rosterObjectModelBuilder.Instance<Team>("blues", static teamInstanceBuilder => teamInstanceBuilder.Slot("Name", "Blues").Slot("Motto", "Up", "Onward")));

    message.ShouldStartWith("OM005");
    message.ShouldContain("has 2 value(s); 'Team.Motto' is [0..1]");
    await Task.CompletedTask;
  }

  public static async Task LoneNull_Should_BeAnEmptySlot()
  {
    ObjectModelDefinition objectModelDefinition = ObjectModel.Of(RosterModel.Definition())
      .Instance<Team>("blues", static teamInstanceBuilder => teamInstanceBuilder.Slot("Name", "Blues").Slot("Motto", null))
      .Build();

    objectModelDefinition.Diagnostics.ShouldBeEmpty();
    objectModelDefinition.Materialize<Team>("blues").Motto.ShouldBeNull();
    await Task.CompletedTask;
  }

  private static string Fail(Func<ObjectModelBuilder, ObjectModelBuilder> configure) =>
    Should.Throw<InvalidOperationException>(() => configure(ObjectModel.Of(RosterModel.Definition())).Build()).Message;
}
