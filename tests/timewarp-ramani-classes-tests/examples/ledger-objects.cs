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
//
// Balanced:
// A balanced opening entry. Conforms to the ledger model.
//
// Unbalanced:
// An unbalanced opening entry. Its only finding is the `DebitsEqualCredits` violation.
//
// ClosedPeriod:
// A balanced opening entry in a closed period. Conforms to the ledger model, and cannot be posted.
#endregion

using TimeWarp.Ramani.Classes;

namespace TimeWarp.Ramani.Classes.Examples;

public static class LedgerObjects
{
  public static ObjectModelDefinition Balanced() => OpeningEntry("je-1", creditUsd: 50m);

  public static ObjectModelDefinition Unbalanced() => OpeningEntry("je-2", creditUsd: 40m);

  public static ObjectModelDefinition ClosedPeriod() => OpeningEntry("je-3", creditUsd: 50m, periodOpen: false);

  private static ObjectModelDefinition OpeningEntry(string entry, decimal creditUsd, bool periodOpen = true) =>
    ObjectModel.Of(LedgerModel.Definition())
      .Instance<AccountingPeriod>("2026-11", periodInstanceBuilder => periodInstanceBuilder
        .Slot("Name", "2026-11")
        .Slot("IsOpen", periodOpen))
      .Instance<ChartOfAccounts>("ifrs", static chartInstanceBuilder => chartInstanceBuilder
        .Slot("Name", "IFRS")
        .Link("Accounts", "cash", "capital"))
      .Instance<AssetAccount>("cash", static cashInstanceBuilder => cashInstanceBuilder
        .Slot("Code", "1000")
        .Slot("Name", "Cash")
        .Slot("NormalBalance", NormalBalance.Debit)
        .Slot("Balance", 0m))
      .Instance<LiabilityAccount>("capital", static capitalInstanceBuilder => capitalInstanceBuilder
        .Slot("Code", "3000")
        .Slot("Name", "Capital")
        .Slot("NormalBalance", NormalBalance.Credit)
        .Slot("Balance", 0m))
      .Instance<JournalEntry>(entry, journalInstanceBuilder => journalInstanceBuilder
        .Slot("OccurredOn", new DateOnly(2026, 11, 6))
        .Slot("Description", "Open the books")
        .Slot("Status", EntryStatus.Draft)
        .Link("Lines", entry + "-debit", entry + "-credit")
        .Link("Period", "2026-11"))
      .Instance<JournalLine>(entry + "-debit", static lineInstanceBuilder => lineInstanceBuilder
        .Slot("Amount", ObjectModel.Ref("eur-100"))
        .Slot("FxRate", 1m)
        .Slot("Side", EntrySide.Debit)
        .Link("Account", "cash"))
      .Instance<JournalLine>(entry + "-credit", static lineInstanceBuilder => lineInstanceBuilder
        .Slot("Amount", ObjectModel.Ref("usd-credit"))
        .Slot("FxRate", 2m)
        .Slot("Side", EntrySide.Credit)
        .Link("Account", "capital"))
      .Instance<Money>("eur-100", static moneyInstanceBuilder => moneyInstanceBuilder
        .Slot("Amount", 100m)
        .Slot("Currency", "EUR"))
      .Instance<Money>("usd-credit", moneyInstanceBuilder => moneyInstanceBuilder
        .Slot("Amount", creditUsd)
        .Slot("Currency", "USD"))
      .Build();
}
