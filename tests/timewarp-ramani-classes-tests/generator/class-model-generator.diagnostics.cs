#region Purpose
// Driver coverage for the generator diagnostics the conformance fixtures silence or do not reach.
#endregion

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Generator")]
public class ClassModelGeneratorDiagnostics_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ClassModelGeneratorDiagnostics_Given_>();

  public static async Task TwoComposites_Should_ReportCm002AndEmitNothing()
  {
    const string Source = """
      public static class TwoComposites
      {
        public static void Define() =>
          ClassModel.Named("bad")
            .Class("Entry").Done()
            .Class("Batch").Done()
            .Class("Line").Done()
            .Composition("Entry", "Lines", "1..*", "Line", "Entry", "1")
            .Composition("Batch", "Items", "0..*", "Line", "Batch", "1")
            .Build();
      }
      """;

    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Source);

    classModelGeneratorRun.Exception.ShouldBeNull();
    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldContain("CM002");
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task ManyOwners_Should_ReportCm002AndEmitNothing()
  {
    const string Source = """
      public static class ManyOwners
      {
        public static void Define() =>
          ClassModel.Named("bad")
            .Class("Whole").Done()
            .Class("Part").Done()
            .Composition("Whole", "Parts", "*", "Part", "Owners", "*")
            .Build();
      }
      """;

    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Source);

    classModelGeneratorRun.Exception.ShouldBeNull();
    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldContain("CM002");
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task OptionalOwner_Should_Emit()
  {
    const string Source = """
      public static class OptionalOwner
      {
        public static void Define() =>
          ClassModel.Named("ok")
            .Class("Whole").Done()
            .Class("Part").Done()
            .Composition("Whole", "Parts", "0..1", "Part", "Owner", "0..1")
            .Build();
      }
      """;

    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Source);

    classModelGeneratorRun.Exception.ShouldBeNull();
    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBeEmpty();
    classModelGeneratorRun.GeneratedSources.ShouldHaveSingleItem();
    await Task.CompletedTask;
  }

  public static async Task Cycle_Should_ReportOneCm003AndEmitNothing()
  {
    const string Source = """
      public static class Cycle
      {
        public static void Define() =>
          ClassModel.Named("bad")
            .Class("Alpha").Done()
            .Class("Beta").Done()
            .Generalization("Alpha", "Beta")
            .Generalization("Beta", "Alpha")
            .Build();
      }
      """;

    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Source);

    classModelGeneratorRun.Exception.ShouldBeNull();
    classModelGeneratorRun.GeneratorDiagnostics.Count(static diagnostic => diagnostic.Id == "CM003").ShouldBe(1);
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task AbstractLeaf_Should_ReportCm004AndStillEmit()
  {
    const string Source = """
      public static class AbstractLeaf
      {
        public static void Define() =>
          ClassModel.Named("warn")
            .Abstract("Ghost").Done()
            .Build();
      }
      """;

    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Source);

    classModelGeneratorRun.Exception.ShouldBeNull();
    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldContain("CM004");
    string source = classModelGeneratorRun.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString();
    source.ShouldContain("abstract partial record Ghost");
    await Task.CompletedTask;
  }

  public static async Task KeywordName_Should_ReportCm007AndEmitNothing()
  {
    const string Source = """
      public static class KeywordName
      {
        public static void Define() =>
          ClassModel.Named("bad")
            .Class("class").Done()
            .Build();
      }
      """;

    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Source);

    classModelGeneratorRun.Exception.ShouldBeNull();
    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldContain("CM007");
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task SpacedRole_Should_ReportCm007AndEmitNothing()
  {
    const string Source = """
      public static class SpacedRole
      {
        public static void Define() =>
          ClassModel.Named("bad")
            .Class("Holder").Done()
            .Association("Holder", "Line Items", "1", "Holder", "Other", "1")
            .Build();
      }
      """;

    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Source);

    classModelGeneratorRun.Exception.ShouldBeNull();
    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldContain("CM007");
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task RedeclaredInheritedAttribute_Should_ReportCm007AndEmitNothing()
  {
    const string Source = """
      public static class RedeclaredAttribute
      {
        public static void Define() =>
          ClassModel.Named("bad")
            .Class("Base", static general => general.Attribute("Name", "string", "0..1"))
            .Class("Child", static specific => specific.Attribute("Name", "string", "0..1"))
            .Generalization("Child", "Base")
            .Build();
      }
      """;

    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Source);

    classModelGeneratorRun.Exception.ShouldBeNull();
    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["CM007"]);
    classModelGeneratorRun.GeneratorDiagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("'Child' redeclares 'Name', which it inherits from 'Base'");
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task RedeclaredInheritedRole_Should_ReportCm007AndEmitNothing()
  {
    const string Source = """
      public static class RedeclaredRole
      {
        public static void Define() =>
          ClassModel.Named("bad")
            .Class("Holder").Done()
            .Class("Base").Done()
            .Class("Child").Done()
            .Generalization("Child", "Base")
            .Association("Base", "Owner", "0..1", "Holder", "Bases", "0..*")
            .Association("Child", "Owner", "0..1", "Holder", "Children", "0..*")
            .Build();
      }
      """;

    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Source);

    classModelGeneratorRun.Exception.ShouldBeNull();
    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["CM007"]);
    classModelGeneratorRun.GeneratorDiagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("'Child' redeclares 'Owner', which it inherits from 'Base'");
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task DistinctInheritedNames_Should_CompileTheSubclass()
  {
    const string Source = """
      public static class DistinctNames
      {
        public static void Define() =>
          ClassModel.Named("good")
            .Class("Holder").Done()
            .Class("Base", static general => general.Attribute("Name", "string", "0..1"))
            .Class("Child", static specific => specific.Attribute("Nickname", "string", "0..1"))
            .Generalization("Child", "Base")
            .Association("Base", "Owner", "0..1", "Holder", "Bases", "0..*")
            .Association("Child", "Keeper", "0..1", "Holder", "Children", "0..*")
            .Build();
      }
      """;

    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Source);

    classModelGeneratorRun.Exception.ShouldBeNull();
    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBeEmpty();
    string source = classModelGeneratorRun.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString();
    source.ShouldContain("Name = reader.Value<string?>(\"Name\"),");
    source.ShouldContain("Owner = reader.Value<Holder?>(\"Owner\"),");
    source.ShouldContain("Keeper = reader.Value<Holder?>(\"Keeper\"),");
    classModelGeneratorRun.CompilationDiagnostics.Where(static diagnostic => diagnostic.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error).ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task SameModelNameInTwoTypes_Should_EmitBoth()
  {
    const string Source = """
      namespace One
      {
        public static class LedgerHost
        {
          public static void Define() => ClassModel.Named("ledger").Class("A").Done().Build();
        }
      }

      namespace Two
      {
        public static class LedgerHost
        {
          public static void Define() => ClassModel.Named("ledger").Class("B").Done().Build();
        }
      }
      """;

    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Source);

    classModelGeneratorRun.Exception.ShouldBeNull();
    classModelGeneratorRun.GeneratedSources.Length.ShouldBe(2);
    classModelGeneratorRun.GeneratedSources[0].HintName.ShouldNotBe(classModelGeneratorRun.GeneratedSources[1].HintName);
    classModelGeneratorRun.CompilationDiagnostics.ShouldNotContain(static diagnostic => diagnostic.Id == "CS8785");
    await Task.CompletedTask;
  }

  public static async Task DotAndUnderscoreTypeKeys_Should_EmitBoth()
  {
    const string Source = """
      namespace A
      {
        public static class B
        {
          public static void Define() => ClassModel.Named("x").Class("One").Done().Build();
        }
      }

      public static class A_B
      {
        public static void Define() => ClassModel.Named("x").Class("Two").Done().Build();
      }
      """;

    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Source);
    string[] hints = classModelGeneratorRun.GeneratedSources.Select(static generatedSourceResult => generatedSourceResult.HintName).ToArray();
    string emitted = string.Join('\n', classModelGeneratorRun.GeneratedSources.Select(static generatedSourceResult => generatedSourceResult.SourceText.ToString()));

    classModelGeneratorRun.Exception.ShouldBeNull();
    hints.Length.ShouldBe(2);
    hints.ShouldContain("_0041_002E_0042_002Ex.g.cs");
    hints.ShouldContain("_0041___0042_002Ex.g.cs");
    emitted.ShouldContain("record One");
    emitted.ShouldContain("record Two");
    classModelGeneratorRun.CompilationDiagnostics.ShouldNotContain(static diagnostic => diagnostic.Id == "CS8785");
    await Task.CompletedTask;
  }

  public static async Task CaseOnlyTypeKeys_Should_EmitBoth()
  {
    const string Source = """
      namespace A
      {
        public static class Foo
        {
          public static void Define() => ClassModel.Named("x").Class("Upper").Done().Build();
        }

        public static class foo
        {
          public static void Define() => ClassModel.Named("x").Class("Lower").Done().Build();
        }
      }
      """;

    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Source);
    string[] hints = classModelGeneratorRun.GeneratedSources.Select(static generatedSourceResult => generatedSourceResult.HintName).ToArray();
    string emitted = string.Join('\n', classModelGeneratorRun.GeneratedSources.Select(static generatedSourceResult => generatedSourceResult.SourceText.ToString()));

    classModelGeneratorRun.Exception.ShouldBeNull();
    hints.Length.ShouldBe(2);
    hints.ShouldContain("_0041_002E_0046oo_002Ex.g.cs");
    hints.ShouldContain("_0041_002Efoo_002Ex.g.cs");
    hints[0].Equals(hints[1], StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
    emitted.ShouldContain("record Upper");
    emitted.ShouldContain("record Lower");
    classModelGeneratorRun.CompilationDiagnostics.ShouldNotContain(static diagnostic => diagnostic.Id == "CS8785");
    await Task.CompletedTask;
  }

  public static async Task MethodGroupConfigure_Should_ReportCm010AndEmitNothing()
  {
    const string Source = """
      public static class MethodGroupConfigure
      {
        public static void Define() => ClassModel.Named("m").Class("A", Configure).Build();

        private static void Configure(ClassBuilder builder) => builder.Attribute("X", "int");
      }
      """;

    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Source);

    classModelGeneratorRun.Exception.ShouldBeNull();
    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldContain("CM010");
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task UnrecognizedCall_Should_ReportCm010()
  {
    const string Source = """
      public static class UnrecognizedCall
      {
        public static void Define() =>
          ClassModel.Named("m")
            .Class("A", static item => { item.Attribute("X", "int")
              .ToString(); })
            .Build();
      }
      """;

    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Source);

    classModelGeneratorRun.Exception.ShouldBeNull();
    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldContain("CM010");
    classModelGeneratorRun.GeneratorDiagnostics.Single().Location.GetLineSpan().StartLinePosition.Line.ShouldBe(5);
    Source.Substring(classModelGeneratorRun.GeneratorDiagnostics.Single().Location.SourceSpan.Start).ShouldStartWith("ToString()");
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task EmptyAttributeType_Should_PointToTheArgument()
  {
    const string Source = """
      public static class EmptyAttributeType
      {
        public static void Define() =>
          ClassModel.Named("m")
            .Class("A", static item => item.Attribute("X",
              ""))
            .Build();
      }
      """;

    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Source);

    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["CM010"]);
    classModelGeneratorRun.GeneratorDiagnostics.Single().Location.GetLineSpan().StartLinePosition.Line.ShouldBe(5);
    await Task.CompletedTask;
  }

  public static async Task UnreadStatement_Should_ReportCm010()
  {
    const string Source = """
      public static class UnreadStatement
      {
        public static void Define() =>
          ClassModel.Named("m")
            .Class("A", static item =>
            {
              int ignored = 1;
              item.Attribute("X", "int");
              _ = ignored;
            })
            .Build();
      }
      """;

    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Source);

    classModelGeneratorRun.Exception.ShouldBeNull();
    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldContain("CM010");
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task InheritedInvariant_Should_OverrideAndIncludeTheAncestor()
  {
    const string Source = """
      public static class HierarchyProbe
      {
        public static void Define() =>
          ClassModel.Named("amounts")
            .Class("Child", static model => model.Invariant("UnderLimit", "Amount <= 10"))
            .Class("Base", static model => model.Attribute("Amount", "int").Invariant("NonNegative", "Amount >= 0"))
            .Generalization("Child", "Base")
            .Build();

        public static int ThroughChild()
        {
          Child child = new() { Amount = -5 };
          return child.Violations().Count;
        }

        public static int ThroughBase()
        {
          Base viewed = new Child() { Amount = -5 };
          return viewed.Violations().Count;
        }
      }
      """;

    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Source);
    string source = classModelGeneratorRun.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString();

    classModelGeneratorRun.Exception.ShouldBeNull();
    source.ShouldContain("public virtual global::System.Collections.Generic.IReadOnlyList<global::TimeWarp.Ramani.Classes.InvariantViolation> Violations()");
    source.ShouldContain("public override global::System.Collections.Generic.IReadOnlyList<global::TimeWarp.Ramani.Classes.InvariantViolation> Violations()");
    source.ShouldContain("base.Violations()");
    source.IndexOf("record Child", StringComparison.Ordinal).ShouldBeLessThan(source.IndexOf("record Base", StringComparison.Ordinal));
    ClassModelGeneratorDriver.Invoke(classModelGeneratorRun, "HierarchyProbe", "ThroughChild").ShouldBe(1);
    ClassModelGeneratorDriver.Invoke(classModelGeneratorRun, "HierarchyProbe", "ThroughBase").ShouldBe(1);
    await Task.CompletedTask;
  }
}
