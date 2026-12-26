#region Purpose
// Driver coverage for the profile reader and the generator's profile diagnostics (CM013 to CM016).
#endregion
#region Design
// Profile declares the stereotypes every chain here uses. The chains name them qualified, so no using
// directive has to come before it. The extracted model is read from the tracked extraction step.
//
// Stereotype:
// The first stereotype the first class of the only extracted model carries.
#endregion

using Microsoft.CodeAnalysis;
using TimeWarp.Ramani.Classes.Generators;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Generator")]
public class ClassModelGeneratorProfiles_Given_
{
  private const string Profile = """
    public enum Persistence { Table, View }

    public abstract class DomainProfile : Profile
    {
      [Extends(Metaclass.Class)]
      public abstract record Entity(string? Schema = null) : Stereotype;

      public sealed record AggregateRoot(string Table, string? Schema = null, bool Audited = false, Persistence Persistence = Persistence.Table, long Size = 0) : Entity(Schema);

      [Extends(Metaclass.Enumeration)]
      public sealed record Lookup(int Size) : Stereotype;

      [Extends(Metaclass.Association)]
      public sealed record Owned : Stereotype;

      [Extends(Metaclass.Generalization)]
      public sealed record Specializes : Stereotype;

      [Extends(Metaclass.Class)]
      public sealed record Tagged(string[]? Tags = null) : Stereotype;

      [Extends(Metaclass.Class)]
      public sealed record Sized(int? Size = null, Persistence? Mode = null, long? Rows = 3, int? Count = null) : Stereotype;
    }

    [Profile("Commands")]
    public abstract class CommandProfile : Profile
    {
      [Extends(Metaclass.Operation, IsRequired = true)]
      public sealed record Command : Stereotype;
    }

    [Profile("Strict")]
    public abstract class StrictProfile : Profile
    {
      [Extends(Metaclass.Class, IsRequired = true)]
      public abstract record Kind : Stereotype;

      public sealed record Thing : Kind;
    }

    [Extends(Metaclass.Class)]
    public sealed record Unowned : Stereotype;

    """;

  [ModuleInitializer]
  internal static void Register() => RegisterTests<ClassModelGeneratorProfiles_Given_>();

