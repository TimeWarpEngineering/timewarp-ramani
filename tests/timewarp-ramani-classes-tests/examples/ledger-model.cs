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

/// <summary>
/// The journal entry aggregate used to prove the class-model DSL.
/// </summary>
public static partial class LedgerModel
{
  /// <summary>
  /// The ledger class model.
  /// </summary>
  /// <returns>The built definition.</returns>
  public static ClassModelDefinition Definition() =>
    ClassModel.Named("ledger")
      .Enumeration("EntrySide", static side => side
        .Literal("Debit")
        .Literal("Credit"))
      .Enumeration("NormalBalance", static balance => balance
        .Literal("Debit")
        .Literal("Credit"))
      .Enumeration("EntryStatus", static status => status
        .Literal("Draft")
        .Literal("Posted"))
      .Abstract("Account", static account => account
        .Attribute("Code", "string")
        .Attribute("Name", "string")
        .Attribute("NormalBalance", "NormalBalance")
        .Attribute("Balance", "decimal"))
      .Class("AssetAccount").Done()
      .Class("LiabilityAccount").Done()
      .Class("ChartOfAccounts", static chart => chart
        .Attribute("Name", "string"))
      .Class("AccountingPeriod", static period => period
        .Attribute("Name", "string")
        .Attribute("IsOpen", "bool"))
      .Class("Money", static money => money
        .Attribute("Amount", "decimal")
        .Attribute("Currency", "string"))
      .Class("JournalLine", static line => line
        .Attribute("Amount", "Money")
        .Attribute("FxRate", "decimal")
        .Attribute("Side", "EntrySide"))
      .Class("JournalEntry", static entry => entry
        .Attribute("OccurredOn", "DateOnly")
        .Attribute("Description", "string")
        .Attribute("Status", "EntryStatus")
        .Invariant
        (
          "DebitsEqualCredits",
          "Lines.Where(line => line.Side == EntrySide.Debit).Sum(line => line.Amount.Amount * line.FxRate) == Lines.Where(line => line.Side == EntrySide.Credit).Sum(line => line.Amount.Amount * line.FxRate)"
        )
        .Operation<JournalEntry>("Post", static post => post
          .Returns("JournalEntry")
          .Pre
          (
            "Balanced",
            static journal => journal.Lines.Sum(static line => line.Side == EntrySide.Debit ? line.Amount.Amount * line.FxRate : -(line.Amount.Amount * line.FxRate)) == 0m
          )
          .Pre("PeriodOpen", static journal => journal.Period.IsOpen)
          .Pre("Draft", static journal => journal.Status == EntryStatus.Draft)
          .Post
          (
            "BalancesMoved",
            static (before, after) => after.Lines.Count == before.Lines.Count
              && after.Lines.All
              (
                line => line.Account.Balance
                  == before.Lines.First(prior => prior.Account.Code == line.Account.Code).Account.Balance
                    + before.Lines.Where(prior => prior.Account.Code == line.Account.Code).Sum(static prior => prior.Side == EntrySide.Debit ? prior.Amount.Amount * prior.FxRate : -(prior.Amount.Amount * prior.FxRate))
              )
          )
          .Post
          (
            "Immutable",
            static (before, after) => after.Status == EntryStatus.Posted
              && after.OccurredOn == before.OccurredOn
              && after.Description == before.Description
              && after.Period.Name == before.Period.Name
              && after.Lines.Select(static line => line.Amount).SequenceEqual(before.Lines.Select(static line => line.Amount))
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
