#region Purpose
// The class diagram draws applied stereotypes: «Name» annotations, the tagged-value compartment and
// stereotype labels on relations.
#endregion
#region Design
// RolesModel gives Role two stereotypes, and only «AggregateRoot» has non-default tags, so its tag lines
// carry no stereotype prefix. The two-tagged chain is built from a variable so the generator ignores it.
#endregion

using TimeWarp.Pele;
using TimeWarp.Pele.Diagrams.Class;
using TimeWarp.Ramani.Classes.Examples.Profiles;
using TimeWarp.Ramani.Classes.Pele;
using static TimeWarp.Ramani.Classes.Examples.Profiles.DomainProfile;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Pele")]
public class StereotypeNotation_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<StereotypeNotation_Given_>();

  public static async Task Role_Should_ShowStereotypesAndNonDefaultTags()
  {
    ClassDb classDb = RamaniClassDiagram.ToClassDb(RolesModel.Definition());
    ClassNode roleClassNode = classDb.ClassesOrderedDictionary["Role"];

    roleClassNode.Annotations.ShouldBe(["AggregateRoot", "ValueObject"]);
    roleClassNode.TaggedValues.ShouldBe(["{Table = \"roles\"}", "{Audited = true}", "{Persistence = View}"]);
    classDb.ClassesOrderedDictionary["Scope"].Annotations.ShouldBe(["enumeration", "Lookup"]);
    classDb.ClassesOrderedDictionary["Scope"].TaggedValues.ShouldBe(["{Size = 2}"]);
    classDb.ClassesOrderedDictionary["Principal"].Annotations.ShouldBe(["abstract"]);
    classDb.ClassesOrderedDictionary["Principal"].TaggedValues.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Relations_Should_CarryTheirStereotypes()
  {
    ClassDb classDb = RamaniClassDiagram.ToClassDb(RolesModel.Definition());

    classDb.Relations.Single(static classRelation => classRelation.Id2 == "Grant").Title.ShouldBe("«Owned»");
    classDb.Relations.Single(static classRelation => classRelation.Id2 == "Principal").Title.ShouldBe("«Specializes»");
    await Task.CompletedTask;
  }

  public static async Task Render_Should_DrawTheStereotypeAndTagLines()
  {
    RenderResult renderResult = RamaniClassDiagram.Render(RolesModel.Definition());

    renderResult.Svg.ShouldContain("«AggregateRoot»");
    renderResult.Svg.ShouldContain("«ValueObject»");
    renderResult.Svg.ShouldContain("Persistence = View");
    renderResult.Svg.ShouldContain("Audited = true");
    renderResult.Svg.ShouldNotContain("Schema = null");
    renderResult.Svg.ShouldContain("«Owned»");
    await Task.CompletedTask;
  }

  public static async Task TwoTaggedStereotypes_Should_PrefixEachLine()
  {
    ClassModelBuilder classModelBuilder = ClassModel.Named("two").ApplyProfile<DomainProfile>().ApplyProfile<TagProfile>();
    ClassModelDefinition classModelDefinition = classModelBuilder
      .Class("Role", static roleClassBuilder => roleClassBuilder
        .Attribute("Code", "string")
        .Apply(new AggregateRoot("roles"))
        .Apply(new TagProfile.Audit("ops")))
      .Build();

    ClassNode roleClassNode = RamaniClassDiagram.ToClassDb(classModelDefinition).ClassesOrderedDictionary["Role"];

    roleClassNode.TaggedValues.ShouldBe(["«AggregateRoot» {Table = \"roles\"}", "«Audit» {Owner = \"ops\"}"]);
    await Task.CompletedTask;
  }

  public abstract class TagProfile : Profile
  {
    [Extends(Metaclass.Class)]
    public sealed record Audit(string Owner) : Stereotype;
  }
}
