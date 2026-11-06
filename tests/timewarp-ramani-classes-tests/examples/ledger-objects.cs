#region Purpose
// The phase-0 object models: one sample journal entry with its lines, accounts and FX rates.
#endregion
#region Design
// The instances are the tests of the class model. Balanced debits 100 EUR at rate 1 and credits
// 50 USD at rate 2, so DebitsEqualCredits holds across currencies. Unbalanced credits 40 USD, so
// 100 debited is not 80 credited, and the object model's only finding is that invariant (OM009).
// The amounts are Money instances referenced from the line's Amount slot (UML InstanceValue).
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

  private static ObjectModelDefinition OpeningEntry(string entry, decimal creditUsd) =>
    ObjectModel.Of(LedgerModel.Definition())
      .Instance<ChartOfAccounts>("ifrs", static chart => chart
        .Slot("Name", "IFRS")
        .Link("Accounts", "cash", "capital"))
      .Instance<AssetAccount>("cash", static cash => cash
        .Slot("Code", "1000")
        .Slot("Name", "Cash")
        .Slot("NormalBalance", NormalBalance.Debit))
      .Instance<LiabilityAccount>("capital", static capital => capital
        .Slot("Code", "3000")
        .Slot("Name", "Capital")
        .Slot("NormalBalance", NormalBalance.Credit))
      .Instance<JournalEntry>(entry, journal => journal
        .Slot("OccurredOn", new DateOnly(2026, 11, 6))
        .Slot("Description", "Open the books")
        .Link("Lines", entry + "-debit", entry + "-credit"))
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