  public static async Task NamedPositionalAndOmittedTags_Should_BeRead()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .ApplyProfile<DomainProfile>()
      .Class("Role", static role => role
        .Attribute("Code", "string")
        .Apply(new DomainProfile.AggregateRoot("roles", Persistence: Persistence.View, Size: 5)))
      """
    );

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBeEmpty();
    classModelGeneratorRun.GeneratedSources.ShouldHaveSingleItem();
    ClassModelStereotype classModelStereotype = Stereotype(classModelGeneratorRun);
    classModelStereotype.TypeName.ShouldBe("DomainProfile.AggregateRoot");
    classModelStereotype.Name.ShouldBe("AggregateRoot");
    classModelStereotype.ProfileTypeName.ShouldBe("DomainProfile");
    classModelStereotype.MetaclassesEquatableArray.ShouldBe(["Class"]);
    classModelStereotype.GeneralsEquatableArray.ShouldBe(["DomainProfile.AggregateRoot", "DomainProfile.Entity"]);
    classModelStereotype.TagsEquatableArray.Select(static classModelTag => classModelTag.Name + "=" + (classModelTag.Value ?? "null") + (classModelTag.IsDefault ? " default" : "") + (classModelTag.IsEnum ? " enum" : ""))
      .ShouldBe(["Table=roles", "Schema=null default", "Audited=False default", "Persistence=View enum", "Size=5"]);
    classModelStereotype.TagsEquatableArray[4].Value.ShouldBe(5L);
    await Task.CompletedTask;
  }

  public static async Task OmittedEnumTag_Should_MapTheDefaultToItsMember()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .ApplyProfile<DomainProfile>()
      .Class("Role", static role => role.Apply(new DomainProfile.AggregateRoot(Table: "roles", Audited: true)))
      """
    );

    ClassModelTag classModelTag = Stereotype(classModelGeneratorRun).TagsEquatableArray.Single(static candidateClassModelTag => candidateClassModelTag.Name == "Persistence");
    classModelTag.Value.ShouldBe("Table");
    classModelTag.IsEnum.ShouldBeTrue();
    classModelTag.IsDefault.ShouldBeTrue();
    classModelTag.TypeName.ShouldBe("Persistence");
    Stereotype(classModelGeneratorRun).TagsEquatableArray.Single(static candidateClassModelTag => candidateClassModelTag.Name == "Audited").IsDefault.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task EveryElementKind_Should_CarryItsStereotypes()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .ApplyProfile<DomainProfile>()
      .ApplyProfile<StrictProfile>()
      .Enumeration("Scope").Literal("Tenant").Apply(new DomainProfile.Lookup(1)).Done()
      .Abstract("Principal", static principal => principal.Apply(new StrictProfile.Thing()))
      .Class("Role").Apply(new StrictProfile.Thing()).Done()
      .Class("Grant", static grant => grant.Apply(new StrictProfile.Thing()))
      .Composition("Role", "Grants", "0..*", "Grant", "Role", "1", configure: static grants => grants.Apply(new DomainProfile.Owned()))
      .Generalization("Role", "Principal", static generalization => generalization.Apply(new DomainProfile.Specializes()))
      """
    );

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBeEmpty();
    ClassModelModel classModelModel = classModelGeneratorRun.Extractions.Single().ClassModelExtraction.ClassModelModel!;
    classModelModel.ProfilesEquatableArray.Select(static classModelProfile => classModelProfile.Name).ShouldBe(["DomainProfile", "Strict"]);
    classModelModel.ProfilesEquatableArray[1].ExtensionsEquatableArray.ShouldBe([new ClassModelExtension("StrictProfile.Kind", "Kind", "Class", true)]);
    classModelModel.EnumerationsEquatableArray.Single().StereotypesEquatableArray.Single().Name.ShouldBe("Lookup");
    classModelModel.ClassesEquatableArray.Select(static classModelClass => classModelClass.StereotypesEquatableArray.Single().Name).ShouldBe(["Thing", "Thing", "Thing"]);
    classModelModel.AssociationsEquatableArray.Single().StereotypesEquatableArray.Single().Name.ShouldBe("Owned");
    classModelModel.GeneralizationsEquatableArray.Single().StereotypesEquatableArray.Single().Name.ShouldBe("Specializes");
    await Task.CompletedTask;
  }

  public static async Task WrongMetaclass_Should_ReportCm013AndEmitNothing()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .ApplyProfile<DomainProfile>()
      .Class("Role", static role => role.Apply(new DomainProfile.Lookup(3)))
      """
    );

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["CM013"]);
    classModelGeneratorRun.GeneratorDiagnostics.Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("«Lookup» extends Enumeration");
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task MissingRequiredStereotype_Should_ReportCm014()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .ApplyProfile<StrictProfile>()
      .Class("Box", static box => box.Apply(new StrictProfile.Thing()))
      .Class("Loose").Done()
      """
    );

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["CM014"]);
    classModelGeneratorRun.GeneratorDiagnostics.Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("class 'Loose' has no «Kind». Profile 'Strict'");
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task NonConstantTag_Should_ReportCm015()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .ApplyProfile<DomainProfile>()
      .Class("Role", static role => role.Apply(
        new DomainProfile.AggregateRoot(
          Holder.TableName())))
      """
    );

    Cm015(classModelGeneratorRun).ShouldContain("tag 'Table' of «AggregateRoot» must be a compile-time constant");
    Location location = classModelGeneratorRun.GeneratorDiagnostics.Single().Location;
    int line = location.GetLineSpan().StartLinePosition.Line;
    location.SourceTree!.GetText().Lines[line].ToString().Trim().ShouldBe("Holder.TableName())))");
    await Task.CompletedTask;
  }

  public static async Task NotAnObjectCreation_Should_ReportCm015()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .ApplyProfile<DomainProfile>()
      .Class("Role", static role => role.Apply(Holder.Root))
      """
    );

    Cm015(classModelGeneratorRun).ShouldContain("Apply takes one `new X(...)` argument");
    await Task.CompletedTask;
  }

  public static async Task ObjectInitializer_Should_ReportCm015()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .ApplyProfile<DomainProfile>()
      .Class("Role", static role => role.Apply(new DomainProfile.AggregateRoot("roles") { Schema = "auth" }))
      """
    );

    Cm015(classModelGeneratorRun).ShouldContain("object initializer");
    await Task.CompletedTask;
  }

  public static async Task ArrayTag_Should_ReportCm015()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .ApplyProfile<DomainProfile>()
      .Class("Role", static role => role.Apply(new DomainProfile.Tagged()))
      """
    );

    Cm015(classModelGeneratorRun).ShouldContain("tag 'Tags' of «Tagged» has type 'string[]?'");
    await Task.CompletedTask;
  }

  public static async Task MissingRequiredTag_Should_ReportCm015()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .ApplyProfile<DomainProfile>()
      .Class("Role", static role => role.Apply(new DomainProfile.AggregateRoot(Schema: "auth")))
      """
    );

    Cm015(classModelGeneratorRun).ShouldContain("«AggregateRoot» is missing required tag 'Table'");
    await Task.CompletedTask;
  }

  public static async Task MistypedTag_Should_ReportCm015()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .ApplyProfile<DomainProfile>()
      .Class("Role", static role => role.Apply(new DomainProfile.AggregateRoot("roles", Audited: "yes")))
      """
    );

    Cm015(classModelGeneratorRun).ShouldContain("do not match its tags");
    await Task.CompletedTask;
  }

  public static async Task ProfileNotApplied_Should_ReportCm016()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .Class("Role", static role => role.Apply(new DomainProfile.AggregateRoot("roles")))
      .Class("Other", static other => other.Apply(new Unowned()))
      """
    );

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["CM016", "CM016"]);
    string[] messages = [.. classModelGeneratorRun.GeneratorDiagnostics.Select(static diagnostic => diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture))];
    messages.ShouldContain(static message => message.Contains("Call ApplyProfile<DomainProfile>()", StringComparison.Ordinal));
    messages.ShouldContain(static message => message.Contains("«Unowned» on class 'Other' is not owned by a profile", StringComparison.Ordinal));
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task NullableTags_Should_ReadTheGivenValues()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .ApplyProfile<DomainProfile>()
      .Class("Box", static box => box.Apply(new DomainProfile.Sized(2, Persistence.View, 3, null)))
      """
    );

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBeEmpty();
    ClassModelStereotype classModelStereotype = Stereotype(classModelGeneratorRun);
    classModelStereotype.TagsEquatableArray.Select(static classModelTag => classModelTag.Name + "=" + (classModelTag.Value ?? "null") + (classModelTag.IsDefault ? " default" : "") + (classModelTag.IsEnum ? " enum" : ""))
      .ShouldBe(["Size=2", "Mode=View enum", "Rows=3 default", "Count=null default"]);
    classModelStereotype.TagsEquatableArray[0].Value.ShouldBe(2);
    classModelStereotype.TagsEquatableArray[2].Value.ShouldBe(3L);
    classModelStereotype.TagsEquatableArray[1].TypeName.ShouldBe("Persistence?");
    await Task.CompletedTask;
  }

  public static async Task RequiredOperationExtension_Should_ReportCm014()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .ApplyProfile<CommandProfile>()
      .Class("Counter", static counter => counter
        .Attribute("Count", "int")
        .Operation<Counter>("Reset", static _ => { }))
      """
    );

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["CM014"]);
    classModelGeneratorRun.GeneratorDiagnostics.Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture)
      .ShouldContain("operation 'Counter.Reset' has no «Command». Profile 'Commands' requires it on every Operation");
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task RepeatedApplyProfile_Should_ReportCm010()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .ApplyProfile<StrictProfile>()
      .ApplyProfile<StrictProfile>()
      .Class("Box", static box => box.Apply(new StrictProfile.Thing()))
      """
    );

    Diagnostic diagnostic = classModelGeneratorRun.GeneratorDiagnostics.ShouldHaveSingleItem();
    diagnostic.Id.ShouldBe("CM010");
    diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("model 'profiled' already applies profile 'Strict'");
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task StereotypeOutsideAProfile_Should_ReportCm016()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .ApplyProfile<DomainProfile>()
      .Class("Other", static other => other.Apply(new Unowned()))
      """
    );

    Diagnostic diagnostic = classModelGeneratorRun.GeneratorDiagnostics.ShouldHaveSingleItem();
    diagnostic.Id.ShouldBe("CM016");
    diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("«Unowned» on class 'Other' is not owned by a profile");
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task UnrelatedEdit_Should_LeaveTheExtractedModelCached()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .ApplyProfile<DomainProfile>()
      .Class("Role", static role => role.Apply(new DomainProfile.AggregateRoot("roles", Persistence: Persistence.View)))
      """
    );

    ClassModelGeneratorRun rerunClassModelGeneratorRun = ClassModelGeneratorDriver.Rerun(classModelGeneratorRun, "public static class Unrelated { public const int Answer = 42; }");

    rerunClassModelGeneratorRun.Extractions.ShouldHaveSingleItem().IncrementalStepRunReason.ShouldBeOneOf(IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged);
    rerunClassModelGeneratorRun.Extractions.Single().ClassModelExtraction.ShouldBe(classModelGeneratorRun.Extractions.Single().ClassModelExtraction);
    await Task.CompletedTask;
  }

  private static ClassModelGeneratorRun Run(string chain)
  {
    string source = Profile + """
      public static class Holder
      {
        public static readonly DomainProfile.AggregateRoot Root = new("roles");

        public static string TableName() => "roles";
      }

      public static class Model
      {
        public static ClassModelDefinition Define() =>
          ClassModel.Named("profiled")

      """ + chain + """

            .Build();
      }
      """;
    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(source);
    classModelGeneratorRun.Exception.ShouldBeNull();
    return classModelGeneratorRun;
  }

  private static ClassModelStereotype Stereotype(ClassModelGeneratorRun classModelGeneratorRun) =>
    classModelGeneratorRun.Extractions.Single().ClassModelExtraction.ClassModelModel!.ClassesEquatableArray[0].StereotypesEquatableArray[0];

  private static string Cm015(ClassModelGeneratorRun classModelGeneratorRun)
  {
    Diagnostic diagnostic = classModelGeneratorRun.GeneratorDiagnostics.ShouldHaveSingleItem();
    diagnostic.Id.ShouldBe("CM015");
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    return diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture);
  }
}
