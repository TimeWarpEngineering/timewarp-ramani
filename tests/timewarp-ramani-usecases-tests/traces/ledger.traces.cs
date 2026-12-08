#region Purpose
// Trace tests for the ledger use case model: who may start what, and what one run reaches.
#endregion
#region Design
// The traces are the tests. Available follows actor generalization, so the auditor inherits the
// read-only user's View Ledger and gains nothing a bookkeeper has. Play runs a use case with and
// without the Close Period condition: a reversal always posts, and posting closes the period only
// when the period end is reached.
#endregion

using TimeWarp.Ramani.UseCases;
using TimeWarp.Ramani.UseCases.Examples;
using TimeWarp.Ramani.UseCases.Uml;

namespace TimeWarp.Ramani.UseCases.Tests;

[TestTag("Traces")]
public class LedgerTrace_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<LedgerTrace_Given_>();

  public static async Task Definition_Should_DescribeTheLedger()
  {
    UseCaseModelDefinition ledgerUseCaseModelDefinition = LedgerUseCases.Definition();

    ledgerUseCaseModelDefinition.Name.ShouldBe("ledger");
    ledgerUseCaseModelDefinition.Diagnostics.ShouldBeEmpty();
    ledgerUseCaseModelDefinition.Actors.Select(static actor => actor.Name).ShouldBe(["Bookkeeper", "ReadOnlyUser", "Auditor"]);
    ledgerUseCaseModelDefinition.Subjects.ShouldHaveSingleItem().Classifier.ShouldBe("Ledger");
    ledgerUseCaseModelDefinition.UseCases.ShouldAllBe(static useCase => useCase.Subjects.Count == 1 && useCase.Subjects[0] == "Ledger");
    ledgerUseCaseModelDefinition.FindUseCase("PostJournalEntry")!.ExtensionPoints.ShouldHaveSingleItem().Label.ShouldBe("period closed");
    Include include = ledgerUseCaseModelDefinition.Includes.ShouldHaveSingleItem();
    include.IncludingCase.ShouldBe("ReverseEntry");
    include.Addition.ShouldBe("PostJournalEntry");
    Extend extend = ledgerUseCaseModelDefinition.Extends.ShouldHaveSingleItem();
    extend.Extension.ShouldBe("ClosePeriod");
    extend.ExtendedCase.ShouldBe("PostJournalEntry");
    extend.ExtensionPoints.ShouldBe(["periodClosed"]);
    Generalization generalization = ledgerUseCaseModelDefinition.Generalizations.ShouldHaveSingleItem();
    generalization.Specific.ShouldBe("Auditor");
    generalization.General.ShouldBe("ReadOnlyUser");
    await Task.CompletedTask;
  }

  public static async Task Bookkeeper_Should_PostAndReverse()
  {
    UseCaseTrace.Available(LedgerUseCases.Definition(), "Bookkeeper").ShouldBe(["PostJournalEntry", "ReverseEntry"]);
    await Task.CompletedTask;
  }

  public static async Task Auditor_Should_InheritViewLedgerOnly()
  {
    IReadOnlyList<string> available = UseCaseTrace.Available(LedgerUseCases.Definition(), "Auditor");

    available.ShouldBe(["ViewLedger"]);
    available.ShouldNotContain("PostJournalEntry");
    await Task.CompletedTask;
  }

  public static async Task PostBeforePeriodEnd_Should_NotClosePeriod()
  {
    UseCaseTrace.Play(LedgerUseCases.Definition(), "PostJournalEntry").ShouldBe(["PostJournalEntry"]);
    await Task.CompletedTask;
  }

  public static async Task PostAtPeriodEnd_Should_ClosePeriod()
  {
    UseCaseTrace.Play(LedgerUseCases.Definition(), "PostJournalEntry", ["ClosePeriod"])
      .ShouldBe(["PostJournalEntry", "ClosePeriod"]);
    await Task.CompletedTask;
  }

  public static async Task Reverse_Should_PostTheOppositeEntry()
  {
    UseCaseModelDefinition ledgerUseCaseModelDefinition = LedgerUseCases.Definition();

    UseCaseTrace.Play(ledgerUseCaseModelDefinition, "ReverseEntry").ShouldBe(["ReverseEntry", "PostJournalEntry"]);
    UseCaseTrace.Play(ledgerUseCaseModelDefinition, "ReverseEntry", ["ClosePeriod"]).ShouldBe(["ReverseEntry", "PostJournalEntry", "ClosePeriod"]);
    await Task.CompletedTask;
  }

  public static async Task UnknownNames_Should_Throw()
  {
    UseCaseModelDefinition ledgerUseCaseModelDefinition = LedgerUseCases.Definition();

    Should.Throw<ArgumentException>(() => UseCaseTrace.Play(ledgerUseCaseModelDefinition, "Bookkeeper"));
    Should.Throw<ArgumentException>(() => UseCaseTrace.Available(ledgerUseCaseModelDefinition, "PostJournalEntry"));
    await Task.CompletedTask;
  }
}
