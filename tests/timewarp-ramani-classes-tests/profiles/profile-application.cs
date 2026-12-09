#region Purpose
// Run-time profile behaviour: applied stereotypes, tagged values, generalization and constraints.
#endregion
#region Design
// RolesModel is the well-formed model the generator also reads. The failing chains here are built from a
// variable, so the generator does not see them as one chain and they need no severity override.
#endregion

using TimeWarp.Ramani.Classes;
using TimeWarp.Ramani.Classes.Uml;
using TimeWarp.Ramani.Classes.Examples.Profiles;
using static TimeWarp.Ramani.Classes.Examples.Profiles.DomainProfile;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Profiles")]
public class ProfileApplication_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ProfileApplication_Given_>();

  public static async Task RolesModel_Should_RecordTheProfileApplication()
  {
    ClassModelDefinition classModelDefinition = RolesModel.Definition();

    ProfileApplication profileApplication = classModelDefinition.ProfileApplications.ShouldHaveSingleItem();
    profileApplication.ProfileName.ShouldBe("TimeWarpDomain");
    profileApplication.ProfileType.ShouldBe(typeof(DomainProfile));
    profileApplication.Extensions.Select(static extension => extension.StereotypeName + ":" + extension.Metaclass)
      .ShouldBe(["Entity:Class", "ValueObject:Class", "Column:Property", "Owned:Association", "Lookup:Enumeration", "Specializes:Generalization"]);
    classModelDefinition.Diagnostics.ShouldNotContain(static diagnostic => diagnostic.Id == "CM017");
    await Task.CompletedTask;
  }

  public static async Task Role_Should_CarryBothStereotypesInOrder()
  {
    ModelClass roleModelClass = RolesModel.Definition().Classes.Single(static modelClass => modelClass.Name == "Role");

    roleModelClass.Stereotypes.Select(static appliedStereotype => appliedStereotype.Name).ShouldBe(["AggregateRoot", "ValueObject"]);
    roleModelClass.Has<AggregateRoot>().ShouldBeTrue();
    roleModelClass.Has<Entity>().ShouldBeTrue();
    roleModelClass.Has<Lookup>().ShouldBeFalse();
    roleModelClass.Stereotype<AggregateRoot>()!.Table.ShouldBe("roles");
    roleModelClass.Stereotypes[0].ProfileType.ShouldBe(typeof(DomainProfile));
    roleModelClass.Stereotypes[0].Metaclasses.ShouldBe([Metaclass.Class]);
    await Task.CompletedTask;
  }

  public static async Task AggregateRoot_Should_ReadGivenAndDefaultTags()
  {
    AppliedStereotype appliedStereotype = RolesModel.Definition().Classes.Single(static modelClass => modelClass.Name == "Role").Stereotypes[0];

    appliedStereotype.TaggedValues.Select(static taggedValue => taggedValue.ToString())
      .ShouldBe(["Table = \"roles\"", "Schema = null", "Audited = true", "Persistence = View"]);
    appliedStereotype.TaggedValues.Select(static taggedValue => taggedValue.IsDefault).ShouldBe([false, true, false, false]);
    appliedStereotype.TaggedValues[3].Value.ShouldBe(Persistence.View);
    await Task.CompletedTask;
  }

  public static async Task EnumTagAtItsDefault_Should_BeDefault()
  {
    ClassModelBuilder classModelBuilder = ClassModel.Named("defaults").ApplyProfile<DomainProfile>();
    ClassModelDefinition classModelDefinition = classModelBuilder
      .Class("Role", static role => role
        .Attribute("Code", "string")
        .Apply(new AggregateRoot("roles", Persistence: Persistence.Table)))
      .Build();

    TaggedValue taggedValue = classModelDefinition.Classes[0].Stereotypes[0].TaggedValues.Single(static value => value.Name == "Persistence");
    taggedValue.IsDefault.ShouldBeTrue();
    taggedValue.Value.ShouldBe(Persistence.Table);
    await Task.CompletedTask;
  }

  public static async Task OtherElements_Should_CarryTheirStereotypes()
  {
    ClassModelDefinition classModelDefinition = RolesModel.Definition();

    classModelDefinition.Enumerations.Single().Stereotype<Lookup>()!.Size.ShouldBe(2);
    classModelDefinition.Associations.Single().Has<Owned>().ShouldBeTrue();
    classModelDefinition.Generalizations.Single().Has<Specializes>().ShouldBeTrue();
    classModelDefinition.Classes.Single(static modelClass => modelClass.Name == "Principal").Stereotypes.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task FailedConstraint_Should_WarnCm017()
  {
    ClassModelBuilder classModelBuilder = ClassModel.Named("empty").ApplyProfile<DomainProfile>();
    ClassModelDefinition classModelDefinition = classModelBuilder
      .Class("Role", static role => role.Apply(new AggregateRoot("roles")))
      .Build();

    ConformanceDiagnostic conformanceDiagnostic = classModelDefinition.Diagnostics.ShouldHaveSingleItem();
    conformanceDiagnostic.Id.ShouldBe("CM017");
    conformanceDiagnostic.ConformanceSeverity.ShouldBe(ConformanceSeverity.Warning);
    conformanceDiagnostic.Message.ShouldContain("HasAttributes");
    conformanceDiagnostic.Message.ShouldContain("«AggregateRoot»");
    await Task.CompletedTask;
  }

  public static async Task GeneralTypedValue_Should_Throw()
  {
    Entity entity = new AggregateRoot("roles");
    ClassBuilder classBuilder = ClassModel.Named("typed").ApplyProfile<DomainProfile>().Class("Role");

    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(() => classBuilder.Apply(entity));

    invalidOperationException.Message.ShouldContain("new AggregateRoot(...)");
    await Task.CompletedTask;
  }

  public static async Task MalformedConstraint_Should_Throw()
  {
    ClassBuilder classBuilder = ClassModel.Named("malformed").ApplyProfile<BrokenProfile>().Class("Role");

    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(() => classBuilder.Apply(new BrokenProfile.Broken()));

    invalidOperationException.Message.ShouldContain("'NotBool'");
    await Task.CompletedTask;
  }

  public static async Task SecondApplication_Should_Throw()
  {
    ClassModelBuilder classModelBuilder = ClassModel.Named("twice").ApplyProfile<DomainProfile>();

    Should.Throw<InvalidOperationException>(() => classModelBuilder.ApplyProfile<DomainProfile>()).Message.ShouldContain("already applies");
    await Task.CompletedTask;
  }

  public static async Task UnnamedProfile_Should_UseTheClassName()
  {
    ClassModelBuilder classModelBuilder = ClassModel.Named("strict").ApplyProfile<StrictProfile>();
    ClassModelDefinition classModelDefinition = classModelBuilder
      .Class("Box", static box => box.Apply(new StrictProfile.Thing()))
      .Build();

    classModelDefinition.ProfileApplications.Single().ProfileName.ShouldBe("StrictProfile");
    classModelDefinition.Classes[0].Has<StrictProfile.Kind>().ShouldBeTrue();
    await Task.CompletedTask;
  }

  public abstract class BrokenProfile : Profile
  {
    [Extends(Metaclass.Class)]
    public sealed record Broken : Stereotype
    {
      [StereotypeConstraint("NotBool")]
      public static int NotBool(ModelClass extendedModelClass) => extendedModelClass.Attributes.Count;
    }
  }
}
