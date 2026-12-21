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
    ClassModelBuilder classModelBuilder = ClassModel.Named("frozen");
    ClassBuilder openClassBuilder = classModelBuilder.Class("Alpha");
    openClassBuilder.Attribute("Kept", "int");
    ClassModelDefinition classModelDefinition = openClassBuilder.Done().Build();

    classModelBuilder.Class("Beta", static betaClassBuilder => betaClassBuilder.Attribute("Late", "int", "2..1"));

    classModelDefinition.Classes.Count.ShouldBe(1);
    classModelDefinition.Classes.Single().Name.ShouldBe("Alpha");
    classModelDefinition.Classes.Single().Attributes.Single().Name.ShouldBe("Kept");
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      () => openClassBuilder.Attribute("Later", "int", "nonsense")
    );
    invalidOperationException.Message.ShouldContain("already complete");
    classModelDefinition.Classes.Single().Attributes.Count.ShouldBe(1);
    await Task.CompletedTask;
  }

  public static async Task LiteralAfterDone_Should_LeaveTheEnumerationUnchanged()
  {
    ClassModelBuilder classModelBuilder = ClassModel.Named("frozen");
    EnumerationBuilder openEnumerationBuilder = classModelBuilder.Enumeration("Kind");
    openEnumerationBuilder.Literal("Kept");
    ClassModelDefinition classModelDefinition = openEnumerationBuilder.Done().Build();

    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(() => openEnumerationBuilder.Literal("Late"));

    invalidOperationException.Message.ShouldContain("already complete");
    classModelDefinition.Enumerations.Single().Literals.ShouldBe(["Kept"]);
    await Task.CompletedTask;
  }
}
