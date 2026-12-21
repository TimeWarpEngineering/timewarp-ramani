#region Purpose
// The phase-0 class model: a journal entry aggregate with the debits-equal-credits invariant.
#endregion
#region Design
// JournalEntry is composed of JournalLine. Each line references an Account. ChartOfAccounts aggregates
// Account, so the account is not a second composite owner of the line. Account is abstract; AssetAccount
// and LiabilityAccount specialize it. Money is a value class carried as an attribute of the line, with
// the FX rate beside it. DebitsEqualCredits compares each line's amount times its FX rate, so a
// balanced entry can mix currencies. The expression is pasted into the generated JournalEntry record,
// because that record does not exist when this chain is compiled.
// Task 004 adds the operation JournalEntry.Post(). Its preconditions are named so a failure says which
// one: Balanced (the signed line amounts sum to zero), PeriodOpen (the entry's accounting period is
// open) and Draft (it has not been posted). Its postconditions read the pre-state and the post-state:
// BalancesMoved (each account's balance moved by the signed amounts of its lines, debit positive) and
// Immutable (the entry is posted and its header and lines are unchanged). Guarded makes the generated
// Post() check them. JournalEntry.PostCore in journal-entry.cs is the implementation. The condition
// lambdas name the generated record, which is in this compilation because the generator emits it.
#endregion

using System.Linq;
using TimeWarp.Ramani.Classes;

namespace TimeWarp.Ramani.Classes.Examples;

public static partial class LedgerModel
{
  public static ClassModelDefinition Definition() =>
    ClassModel.Named("ledger")
      .Enumeration("EntrySide", static sideEnumerationBuilder => sideEnumerationBuilder
        .Literal("Debit")
        .Literal("Credit"))
      .Enumeration("NormalBalance", static balanceEnumerationBuilder => balanceEnumerationBuilder
        .Literal("Debit")
        .Literal("Credit"))
      .Enumeration("EntryStatus", static statusEnumerationBuilder => statusEnumerationBuilder
        .Literal("Draft")
        .Literal("Posted"))
      .Abstract("Account", static accountClassBuilder => accountClassBuilder
        .Attribute("Code", "string")
        .Attribute("Name", "string")
        .Attribute("NormalBalance", "NormalBalance")
        .Attribute("Balance", "decimal"))
      .Class("AssetAccount").Done()
      .Class("LiabilityAccount").Done()
      .Class("ChartOfAccounts", static chartClassBuilder => chartClassBuilder
        .Attribute("Name", "string"))
      .Class("AccountingPeriod", static periodClassBuilder => periodClassBuilder
        .Attribute("Name", "string")
        .Attribute("IsOpen", "bool"))
      .Class("Money", static moneyClassBuilder => moneyClassBuilder
        .Attribute("Amount", "decimal")
        .Attribute("Currency", "string"))
      .Class("JournalLine", static lineClassBuilder => lineClassBuilder
        .Attribute("Amount", "Money")
        .Attribute("FxRate", "decimal")
        .Attribute("Side", "EntrySide"))
      .Class("JournalEntry", static entryClassBuilder => entryClassBuilder
        .Attribute("OccurredOn", "DateOnly")
        .Attribute("Description", "string")
        .Attribute("Status", "EntryStatus")
        .Invariant
        (
          "DebitsEqualCredits",
          "Lines.Where(line => line.Side == EntrySide.Debit).Sum(line => line.Amount.Amount * line.FxRate) == Lines.Where(line => line.Side == EntrySide.Credit).Sum(line => line.Amount.Amount * line.FxRate)"
        )
        .Operation<JournalEntry>("Post", static postOperationBuilder => postOperationBuilder
          .Returns("JournalEntry")
          .Pre
          (
            "Balanced",
            static journalEntry => journalEntry.Lines.Sum(static journalLine => journalLine.Side == EntrySide.Debit ? journalLine.Amount.Amount * journalLine.FxRate : -(journalLine.Amount.Amount * journalLine.FxRate)) == 0m
          )
          .Pre("PeriodOpen", static journalEntry => journalEntry.Period.IsOpen)
          .Pre("Draft", static journalEntry => journalEntry.Status == EntryStatus.Draft)
          .Post
          (
            "BalancesMoved",
            static (beforeJournalEntry, afterJournalEntry) => afterJournalEntry.Lines.Count == beforeJournalEntry.Lines.Count
              && afterJournalEntry.Lines.All
              (
                journalLine => journalLine.Account.Balance
                  == beforeJournalEntry.Lines.First(priorJournalLine => priorJournalLine.Account.Code == journalLine.Account.Code).Account.Balance
                    + beforeJournalEntry.Lines.Where(priorJournalLine => priorJournalLine.Account.Code == journalLine.Account.Code).Sum(static priorJournalLine => priorJournalLine.Side == EntrySide.Debit ? priorJournalLine.Amount.Amount * priorJournalLine.FxRate : -(priorJournalLine.Amount.Amount * priorJournalLine.FxRate))
              )
          )
          .Post
          (
            "Immutable",
            static (beforeJournalEntry, afterJournalEntry) => afterJournalEntry.Status == EntryStatus.Posted
              && afterJournalEntry.OccurredOn == beforeJournalEntry.OccurredOn
              && afterJournalEntry.Description == beforeJournalEntry.Description
              && afterJournalEntry.Period.Name == beforeJournalEntry.Period.Name
              && afterJournalEntry.Lines.Select(static journalLine => journalLine.Amount).SequenceEqual(beforeJournalEntry.Lines.Select(static journalLine => journalLine.Amount))
          )
          .Guarded()))
      .Generalization("AssetAccount", "Account")
      .Generalization("LiabilityAccount", "Account")
      .Composition("JournalEntry", "Lines", "1..*", "JournalLine", "Entry", "1")
      .Aggregation("ChartOfAccounts", "Accounts", "1..*", "Account", "Chart", "1")
      .Association("JournalLine", "Account", "1", "Account", "Postings", "0..*")
      .Association("JournalEntry", "Period", "1", "AccountingPeriod", "Entries", "0..*")
      .Build();
}
