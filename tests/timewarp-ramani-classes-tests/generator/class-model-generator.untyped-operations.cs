#region Purpose
// The Generators.Sources reader reads untyped operations, `Operation("Name", lambda)`, and reports CM018 on a records-on model.
#endregion
#region Design
// The chains run through the in-process driver, which compiles the same reader files the Sources package
// ships. Records off: the operation is on the model with IsUntyped, its TypeName as written, nothing is
// emitted and nothing is reported. Records on: CM018, and the model is not emitted. A Pre inside an
// untyped lambda does not compile against OperationSignatureBuilder, and the reader still says why (CM010).
//
// Run:
// Wraps a chain in a Domain model holder and runs the driver.
//
// Role:
// The Role class of the only extracted model.
#endregion

using TimeWarp.Ramani.Classes.Generators;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Generator")]
public class ClassModelGeneratorUntypedOperations_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ClassModelGeneratorUntypedOperations_Given_>();

  public static async Task Bounds_Should_DistinguishSingleOptionalAndCollection()
  {
    ClassModelMultiplicity requiredClassModelMultiplicity = ClassModelMultiplicity.Parse("01");
    requiredClassModelMultiplicity.IsSingle.ShouldBeTrue();
    requiredClassModelMultiplicity.IsOptional.ShouldBeFalse();
    ClassModelMultiplicity optionalClassModelMultiplicity = ClassModelMultiplicity.Parse(" 0..1 ");
    optionalClassModelMultiplicity.Text.ShouldBe(" 0..1 ");
    optionalClassModelMultiplicity.IsSingle.ShouldBeTrue();
    optionalClassModelMultiplicity.IsOptional.ShouldBeTrue();
    ClassModelMultiplicity.Parse("0").IsOptional.ShouldBeFalse();
    ClassModelMultiplicity.Parse("0..0").IsOptional.ShouldBeFalse();
    ClassModelMultiplicity.Parse("2").IsCollection.ShouldBeTrue();
    ClassModelMultiplicity.Parse("*").IsCollection.ShouldBeTrue();
    ClassModelMultiplicity.Parse("1..*").Upper.ShouldBeNull();
    ClassModelMultiplicity.Parse("2..1").IsValid.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task RecordsOff_Should_ReadTheOperation()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .Records(RecordEmission.Off)
      .Class("Role", static role => role
        .Attribute("Name", "string")
        .Operation("Rename", static rename => rename
          .Parameter("name", "string")
          .Parameter("reason", "string?", "0..1")
          .Returns("Role", "0..1")))
      """
    );

    classModelGeneratorRun.Exception.ShouldBeNull();
    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBeEmpty();
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    ClassModelOperation classModelOperation = Role(classModelGeneratorRun).OperationsEquatableArray.AsArray().ShouldHaveSingleItem();
    classModelOperation.Name.ShouldBe("Rename");
    classModelOperation.IsUntyped.ShouldBeTrue();
    classModelOperation.ParametersEquatableArray.AsArray().ShouldBe
    (
      [
        new ClassModelParameter("name", "string", ClassModelMultiplicity.OneClassModelMultiplicity),
        new ClassModelParameter("reason", "string?", new ClassModelMultiplicity("0..1", 0, 1)),
      ]
    );
    classModelOperation.ReturnType.ShouldBe("Role");
    classModelOperation.ReturnClassModelMultiplicity.Text.ShouldBe("0..1");
    classModelOperation.ConditionsEquatableArray.AsArray().ShouldBeEmpty();
    classModelOperation.IsGuarded.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task NestedClassForm_Should_ReadTheOperation()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .Records(RecordEmission.Off)
      .Class("Role")
        .Operation("Revoke", static revoke => revoke.Parameter("code", "string"))
        .Done()
      """
    );

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBeEmpty();
    ClassModelOperation classModelOperation = Role(classModelGeneratorRun).OperationsEquatableArray.AsArray().ShouldHaveSingleItem();
    classModelOperation.IsUntyped.ShouldBeTrue();
    classModelOperation.ParametersEquatableArray.AsArray().ShouldHaveSingleItem().TypeName.ShouldBe("string");
    await Task.CompletedTask;
  }

  public static async Task TypedOperation_Should_NotBeUntyped()
  {
    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.RunExample();

    ClassModelOperation classModelOperation = classModelGeneratorRun.Extractions.Single().ClassModelExtraction.ClassModelModel!
      .ClassesEquatableArray.AsArray().Single(static classModelClass => classModelClass.Name == "JournalEntry")
      .OperationsEquatableArray.AsArray().Single(static operationClassModelOperation => operationClassModelOperation.Name == "Post");
    classModelOperation.IsUntyped.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task RecordsOn_Should_ReportCm018AndEmitNothing()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .Class("Role", static role => role
        .Attribute("Name", "string")
        .Operation("Rename", static rename => rename.Parameter("name", "string")))
      """
    );

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["CM018"]);
    classModelGeneratorRun.GeneratorDiagnostics.Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture)
      .ShouldBe("Class model 'roles': operation 'Role.Rename' is untyped, and the model emits records. Use Operation<Role> or call .Records(RecordEmission.Off)");
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task PreOnAnUntypedOperation_Should_ReportCm010()
  {
    ClassModelGeneratorRun classModelGeneratorRun = Run
    (
      """
      .Records(RecordEmission.Off)
      .Class("Role", static role => role
        .Attribute("Name", "string")
        .Operation("Rename", static rename => rename
          .Parameter("name", "string")
          .Pre("Named", static before => before.Name != "")))
      """
    );

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["CM010"]);
    classModelGeneratorRun.GeneratorDiagnostics.Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture)
      .ShouldContain("Pre needs the record: untyped operation 'Role.Rename' takes only Parameter and Returns");
    classModelGeneratorRun.CompilationDiagnostics.ShouldContain(static diagnostic => diagnostic.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error);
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
    return ClassModelGeneratorDriver.Run(source);
  }

  private static ClassModelClass Role(ClassModelGeneratorRun classModelGeneratorRun) =>
    classModelGeneratorRun.Extractions.Single().ClassModelExtraction.ClassModelModel!
      .ClassesEquatableArray.AsArray().Single(static classModelClass => classModelClass.Name == "Role");
}
