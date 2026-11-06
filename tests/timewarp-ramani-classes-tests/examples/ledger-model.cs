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
#endregion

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
      .Abstract("Account", static account => account
        .Attribute("Code", "string")
        .Attribute("Name", "string")
        .Attribute("NormalBalance", "NormalBalance"))
      .Class("AssetAccount").Done()
      .Class("LiabilityAccount").Done()
      .Class("ChartOfAccounts", static chart => chart
        .Attribute("Name", "string"))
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
        .Invariant
        (
          "DebitsEqualCredits",
          "Lines.Where(line => line.Side == EntrySide.Debit).Sum(line => line.Amount.Amount * line.FxRate) == Lines.Where(line => line.Side == EntrySide.Credit).Sum(line => line.Amount.Amount * line.FxRate)"
        ))
      .Generalization("AssetAccount", "Account")
      .Generalization("LiabilityAccount", "Account")
      .Composition("JournalEntry", "Lines", "1..*", "JournalLine", "Entry", "1")
      .Aggregation("ChartOfAccounts", "Accounts", "1..*", "Account", "Chart", "1")
      .Association("JournalLine", "Account", "1", "Account", "Postings", "0..*")
      .Build();
}
