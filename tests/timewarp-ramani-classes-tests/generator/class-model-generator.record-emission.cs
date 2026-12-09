#region Purpose
// Driver coverage for `.Records(RecordEmission.Off)`: another generator owns the model's code, so Ramani emits nothing for it.
#endregion
#region Design
// The model sits in namespace Domain, and Domain also has a hand-written Role, the type another generator
// would own. With records off the output compilation has exactly one Role and no error. With records on
// the same input has a second Role from Ramani and does not compile. That contrast is what shows the
// first test would catch a second type. Diagnostics stay on with records off: the model is still
// validated and its CM ids are still reported by Ramani.
//
// HandWrittenRole:
// The Role another generator would emit, written by hand here.
//
// Run:
// Wraps a chain in the Domain model holder and runs the driver with HandWrittenRole.
//
// Model:
// The only extracted model.
#endregion

using Microsoft.CodeAnalysis;
using TimeWarp.Ramani.Classes.Generators;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Generator")]
public class ClassModelGeneratorRecordEmission_Given_
{
  private const string HandWrittenRole = """
    namespace Domain
    {
      public sealed class Role
      {
        public string Name { get; init; } = "";
      }
    }
    """;

  [ModuleInitializer]
  internal static void Register() => RegisterTests<ClassModelGeneratorRecordEmission_Given_>();

  public static async Task RecordsOff_Should_EmitNoSecondType()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .Records(RecordEmission.Off)
      .Class("Role", static role => role.Attribute("Name", "string"))
      .Enumeration("RoleKind", static kind => kind.Literal("Product").Literal("Custom"))
      """
    );

    classModelGeneratorRun.Exception.ShouldBeNull();
    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBeEmpty();
    Model(classModelGeneratorRun).ClassModelRecordEmission.ShouldBe(ClassModelRecordEmission.Off);
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    classModelGeneratorRun.CompilationDiagnostics.Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
    INamedTypeSymbol roleNamedTypeSymbol = classModelGeneratorRun.Compilation.GetTypeByMetadataName("Domain.Role").ShouldNotBeNull();
    roleNamedTypeSymbol.DeclaringSyntaxReferences.ShouldHaveSingleItem();
    roleNamedTypeSymbol.IsRecord.ShouldBeFalse();
    classModelGeneratorRun.Compilation.GetTypeByMetadataName("Domain.RoleKind").ShouldBeNull();
    await Task.CompletedTask;
  }

  public static async Task RecordsOn_Should_EmitTheSecondTypeThatOffSuppresses()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .Records(RecordEmission.On)
      .Class("Role", static role => role.Attribute("Name", "string"))
      """
    );

    Model(classModelGeneratorRun).ClassModelRecordEmission.ShouldBe(ClassModelRecordEmission.On);
    classModelGeneratorRun.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString().ShouldContain("record Role");
    classModelGeneratorRun.CompilationDiagnostics.ShouldContain(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error && diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Contains("Role", StringComparison.Ordinal));
    await Task.CompletedTask;
  }

  public static async Task NoRecordsCall_Should_EmitRecords()
  {
    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run
    (
      """
      namespace Domain
      {
        public static class RolesModel
        {
          public static ClassModelDefinition Define() =>
            ClassModel.Named("roles")
              .Class("Grant", static grant => grant.Attribute("Code", "string"))
              .Build();
        }
      }
      """
    );

    Model(classModelGeneratorRun).ClassModelRecordEmission.ShouldBe(ClassModelRecordEmission.On);
    classModelGeneratorRun.GeneratedSources.ShouldHaveSingleItem();
    classModelGeneratorRun.CompilationDiagnostics.Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task RecordsOffWithAWarning_Should_StillReportIt()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .Records(RecordEmission.Off)
      .Abstract("Party", static party => party.Attribute("Name", "string"))
      """
    );

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["CM004"]);
    Model(classModelGeneratorRun).ClassModelRecordEmission.ShouldBe(ClassModelRecordEmission.Off);
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task RecordsOffWithAnError_Should_StillReportIt()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .Records(RecordEmission.Off)
      .Class("Role", static role => role.Attribute("Name", "string"))
      .Generalization("Role", "Missing")
      """
    );

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldContain("CM005");
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task NonConstantRecordsArgument_Should_ReportCm010()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .Records(System.Enum.Parse<RecordEmission>("Off"))
      .Class("Role", static role => role.Attribute("Name", "string"))
      """
    );

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldContain("CM010");
    classModelGeneratorRun.GeneratorDiagnostics.First(static diagnostic => diagnostic.Id == "CM010").GetMessage(System.Globalization.CultureInfo.InvariantCulture)
      .ShouldContain("Records argument must be a constant RecordEmission.On or RecordEmission.Off");
    await Task.CompletedTask;
  }

  private static ClassModelGeneratorRun Run(string chain)
  {
    string source = """
      namespace Domain
      {
        public static class RolesModel
        {
          public static ClassModelDefinition Define() =>
            ClassModel.Named("roles")

      """ + chain + """

              .Build();
        }
      }
      """;
    return ClassModelGeneratorDriver.Run(source, "", HandWrittenRole);
  }

  private static ClassModelModel Model(ClassModelGeneratorRun classModelGeneratorRun) =>
    classModelGeneratorRun.Extractions.Single().ClassModelExtraction.ClassModelModel!;
}
