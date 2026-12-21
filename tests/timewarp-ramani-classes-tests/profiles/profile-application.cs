#region Purpose
// Run-time profile behaviour: applied stereotypes, tagged values, generalization and constraints.
#endregion
#region Design
// RolesModel is the well-formed model the generator also reads. The failing chains here are built from a
// variable, so the generator does not see them as one chain and they need no severity override. Widget is
// a hand-written IModelRecord, so a chain built from a variable can declare an operation.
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
    classModelDefinition.Diagnostics.ShouldNotContain(static conformanceDiagnostic => conformanceDiagnostic.Id == "CM017");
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
      .Class("Role", static roleClassBuilder => roleClassBuilder
        .Attribute("Code", "string")
        .Apply(new AggregateRoot("roles", Persistence: Persistence.Table)))
      .Build();

    TaggedValue taggedValue = classModelDefinition.Classes[0].Stereotypes[0].TaggedValues.Single(static valueTaggedValue => valueTaggedValue.Name == "Persistence");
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
      .Class("Role", static roleClassBuilder => roleClassBuilder.Apply(new AggregateRoot("roles")))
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
      .Class("Box", static boxClassBuilder => boxClassBuilder.Apply(new StrictProfile.Thing()))
      .Build();

    classModelDefinition.ProfileApplications.Single().ProfileName.ShouldBe("StrictProfile");
    classModelDefinition.Classes[0].Has<StrictProfile.Kind>().ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task NullableTags_Should_ReadTheGivenValues()
  {
    ClassModelBuilder classModelBuilder = ClassModel.Named("sized").ApplyProfile<SizingProfile>();
    ClassModelDefinition classModelDefinition = classModelBuilder
      .Class("Box", static boxClassBuilder => boxClassBuilder.Apply(new SizingProfile.Sized(2, Persistence.View, 3)))
      .Build();

    TaggedValue[] taggedValues = [.. classModelDefinition.Classes[0].Stereotypes[0].TaggedValues];
    taggedValues.Select(static taggedValue => taggedValue.ToString()).ShouldBe(["Size = 2", "Mode = View", "Rows = 3"]);
    taggedValues.Select(static taggedValue => taggedValue.IsDefault).ShouldBe([false, false, true]);
    taggedValues[0].Value.ShouldBe(2);
    taggedValues[1].Value.ShouldBe(Persistence.View);
    taggedValues[2].Value.ShouldBe(3L);
    await Task.CompletedTask;
  }

  public static async Task RequiredOperationExtension_Should_FailCm014()
  {
    ClassModelBuilder classModelBuilder = ClassModel.Named("commands").ApplyProfile<CommandProfile>();

    string message = Should.Throw<InvalidOperationException>
    (
      () => classModelBuilder.Class("Widget", static widgetClassBuilder => widgetClassBuilder.Operation<Widget>("Spin", static _ => { })).Build()
    ).Message;

    message.ShouldContain("CM014");
    message.ShouldContain("operation 'Widget.Spin' has no «Command»");
    await Task.CompletedTask;
  }

  private sealed record Widget : IModelRecord<Widget>
  {
    static string IModelRecord<Widget>.ClassName => "Widget";

    static Widget IModelRecord<Widget>.Materialize(InstanceReader instanceReader) => new();

    static IReadOnlyList<InvariantViolation> IModelRecord<Widget>.Violations(Widget record) => [];
  }

  public abstract class SizingProfile : Profile
  {
    [Extends(Metaclass.Class)]
    public sealed record Sized(int? Size = null, Persistence? Mode = null, long? Rows = 3) : Stereotype;
  }

  public abstract class CommandProfile : Profile
  {
    [Extends(Metaclass.Operation, IsRequired = true)]
    public sealed record Command : Stereotype;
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
