#region Purpose
// The generator emits the ledger records, and a failing multiplicity is reported rather than emitted.
#endregion

using Microsoft.CodeAnalysis;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Generator")]
public class ClassModelGenerator_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ClassModelGenerator_Given_>();

  public static async Task LedgerExample_Should_EmitTheJournalEntryRecord()
  {
    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.RunExample();

    classModelGeneratorRun.Exception.ShouldBeNull();
    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldBeEmpty();
    string source = classModelGeneratorRun.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString();
    source.ShouldContain("using System;");
    source.ShouldContain("partial record JournalEntry");
    source.ShouldContain("abstract partial record Account");
    source.ShouldContain("DebitsEqualCredits");
    source.ShouldContain("enum EntrySide");
    source.ShouldContain("sealed partial record AssetAccount : Account, global::TimeWarp.Ramani.Classes.IModelRecord<AssetAccount>");
    source.ShouldContain("static JournalEntry global::TimeWarp.Ramani.Classes.IModelRecord<JournalEntry>.Materialize(global::TimeWarp.Ramani.Classes.InstanceReader reader)");
    source.ShouldContain("Lines = reader.List<JournalLine>(\"Lines\"),");
    source.ShouldContain(".Violations(JournalEntry record) => record.Violations();");
    classModelGeneratorRun.CompilationDiagnostics.Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task IllFormedMultiplicity_Should_ReportCm001AndEmitNothing()
  {
    const string Source = """
      public static class BadModel
      {
        public static void Define() =>
          ClassModel.Named("bad")
            .Class("Holder", static holder => holder.Attribute("Value", "int", "*..1"))
            .Build();
      }
      """;

    ClassModelGeneratorRun classModelGeneratorRun = ClassModelGeneratorDriver.Run(Source);

    classModelGeneratorRun.Exception.ShouldBeNull();
    classModelGeneratorRun.GeneratorDiagnosticIds.ShouldContain("CM001");
    classModelGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }
}
