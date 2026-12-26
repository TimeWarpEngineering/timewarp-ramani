#region Purpose
// Check CM007 against the same member names in the generator and runtime builder.
#endregion

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Generator")]
public class ClassModelMemberNames_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ClassModelMemberNames_Given_>();

  public static async Task ReservedAttribute_Should_ReportCm007()
  {
    string[] names = ["Entry", "Clone", "EqualityContract", "Equals", "GetHashCode", "ToString", "PrintMembers", "Violations"];
    foreach (string name in names)
    {
      CheckGenerator($""".Class("Entry", static item => item.Attribute("{name}", "string").Invariant("Valid", "true"))""");

      ClassModelBuilder classModelBuilder = ClassModel.Named("bad");
      classModelBuilder.Class("Entry", itemClassBuilder => itemClassBuilder.Attribute(name, "string").Invariant("Valid", "true"));
      Should.Throw<InvalidOperationException>(() => classModelBuilder.Build()).Message.ShouldContain("CM007");
    }

    await Task.CompletedTask;
  }

  public static async Task ReservedOperation_Should_ReportCm007()
  {
    string[] names = ["Entry", "Clone"];
    foreach (string name in names)
    {
      CheckGenerator($"""
        .Records(RecordEmission.Off)
        .Class("Entry", static item => item.Operation("{name}", static operation => operation.Returns("int")))
        """);

      ClassModelBuilder classModelBuilder = ClassModel.Named("bad").Records(RecordEmission.Off);
      classModelBuilder.Class("Entry", itemClassBuilder => itemClassBuilder.Operation(name, static operationSignatureBuilder => operationSignatureBuilder.Returns("int")));
      Should.Throw<InvalidOperationException>(() => classModelBuilder.Build()).Message.ShouldContain("CM007");
    }

    await Task.CompletedTask;
  }

  public static async Task RoleNamedLikeItsClass_Should_ExplainOwnership()
  {
    const string Hint = "role belongs to the class beside it";
    CheckGenerator("""
      .Class("Entry").Done()
      .Class("Line").Done()
      .Association("Entry", "Lines", "*", "Line", "Line", "1")
      """).ShouldContain(Hint);

    ClassModelBuilder classModelBuilder = ClassModel.Named("bad");
    classModelBuilder.Class("Entry").Done().Class("Line").Done().Association("Entry", "Lines", "*", "Line", "Line", "1");
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(() => classModelBuilder.Build());
    invalidOperationException.Message.ShouldContain("CM007");
    invalidOperationException.Message.ShouldContain(Hint);
    await Task.CompletedTask;
  }

  public static async Task DuplicateLiteral_Should_ReportCm007()
  {
    CheckGenerator(""".Enumeration("Color", static colors => colors.Literal("Red").Literal("Red"))""");

    ClassModelBuilder classModelBuilder = ClassModel.Named("bad");
    Should.Throw<InvalidOperationException>(() => classModelBuilder.Enumeration("Color", static colorsEnumerationBuilder => colorsEnumerationBuilder.Literal("Red").Literal("Red")))
      .Message.ShouldContain("CM007");
    await Task.CompletedTask;
  }

  private static string CheckGenerator(string chain)
  {
    string source = $$"""
      public static class InvalidNames
      {
        public static void Define() => ClassModel.Named("bad"){{chain}}.Build();
      }
      """;
    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(source);
    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["CM007"]);
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    return classModelGeneratorRun.GeneratorDiagnostics.Single().GetMessage();
  }
}
