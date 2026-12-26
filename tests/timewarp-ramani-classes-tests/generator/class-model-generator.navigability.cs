#region Purpose
// Driver coverage for task 043 in the generator: attribute and end configure lambdas, isDerived,
// navigability, the Property profile rules and CM012 on a non-navigable end.
#endregion
#region Design
// Profile declares Property stereotypes and one class stereotype. Run wraps a chain in a model type; the
// derived attribute's implementation is passed as a hand-written partial, so the output compilation shows
// that the emitted partial property and the missing navigation compile.
//
// Model:
// The only extracted model.
#endregion

using Microsoft.CodeAnalysis;
using TimeWarp.Ramani.Classes.Generators;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Generator")]
public class ClassModelGeneratorNavigability_Given_
{
  private const string Profile = """
    public abstract class GrantsProfile : Profile
    {
      [Extends(Metaclass.Property)]
      public sealed record Column(int MaxLength = 0) : Stereotype;

      [Extends(Metaclass.Class)]
      public sealed record Root : Stereotype;
    }

    public abstract class KeyedProfile : Profile
    {
      [Extends(Metaclass.Property, IsRequired = true)]
      public sealed record Keyed : Stereotype;
    }

    """;

  private const string RoleChain = """
    .ApplyProfile<GrantsProfile>()
    .Class("Role", static role => role
      .Attribute("Name", "string", static name => name.Apply(new GrantsProfile.Column(MaxLength: 64)))
      .Attribute("IsProductRole", "bool", static flag => flag.Derived())
      .Attribute("Codes", "string", "0..*", configure: static codes => codes.Apply(new GrantsProfile.Column())))
    .Class("PermissionGrant", static grant => grant.Attribute("PermissionId", "string"))
    .Composition("Role", "Permissions", "0..*", "PermissionGrant", "Role", "1", static end => end.Apply(new GrantsProfile.Column()), static end => end.NonNavigable())
    """;

  private const string RolePartial = """
    public partial record Role
    {
      public partial bool IsProductRole => Name.Length > 0;
    }
    """;

  [ModuleInitializer]
  internal static void Register() => RegisterTests<ClassModelGeneratorNavigability_Given_>();

  public static async Task AttributeAndEndLambdas_Should_BeRead()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run(RoleChain, RolePartial);

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBeEmpty();
    ClassModelClass roleClassModelClass = Model(classModelGeneratorRun).ClassesEquatableArray[0];
    roleClassModelClass.AttributesEquatableArray.Select(static classModelAttribute => classModelAttribute.Name + (classModelAttribute.IsDerived ? " derived" : "") + " " + string.Join(",", classModelAttribute.StereotypesEquatableArray.Select(static classModelStereotype => classModelStereotype.Name)))
      .ShouldBe(["Name Column", "IsProductRole derived ", "Codes Column"]);
    roleClassModelClass.AttributesEquatableArray[2].ClassModelMultiplicity.ShouldBe(new ClassModelMultiplicity("0..*", 0, null));
    ClassModelAssociation classModelAssociation = Model(classModelGeneratorRun).AssociationsEquatableArray.Single();
    classModelAssociation.IsNavigable1.ShouldBeTrue();
    classModelAssociation.Stereotypes1EquatableArray.Single().Name.ShouldBe("Column");
    classModelAssociation.IsNavigable2.ShouldBeFalse();
    classModelAssociation.Stereotypes2EquatableArray.ShouldBeEmpty();
    classModelAssociation.StereotypesEquatableArray.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task DerivedAndNonNavigable_Should_ShapeTheEmittedRecords()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run(RoleChain, RolePartial);

