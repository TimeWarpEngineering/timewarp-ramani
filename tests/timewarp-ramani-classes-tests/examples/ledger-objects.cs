#region Purpose
// The phase-0 object models: one sample journal entry with its lines, accounts and FX rates.
#endregion
#region Design
// The instances are the tests of the class model. Balanced debits 100 EUR at rate 1 and credits
// 50 USD at rate 2, so DebitsEqualCredits holds across currencies. Unbalanced credits 40 USD, so
// 100 debited is not 80 credited, and the object model's only finding is that invariant (OM009).
// The amounts are Money instances referenced from the line's Amount slot (UML InstanceValue).
// Task 004 adds the accounting period, the account balances and the entry status the Post() contract
// reads. ClosedPeriod is the balanced entry in a closed period, so Post() fails PeriodOpen.
// Each link is written once, on the End1 side as the class model declares it. The opposite end
// (JournalLine.Entry, Account.Chart, Account.Postings) is implied.
#endregion

using TimeWarp.Ramani.Classes;

namespace TimeWarp.Ramani.Classes.Examples;

/// <summary>
/// Sample journal entries written as object models of <see cref="LedgerModel"/>.
/// </summary>
public static class LedgerObjects
{
  /// <summary>
  /// A balanced opening entry. Conforms to the ledger model.
  /// </summary>
  /// <returns>The built object model.</returns>
  public static ObjectModelDefinition Balanced() => OpeningEntry("je-1", creditUsd: 50m);

  /// <summary>
  /// An unbalanced opening entry. Its only finding is the <c>DebitsEqualCredits</c> violation.
  /// </summary>
  /// <returns>The built object model.</returns>
  public static ObjectModelDefinition Unbalanced() => OpeningEntry("je-2", creditUsd: 40m);

  /// <summary>
  /// A balanced opening entry in a closed period. Conforms to the ledger model, and cannot be posted.
  /// </summary>
  /// <returns>The built object model.</returns>
  public static ObjectModelDefinition ClosedPeriod() => OpeningEntry("je-3", creditUsd: 50m, periodOpen: false);

  private static ObjectModelDefinition OpeningEntry(string entry, decimal creditUsd, bool periodOpen = true) =>
    ObjectModel.Of(LedgerModel.Definition())
      .Instance<AccountingPeriod>("2026-11", period => period
        .Slot("Name", "2026-11")
        .Slot("IsOpen", periodOpen))
      .Instance<ChartOfAccounts>("ifrs", static chart => chart
        .Slot("Name", "IFRS")
        .Link("Accounts", "cash", "capital"))
      .Instance<AssetAccount>("cash", static cash => cash
        .Slot("Code", "1000")
        .Slot("Name", "Cash")
        .Slot("NormalBalance", NormalBalance.Debit)
        .Slot("Balance", 0m))
      .Instance<LiabilityAccount>("capital", static capital => capital
        .Slot("Code", "3000")
        .Slot("Name", "Capital")
        .Slot("NormalBalance", NormalBalance.Credit)
        .Slot("Balance", 0m))
      .Instance<JournalEntry>(entry, journal => journal
        .Slot("OccurredOn", new DateOnly(2026, 11, 6))
        .Slot("Description", "Open the books")
        .Slot("Status", EntryStatus.Draft)
        .Link("Lines", entry + "-debit", entry + "-credit")
        .Link("Period", "2026-11"))
      .Instance<JournalLine>(entry + "-debit", static line => line
        .Slot("Amount", ObjectModel.Ref("eur-100"))
        .Slot("FxRate", 1m)
        .Slot("Side", EntrySide.Debit)
        .Link("Account", "cash"))
      .Instance<JournalLine>(entry + "-credit", static line => line
        .Slot("Amount", ObjectModel.Ref("usd-credit"))
        .Slot("FxRate", 2m)
        .Slot("Side", EntrySide.Credit)
        .Link("Account", "capital"))
      .Instance<Money>("eur-100", static money => money
        .Slot("Amount", 100m)
        .Slot("Currency", "EUR"))
      .Instance<Money>("usd-credit", money => money
        .Slot("Amount", creditUsd)
        .Slot("Currency", "USD"))
      .Build();
}
