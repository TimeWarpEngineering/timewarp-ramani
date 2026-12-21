#region Purpose
// Run-time coverage for task 043: attribute and association-end configure lambdas, isDerived, navigability,
// and the profile rules over Property elements.
#endregion
#region Design
// GrantsModel is the well-formed chain. Failing chains start from a builder variable, so the generator does
// not read them and the run-time throw is the test. The generated Role and PermissionGrant records are read
// by reflection to show that the emitted shape follows the model.
#endregion

using System.Reflection;
using TimeWarp.Ramani.Classes.Examples.Grants;
using TimeWarp.Ramani.Classes.Uml;
using static TimeWarp.Ramani.Classes.Examples.Grants.GrantsProfile;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Profiles")]
public class PropertyConfigure_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<PropertyConfigure_Given_>();

  public static async Task AttributeLambda_Should_CarryStereotypesAndIsDerived()
  {
    ClassModelDefinition classModelDefinition = GrantsModel.Definition();
    ModelClass roleModelClass = classModelDefinition.Classes.Single(static modelClass => modelClass.Name == "Role");

    classModelDefinition.Diagnostics.ShouldBeEmpty();
    ModelAttribute nameModelAttribute = roleModelClass.Attributes.Single(static modelAttribute => modelAttribute.Name == "Name");
    nameModelAttribute.IsDerived.ShouldBeFalse();
    nameModelAttribute.Stereotype<Column>()!.MaxLength.ShouldBe(64);
    ModelAttribute derivedModelAttribute = roleModelClass.Attributes.Single(static modelAttribute => modelAttribute.Name == "IsProductRole");
    derivedModelAttribute.IsDerived.ShouldBeTrue();
    derivedModelAttribute.Stereotypes.ShouldBeEmpty();
    ModelAttribute aliasesModelAttribute = roleModelClass.Attributes.Single(static modelAttribute => modelAttribute.Name == "Aliases");
    aliasesModelAttribute.Multiplicity.ShouldBe("0..*");
    aliasesModelAttribute.Has<Column>().ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task EndLambdas_Should_CarryNavigabilityAndStereotypes()
  {
    ClassModelDefinition classModelDefinition = GrantsModel.Definition();
    Association compositionAssociation = classModelDefinition.Associations[0];
    Association watchesAssociation = classModelDefinition.Associations[1];

    compositionAssociation.End1AssociationEnd.IsNavigable.ShouldBeTrue();
    compositionAssociation.End1AssociationEnd.Metaclass.ShouldBe(Metaclass.Property);
    compositionAssociation.End1AssociationEnd.Stereotype<OwnedEnd>()!.Table.ShouldBe("role_permissions");
    compositionAssociation.End2AssociationEnd.IsNavigable.ShouldBeFalse();
    compositionAssociation.End2AssociationEnd.Stereotypes.ShouldBeEmpty();
    compositionAssociation.Stereotypes.ShouldBeEmpty();
    watchesAssociation.End1AssociationEnd.IsNavigable.ShouldBeTrue();
    watchesAssociation.End2AssociationEnd.IsNavigable.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task GeneratedRecords_Should_FollowNavigabilityAndIsDerived()
  {
    typeof(Role).GetProperty("Permissions").ShouldNotBeNull();
    typeof(PermissionGrant).GetProperty("Role").ShouldBeNull();
    typeof(Auditor).GetProperty("Watches").ShouldNotBeNull();
    typeof(Role).GetProperty("Auditors").ShouldBeNull();
    PropertyInfo derivedPropertyInfo = typeof(Role).GetProperty("IsProductRole")!;
    derivedPropertyInfo.CanWrite.ShouldBeFalse();
    new Role { Name = "product.admin" }.IsProductRole.ShouldBeTrue();
    new Role { Name = "custom" }.IsProductRole.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task OlderSevenArgumentOverload_Should_StillConfigureTheAssociation()
  {
    Association association = Examples.Profiles.RolesModel.Definition().Associations.Single();

    association.Stereotypes.Single().Name.ShouldBe("Owned");
    association.End1AssociationEnd.IsNavigable.ShouldBeTrue();
    association.End2AssociationEnd.IsNavigable.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task PropertyStereotypeOnAClass_Should_FailCm013()
  {
    ClassModelBuilder classModelBuilder = ClassModel.Named("wrong").ApplyProfile<GrantsProfile>();

    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      () => classModelBuilder.Class("Box", static boxClassBuilder => boxClassBuilder.Apply(new Column())).Build()
    );

    invalidOperationException.Message.ShouldContain("CM013");
    invalidOperationException.Message.ShouldContain("«Column» extends Property");
    await Task.CompletedTask;
  }

  public static async Task ClassStereotypeOnAnEnd_Should_FailCm013()
  {
    ClassModelBuilder classModelBuilder = ClassModel.Named("wrong").ApplyProfile<Examples.Profiles.DomainProfile>();

    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      () => classModelBuilder
        .Class("Box", static boxClassBuilder => boxClassBuilder.Attribute("Name", "string"))
        .Class("Item", static itemClassBuilder => itemClassBuilder.Attribute("Name", "string"))
        .Composition("Box", "Items", "0..*", "Item", "Box", "1", partEnd: static associationEndBuilder => associationEndBuilder.Apply(new Examples.Profiles.DomainProfile.ValueObject()))
        .Build()
    );

    invalidOperationException.Message.ShouldContain("CM013");
    invalidOperationException.Message.ShouldContain("association end 'Item.Box'");
    await Task.CompletedTask;
  }

  public static async Task RequiredPropertyExtension_Should_ReachAttributesAndEnds()
  {
    ClassModelBuilder classModelBuilder = ClassModel.Named("strict").ApplyProfile<KeyedProfile>();

    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      () => classModelBuilder
        .Class("Box", static boxClassBuilder => boxClassBuilder.Attribute("Name", "string", static nameAttributeBuilder => nameAttributeBuilder.Apply(new KeyedProfile.Keyed())))
        .Class("Item", static itemClassBuilder => itemClassBuilder.Attribute("Code", "string", static codeAttributeBuilder => codeAttributeBuilder.Apply(new KeyedProfile.Keyed())))
        .Composition
        (
          "Box", "Items", "0..*",
          "Item", "Box", "1",
          wholeEnd: static associationEndBuilder => associationEndBuilder.Apply(new KeyedProfile.Keyed()),
          partEnd: static associationEndBuilder => associationEndBuilder.NonNavigable()
        )
        .Build()
    );

    invalidOperationException.Message.ShouldContain("CM014");
    invalidOperationException.Message.ShouldContain("association end 'Item.Box' has no «Keyed»");
    await Task.CompletedTask;
  }

  public static async Task RequiredPropertyExtension_Should_PassWhenEveryPropertyCarriesIt()
  {
    ClassModelBuilder classModelBuilder = ClassModel.Named("strict").ApplyProfile<KeyedProfile>();

    ClassModelDefinition classModelDefinition = classModelBuilder
      .Class("Box", static boxClassBuilder => boxClassBuilder.Attribute("Name", "string", static nameAttributeBuilder => nameAttributeBuilder.Apply(new KeyedProfile.Keyed())))
      .Class("Item", static itemClassBuilder => itemClassBuilder.Attribute("Code", "string", static codeAttributeBuilder => codeAttributeBuilder.Apply(new KeyedProfile.Keyed())))
      .Composition
      (
        "Box", "Items", "0..*",
        "Item", "Box", "1",
        wholeEnd: static associationEndBuilder => associationEndBuilder.Apply(new KeyedProfile.Keyed()),
        partEnd: static associationEndBuilder => associationEndBuilder.NonNavigable().Apply(new KeyedProfile.Keyed())
      )
      .Build();

    classModelDefinition.Diagnostics.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task EndConstraint_Should_RunAsCm017()
  {
    ClassModelBuilder classModelBuilder = ClassModel.Named("constrained").ApplyProfile<EndProfile>();

    ClassModelDefinition classModelDefinition = classModelBuilder
      .Class("Box", static boxClassBuilder => boxClassBuilder.Attribute("Name", "string"))
      .Class("Item", static itemClassBuilder => itemClassBuilder.Attribute("Code", "string"))
      .Association("Box", "Items", "0..*", "Item", "Boxes", "0..*", end1: static associationEndBuilder => associationEndBuilder.Apply(new EndProfile.Single()))
      .Build();

    ConformanceDiagnostic conformanceDiagnostic = classModelDefinition.Diagnostics.ShouldHaveSingleItem();
    conformanceDiagnostic.Id.ShouldBe("CM017");
    conformanceDiagnostic.Message.ShouldContain("association end 'Box.Items' fails constraint 'SingleValued' of «Single»");
    await Task.CompletedTask;
  }

  public static async Task CompletedBuilders_Should_RefuseLaterCalls()
  {
    AttributeBuilder? capturedAttributeBuilder = null;
    AssociationEndBuilder? capturedAssociationEndBuilder = null;
    ClassModelBuilder classModelBuilder = ClassModel.Named("late");
    classModelBuilder
      .Class("Box", attributeBoxClassBuilder => attributeBoxClassBuilder.Attribute("Name", "string", attributeBuilder => capturedAttributeBuilder = attributeBuilder))
      .Class("Item", static itemClassBuilder => itemClassBuilder.Attribute("Code", "string"))
      .Composition("Box", "Items", "0..*", "Item", "Box", "1", partEnd: associationEndBuilder => capturedAssociationEndBuilder = associationEndBuilder)
      .Build();

    Should.Throw<InvalidOperationException>(() => capturedAttributeBuilder!.Derived()).Message.ShouldContain("Attribute 'Box.Name' is already complete");
    Should.Throw<InvalidOperationException>(() => capturedAssociationEndBuilder!.NonNavigable()).Message.ShouldContain("Association end 'Item.Box' is already complete");
    await Task.CompletedTask;
  }

  [Profile("Keyed")]
  public abstract class KeyedProfile : Profile
  {
    [Extends(Metaclass.Property, IsRequired = true)]
    public sealed record Keyed : Stereotype;
  }

  [Profile("Ends")]
  public abstract class EndProfile : Profile
  {
    [Extends(Metaclass.Property)]
    public sealed record Single : Stereotype
    {
      [StereotypeConstraint("SingleValued")]
      public static bool SingleValued(AssociationEnd extendedAssociationEnd) => Multiplicity.TryParse(extendedAssociationEnd.Multiplicity)?.Upper == 1;
    }
  }
}
