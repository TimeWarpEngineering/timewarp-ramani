#region Purpose
// The ledger object models conform, the unbalanced one names its invariant, and both materialize.
#endregion
#region Design
// These replace nothing in traces/ledger.traces.cs: that trace builds the records by hand, these
// build them from the object model, and the two must agree on DebitsEqualCredits.
#endregion

using TimeWarp.Ramani.Classes;
using TimeWarp.Ramani.Classes.Examples;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Objects")]
public class LedgerObjects_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<LedgerObjects_Given_>();

  public static async Task Balanced_Should_Conform()
  {
    ObjectModelDefinition balancedObjectModelDefinition = LedgerObjects.Balanced();

    balancedObjectModelDefinition.Diagnostics.ShouldBeEmpty();
    balancedObjectModelDefinition.ClassModelDefinition.Name.ShouldBe("ledger");
    balancedObjectModelDefinition.Instances.Count.ShouldBe(9);
    balancedObjectModelDefinition.Links.Count.ShouldBe(7);
    balancedObjectModelDefinition.Links.ShouldAllBe(static instanceLink => instanceLink.Association != null);
    await Task.CompletedTask;
  }

  public static async Task Unbalanced_Should_ViolateDebitsEqualCredits()
  {
    ObjectModelDefinition unbalancedObjectModelDefinition = LedgerObjects.Unbalanced();

    ConformanceDiagnostic findingConformanceDiagnostic = unbalancedObjectModelDefinition.Diagnostics.ShouldHaveSingleItem();
    findingConformanceDiagnostic.Id.ShouldBe("OM009");
    findingConformanceDiagnostic.ConformanceSeverity.ShouldBe(ConformanceSeverity.Warning);
    findingConformanceDiagnostic.Message.ShouldContain("DebitsEqualCredits");
    findingConformanceDiagnostic.Message.ShouldContain("je-2");
    await Task.CompletedTask;
  }

  public static async Task Validate_Should_ReturnTheSameFindingsAsBuild()
  {
    ObjectModelValidator.Validate(LedgerObjects.Balanced()).ShouldBeEmpty();
    ObjectModelValidator.Validate(LedgerObjects.Unbalanced()).ShouldHaveSingleItem().Id.ShouldBe("OM009");
    await Task.CompletedTask;
  }

  public static async Task Materialize_Should_BuildTheGeneratedRecords()
  {
    JournalEntry journalEntry = LedgerObjects.Balanced().Materialize<JournalEntry>("je-1");

    journalEntry.Description.ShouldBe("Open the books");
    journalEntry.OccurredOn.ShouldBe(new DateOnly(2026, 11, 6));
    journalEntry.Lines.Count.ShouldBe(2);
    JournalLine debitJournalLine = journalEntry.Lines[0];
    JournalLine creditJournalLine = journalEntry.Lines[1];
    debitJournalLine.Side.ShouldBe(EntrySide.Debit);
    debitJournalLine.Amount.ShouldBe(new Money { Amount = 100m, Currency = "EUR" });
    creditJournalLine.Amount.Currency.ShouldBe("USD");
    creditJournalLine.FxRate.ShouldBe(2m);
    debitJournalLine.Account.ShouldBeOfType<AssetAccount>().Code.ShouldBe("1000");
    creditJournalLine.Account.ShouldBeOfType<LiabilityAccount>().NormalBalance.ShouldBe(NormalBalance.Credit);
    debitJournalLine.Account.Chart.Name.ShouldBe("IFRS");
    journalEntry.Violations().ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Materialize_Should_GiveTheBackReferenceAShell()
  {
    JournalEntry journalEntry = LedgerObjects.Balanced().Materialize<JournalEntry>("je-1");

    JournalEntry shellJournalEntry = journalEntry.Lines[0].Entry;
    shellJournalEntry.ShouldNotBeSameAs(journalEntry);
    shellJournalEntry.Description.ShouldBe(journalEntry.Description);
    shellJournalEntry.Lines.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task MaterializedUnbalanced_Should_FailTheGeneratedInvariant()
  {
    JournalEntry journalEntry = LedgerObjects.Unbalanced().Materialize<JournalEntry>("je-2");

    journalEntry.Violations().ShouldHaveSingleItem().Name.ShouldBe("DebitsEqualCredits");
    await Task.CompletedTask;
  }

  public static async Task Graph_Should_ShareOneRecordPerForwardLink()
  {
    ObjectGraph objectGraph = LedgerObjects.Balanced().Materialize();

    AssetAccount cashAssetAccount = objectGraph.Get<AssetAccount>("cash");
    objectGraph.Get<JournalLine>("je-1-debit").Account.ShouldBeSameAs(cashAssetAccount);
    objectGraph.Get<ChartOfAccounts>("ifrs").Accounts[0].ShouldBeSameAs(cashAssetAccount);
    objectGraph.Get<Account>("capital").ShouldBeOfType<LiabilityAccount>();
    await Task.CompletedTask;
  }

  public static async Task MaterializeAsTheWrongType_Should_Throw()
  {
    ObjectModelDefinition balancedObjectModelDefinition = LedgerObjects.Balanced();

    Should.Throw<InvalidOperationException>(() => balancedObjectModelDefinition.Materialize<JournalLine>("je-1")).Message.ShouldContain("not a 'JournalLine'");
    Should.Throw<InvalidOperationException>(() => balancedObjectModelDefinition.Materialize<JournalEntry>("missing")).Message.ShouldContain("missing");
    Should.Throw<InvalidOperationException>(() => balancedObjectModelDefinition.Materialize().Get<Money>("cash")).Message.ShouldContain("cash");
    await Task.CompletedTask;
  }
}
