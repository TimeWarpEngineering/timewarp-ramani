#region Purpose
// Trace tests for the journal entry aggregate: a balanced entry passes and an unbalanced entry is a violation.
#endregion
#region Design
// The traces are the tests. Each trace builds generated records from LedgerModel and calls Violations.
// The line's Entry points at the entry that was constructed first, then the entry under test is that
// instance updated with the lines. Task 001 Notes records why: a required part-to-whole property cannot
// name the finished entry, record equality compares list members by reference, and a part may not need
// a back-reference. The invariant reads Lines, Side, Amount and FxRate.
#endregion

using TimeWarp.Ramani.Classes;
using TimeWarp.Ramani.Classes.Examples;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Traces")]
public class LedgerTrace_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<LedgerTrace_Given_>();

  public static async Task Definition_Should_DescribeTheJournalEntryAggregate()
  {
    ClassModelDefinition classModelDefinition = LedgerModel.Definition();

    classModelDefinition.Name.ShouldBe("ledger");
    classModelDefinition.Diagnostics.ShouldBeEmpty();
    classModelDefinition.Classes.ShouldContain(static modelClass => modelClass.Name == "JournalEntry" && !modelClass.IsAbstract);
    classModelDefinition.Classes.ShouldContain(static modelClass => modelClass.Name == "Account" && modelClass.IsAbstract);
    classModelDefinition.Enumerations.Count.ShouldBe(3);
    classModelDefinition.Associations.Count.ShouldBe(4);
    classModelDefinition.Generalizations.Count.ShouldBe(2);
    await Task.CompletedTask;
  }

  public static async Task BalancedEntry_Should_SatisfyDebitsEqualCredits()
  {
    JournalEntry journalEntry = Entry(debit: 100m, credit: 100m);

    journalEntry.Violations().ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task UnbalancedEntry_Should_ViolateDebitsEqualCredits()
  {
    JournalEntry journalEntry = Entry(debit: 100m, credit: 40m);

    InvariantViolation invariantViolation = journalEntry.Violations().ShouldHaveSingleItem();
    invariantViolation.Name.ShouldBe("DebitsEqualCredits");
    await Task.CompletedTask;
  }

  private static JournalEntry Entry(decimal debit, decimal credit)
  {
    ChartOfAccounts chartOfAccounts = new()
    {
      Name = "IFRS",
      Accounts = [],
    };
    AssetAccount cashAssetAccount = new()
    {
      Code = "1000",
      Name = "Cash",
      NormalBalance = NormalBalance.Debit,
      Balance = 0m,
      Chart = chartOfAccounts,
    };
    LiabilityAccount capitalLiabilityAccount = new()
    {
      Code = "3000",
      Name = "Capital",
      NormalBalance = NormalBalance.Credit,
      Balance = 0m,
      Chart = chartOfAccounts,
    };
    JournalEntry journalEntry = new()
    {
      OccurredOn = new DateOnly(2026, 11, 6),
      Description = "Open the books",
      Status = EntryStatus.Draft,
      Period = new AccountingPeriod { Name = "2026-11", IsOpen = true },
      Lines = [],
    };
    JournalLine debitJournalLine = Line(debit, EntrySide.Debit, cashAssetAccount, journalEntry);
    JournalLine creditJournalLine = Line(credit, EntrySide.Credit, capitalLiabilityAccount, journalEntry);
    return journalEntry with { Lines = [debitJournalLine, creditJournalLine] };
  }

  private static JournalLine Line(decimal amount, EntrySide entrySide, Account account, JournalEntry journalEntry) =>
    new()
    {
      Amount = new Money { Amount = amount, Currency = "EUR" },
      FxRate = 1m,
      Side = entrySide,
      Account = account,
      Entry = journalEntry,
    };
}