    string source = classModelGeneratorRun.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString();
    source.ShouldContain("  public partial bool IsProductRole { get; }\n");
    source.ShouldNotContain("IsProductRole = reader");
    source.ShouldContain("Permissions = reader.List<PermissionGrant>(\"Permissions\"),");
    source.ShouldNotContain("public required Role Role");
    source.ShouldNotContain("reader.Value<Role>(\"Role\")");
    classModelGeneratorRun.CompilationDiagnostics.Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task DerivedWithoutAnImplementation_Should_NotCompile()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run(RoleChain);

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBeEmpty();
    classModelGeneratorRun.CompilationDiagnostics.ShouldContain(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error && diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Contains("IsProductRole", StringComparison.Ordinal));
    await Task.CompletedTask;
  }

  public static async Task ReorderedArgumentsAndPositionalFirstEnd_Should_MatchTheBuilder()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .Class(configure: static role => role.Attribute(typeName: "string", name: "Title"), name: "Role")
      .Class("Grant", static grant => grant.Operation<Grant>("Check", static operation => operation
        .Pre(predicate: static current => current.Owner.Title.Length > 0, name: "HasTitle")))
      .Association("Role", "Grants", "0..*", "Grant", "Owner", "1", static end => end.NonNavigable())
      """
    );

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBeEmpty();
    ClassModelClass roleClassModelClass = Model(classModelGeneratorRun).ClassesEquatableArray[0];
    roleClassModelClass.Name.ShouldBe("Role");
    roleClassModelClass.AttributesEquatableArray.Single().Name.ShouldBe("Title");
    ClassModelAssociation classModelAssociation = Model(classModelGeneratorRun).AssociationsEquatableArray.Single();
    classModelAssociation.IsNavigable1.ShouldBeFalse();
    classModelAssociation.IsNavigable2.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task NamedEndArguments_Should_BindByName()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .ApplyProfile<GrantsProfile>()
      .Class("Auditor", static auditor => auditor.Attribute("Name", "string"))
      .Class("Role", static role => role.Attribute("Name", "string"))
      .Association(end2: static end => end.NonNavigable().Apply(new GrantsProfile.Column()), type2: "Role", role2: "Auditors", multiplicity2: "0..*", type1: "Auditor", role1: "Watches", multiplicity1: "0..*")
      .Aggregation("Role", "Leads", "0..*", "Auditor", "LeadOf", "0..1", partEnd: static end => end.NonNavigable(), configure: null)
      """
    );

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBeEmpty();
    ClassModelAssociation watchesClassModelAssociation = Model(classModelGeneratorRun).AssociationsEquatableArray[0];
    watchesClassModelAssociation.IsNavigable1.ShouldBeTrue();
    watchesClassModelAssociation.IsNavigable2.ShouldBeFalse();
    watchesClassModelAssociation.Stereotypes2EquatableArray.Single().Name.ShouldBe("Column");
    ClassModelAssociation leadsClassModelAssociation = Model(classModelGeneratorRun).AssociationsEquatableArray[1];
    leadsClassModelAssociation.IsNavigable1.ShouldBeTrue();
    leadsClassModelAssociation.IsNavigable2.ShouldBeFalse();
    string source = classModelGeneratorRun.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString();
    source.ShouldContain("Watches");
    source.ShouldNotContain("Auditors");
    source.ShouldNotContain("LeadOf");
    await Task.CompletedTask;
  }

  public static async Task UnknownCallInAnAttributeLambda_Should_ReportCm010()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .Class("Role", static role => role.Attribute("Name", "string", static name => name.NonNavigable()))
      """
    );

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldContain("CM010");
    classModelGeneratorRun.GeneratorDiagnostics.First(static diagnostic => diagnostic.Id == "CM010").GetMessage(System.Globalization.CultureInfo.InvariantCulture)
      .ShouldContain("unrecognized call 'NonNavigable' in a configure lambda");
    await Task.CompletedTask;
  }

  public static async Task UnknownCallInAnEndLambda_Should_ReportCm010()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .Class("Role", static role => role.Attribute("Name", "string"))
      .Class("Grant", static grant => grant.Attribute("Code", "string"))
      .Composition("Role", "Grants", "0..*", "Grant", "Role", "1", partEnd: static end => end.Derived())
      """
    );

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldContain("CM010");
    classModelGeneratorRun.GeneratorDiagnostics.First(static diagnostic => diagnostic.Id == "CM010").GetMessage(System.Globalization.CultureInfo.InvariantCulture)
      .ShouldContain("unrecognized call 'Derived' in a configure lambda");
    await Task.CompletedTask;
  }

  public static async Task ClassStereotypeOnAnAttribute_Should_ReportCm013()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .ApplyProfile<GrantsProfile>()
      .Class("Role", static role => role.Attribute("Name", "string", static name => name.Apply(new GrantsProfile.Root())))
      """
    );

    Diagnostic diagnostic = classModelGeneratorRun.GeneratorDiagnostics.ShouldHaveSingleItem();
    diagnostic.Id.ShouldBe("CM013");
    diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("attribute 'Role.Name'");
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task RequiredPropertyExtension_Should_ReportCm014OnAnEnd()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .ApplyProfile<KeyedProfile>()
      .Class("Role", static role => role.Attribute("Name", "string", static name => name.Apply(new KeyedProfile.Keyed())))
      .Class("Grant", static grant => grant.Attribute("Code", "string", static code => code.Apply(new KeyedProfile.Keyed())))
      .Composition("Role", "Grants", "0..*", "Grant", "Role", "1", wholeEnd: static end => end.Apply(new KeyedProfile.Keyed()), partEnd: static end => end.NonNavigable())
      """
    );

    Diagnostic diagnostic = classModelGeneratorRun.GeneratorDiagnostics.ShouldHaveSingleItem();
    diagnostic.Id.ShouldBe("CM014");
    diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("association end 'Grant.Role' has no «Keyed»");
    await Task.CompletedTask;
  }

  public static async Task ConditionThroughANonNavigableEnd_Should_ReportCm012()
  {
    const string Source = """
      public static class Model
      {
        public static ClassModelDefinition Define() =>
          ClassModel.Named("grants")
            .Class("Role", static role => role.Attribute("Name", "string"))
            .Class("Grant", static grant => grant
              .Attribute("Code", "string")
              .Operation<Grant>("Revoke", static operation => operation
                .Pre("HasRole", static revoked => revoked.Role.Name.Length > 0)))
            .Composition("Role", "Grants", "0..*", "Grant", "Role", "1", partEnd: static end => end.NonNavigable())
            .Build();
      }
      """;

    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Source);

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldContain("CM012");
    classModelGeneratorRun.GeneratorDiagnostics.First(static diagnostic => diagnostic.Id == "CM012").GetMessage(System.Globalization.CultureInfo.InvariantCulture)
      .ShouldContain("'Role' is a non-navigable end, so 'Grant' has no property for it");
    await Task.CompletedTask;
  }

  private static ClassModelGeneratorRun Run(string chain, params string[] partials)
  {
    string source = Profile + """
      public static class Model
      {
        public static ClassModelDefinition Define() =>
          ClassModel.Named("grants")

      """ + chain + """

            .Build();
      }
      """;
    return ClassModelGeneratorDriver.Run(source, "", partials);
  }

  private static ClassModelModel Model(ClassModelGeneratorRun classModelGeneratorRun) =>
    classModelGeneratorRun.Extractions.Single().ClassModelExtraction.ClassModelModel!;
}
