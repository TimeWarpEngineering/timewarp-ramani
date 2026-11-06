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
    ObjectModelDefinition balanced = LedgerObjects.Balanced();

    balanced.Diagnostics.ShouldBeEmpty();
    balanced.ClassModel.Name.ShouldBe("ledger");
    balanced.Instances.Count.ShouldBe(9);
    balanced.Links.Count.ShouldBe(7);
    balanced.Links.ShouldAllBe(static link => link.Association != null);
    await Task.CompletedTask;
  }

  public static async Task Unbalanced_Should_ViolateDebitsEqualCredits()
  {
    ObjectModelDefinition unbalanced = LedgerObjects.Unbalanced();

    ConformanceDiagnostic finding = unbalanced.Diagnostics.ShouldHaveSingleItem();
    finding.Id.ShouldBe("OM009");
    finding.Severity.ShouldBe(ConformanceSeverity.Error);
    finding.Message.ShouldContain("DebitsEqualCredits");
    finding.Message.ShouldContain("je-2");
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
    JournalEntry entry = LedgerObjects.Balanced().Materialize<JournalEntry>("je-1");

    entry.Description.ShouldBe("Open the books");
    entry.OccurredOn.ShouldBe(new DateOnly(2026, 11, 6));
    entry.Lines.Count.ShouldBe(2);
    JournalLine debit = entry.Lines[0];
    JournalLine credit = entry.Lines[1];
    debit.Side.ShouldBe(EntrySide.Debit);
    debit.Amount.ShouldBe(new Money { Amount = 100m, Currency = "EUR" });
    credit.Amount.Currency.ShouldBe("USD");
    credit.FxRate.ShouldBe(2m);
    debit.Account.ShouldBeOfType<AssetAccount>().Code.ShouldBe("1000");
    credit.Account.ShouldBeOfType<LiabilityAccount>().NormalBalance.ShouldBe(NormalBalance.Credit);
    debit.Account.Chart.Name.ShouldBe("IFRS");
    entry.Violations().ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Materialize_Should_GiveTheBackReferenceAShell()
  {
    JournalEntry entry = LedgerObjects.Balanced().Materialize<JournalEntry>("je-1");

    JournalEntry shell = entry.Lines[0].Entry;
    shell.ShouldNotBeSameAs(entry);
    shell.Description.ShouldBe(entry.Description);
    shell.Lines.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task MaterializedUnbalanced_Should_FailTheGeneratedInvariant()
  {
    JournalEntry entry = LedgerObjects.Unbalanced().Materialize<JournalEntry>("je-2");

    entry.Violations().ShouldHaveSingleItem().Name.ShouldBe("DebitsEqualCredits");
    await Task.CompletedTask;
  }

  public static async Task Graph_Should_ShareOneRecordPerForwardLink()
  {
    ObjectGraph graph = LedgerObjects.Balanced().Materialize();

    AssetAccount cash = graph.Get<AssetAccount>("cash");
    graph.Get<JournalLine>("je-1-debit").Account.ShouldBeSameAs(cash);
    graph.Get<ChartOfAccounts>("ifrs").Accounts[0].ShouldBeSameAs(cash);
    graph.Get<Account>("capital").ShouldBeOfType<LiabilityAccount>();
    await Task.CompletedTask;
  }

  public static async Task MaterializeAsTheWrongType_Should_Throw()
  {
    ObjectModelDefinition balanced = LedgerObjects.Balanced();

    Should.Throw<InvalidOperationException>(() => balanced.Materialize<JournalLine>("je-1")).Message.ShouldContain("not a 'JournalLine'");
    Should.Throw<InvalidOperationException>(() => balanced.Materialize<JournalEntry>("missing")).Message.ShouldContain("missing");
    Should.Throw<InvalidOperationException>(() => balanced.Materialize().Get<Money>("cash")).Message.ShouldContain("cash");
    await Task.CompletedTask;
  }
}
