#region Purpose
// The class diagram draws task 043's notation: `/name` for a derived attribute, end stereotypes on the end
// label, no compartment line for a non-navigable end, and an open arrowhead for one-way navigability.
#endregion
#region Design
// GrantsModel has a composition whose part end is non-navigable and a plain association whose second end is
// non-navigable. The reverse case (only End2 navigable on a plain association) is built from a variable,
// so the generator does not read it.
#endregion

using TimeWarp.Pele;
using TimeWarp.Pele.Diagrams.Class;
using TimeWarp.Ramani.Classes.Examples.Grants;
using TimeWarp.Ramani.Classes.Pele;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Pele")]
public class NavigabilityNotation_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<NavigabilityNotation_Given_>();

  public static async Task DerivedAttribute_Should_BeDrawnWithASlash()
  {
    ClassNode roleClassNode = RamaniClassDiagram.ToClassDb(GrantsModel.Definition()).ClassesOrderedDictionary["Role"];

    roleClassNode.Members.Select(static classMember => classMember.Id).ShouldBe(["Name : string [1]", "/IsProductRole : bool [1]", "Aliases : string [0..*]", "Permissions : PermissionGrant [0..*]"]);
    roleClassNode.Members[0].Stereotypes.ShouldBe(["Column"]);
    roleClassNode.Members[3].Stereotypes.ShouldBe(["OwnedEnd"]);
    await Task.CompletedTask;
  }

  public static async Task NonNavigableEnd_Should_HaveNoCompartmentLine()
  {
    ClassDb classDb = RamaniClassDiagram.ToClassDb(GrantsModel.Definition());

    classDb.ClassesOrderedDictionary["PermissionGrant"].Members.Select(static classMember => classMember.Id).ShouldBe(["PermissionId : string [1]"]);
    classDb.ClassesOrderedDictionary["Auditor"].Members.Select(static classMember => classMember.Id).ShouldBe(["Name : string [1]", "Watches : Role [0..*]"]);
    await Task.CompletedTask;
  }

  public static async Task OneWayComposition_Should_KeepTheDiamondAndPointAtThePart()
  {
    ClassRelation classRelation = RamaniClassDiagram.ToClassDb(GrantsModel.Definition()).Relations.Single(static relationClassRelation => relationClassRelation.Id2 == "PermissionGrant");

    classRelation.ClassRelationEnds.Type1RelationEnd.Type.ShouldBe(ClassDb.RelationComposition);
    classRelation.ClassRelationEnds.Type2RelationEnd.Type.ShouldBe(ClassDb.RelationDependency);
    classRelation.RelationTitle1.ShouldBe("Role 1");
    classRelation.RelationTitle2.ShouldBe("«OwnedEnd» Permissions 0..*");
    await Task.CompletedTask;
  }

  public static async Task OneWayAssociation_Should_PointAtTheNavigableType()
  {
    ClassRelation forwardClassRelation = RamaniClassDiagram.ToClassDb(GrantsModel.Definition()).Relations.Single(static classRelation => classRelation.Id1 == "Auditor");
    forwardClassRelation.ClassRelationEnds.Type1RelationEnd.IsNone.ShouldBeTrue();
    forwardClassRelation.ClassRelationEnds.Type2RelationEnd.Type.ShouldBe(ClassDb.RelationDependency);

    ClassModelBuilder classModelBuilder = ClassModel.Named("reverse");
    ClassModelDefinition classModelDefinition = classModelBuilder
      .Class("Auditor", static auditorClassBuilder => auditorClassBuilder.Attribute("Name", "string"))
      .Class("Role", static roleClassBuilder => roleClassBuilder.Attribute("Name", "string"))
      .Association("Auditor", "Watches", "0..*", "Role", "Auditors", "0..*", end1: static associationEndBuilder => associationEndBuilder.NonNavigable())
      .Build();
    ClassRelation reverseClassRelation = RamaniClassDiagram.ToClassDb(classModelDefinition).Relations.Single();

    reverseClassRelation.ClassRelationEnds.Type1RelationEnd.Type.ShouldBe(ClassDb.RelationDependency);
    reverseClassRelation.ClassRelationEnds.Type2RelationEnd.IsNone.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task Render_Should_DrawTheDerivedSlashAndTheEndStereotype()
  {
    RenderResult renderResult = RamaniClassDiagram.Render(GrantsModel.Definition());

    renderResult.Svg.ShouldContain("/IsProductRole");
    renderResult.Svg.ShouldContain("«OwnedEnd» Permissions");
    renderResult.Svg.ShouldNotContain("Role : Role");
    await Task.CompletedTask;
  }
}
