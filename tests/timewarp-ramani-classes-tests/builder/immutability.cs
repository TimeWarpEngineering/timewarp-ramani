#region Purpose
// A built definition does not share the builder's lists, and a finished nested builder rejects later members.
#endregion

using TimeWarp.Ramani.Classes;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Builder")]
public class Immutability_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Immutability_Given_>();

  public static async Task MutationAfterBuild_Should_LeaveTheDefinitionUnchanged()
  {
    ClassModelBuilder builder = ClassModel.Named("frozen");
    ClassBuilder open = builder.Class("Alpha");
    open.Attribute("Kept", "int");
    ClassModelDefinition definition = open.Done().Build();

    builder.Class("Beta", static beta => beta.Attribute("Late", "int", "2..1"));

    definition.Classes.Count.ShouldBe(1);
    definition.Classes.Single().Name.ShouldBe("Alpha");
    definition.Classes.Single().Attributes.Single().Name.ShouldBe("Kept");
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      () => open.Attribute("Later", "int", "nonsense")
    );
    exception.Message.ShouldContain("already complete");
    definition.Classes.Single().Attributes.Count.ShouldBe(1);
    await Task.CompletedTask;
  }

  public static async Task LiteralAfterDone_Should_LeaveTheEnumerationUnchanged()
  {
    ClassModelBuilder builder = ClassModel.Named("frozen");
    EnumerationBuilder open = builder.Enumeration("Kind");
    open.Literal("Kept");
    ClassModelDefinition definition = open.Done().Build();

    InvalidOperationException exception = Should.Throw<InvalidOperationException>(() => open.Literal("Late"));

    exception.Message.ShouldContain("already complete");
    definition.Enumerations.Single().Literals.ShouldBe(["Kept"]);
    await Task.CompletedTask;
  }
}
