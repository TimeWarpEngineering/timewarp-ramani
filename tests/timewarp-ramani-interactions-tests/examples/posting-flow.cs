#region Purpose
// The journal-entry posting interaction: client, ledger, chart of accounts, and journal.
#endregion
#region Design
// Chart and journal are typed by classes in a small bound class model. Client and ledger are
// untyped: the class model has no Client or Ledger classifier. The alt is the posting decision.
// A balanced entry is recorded and the call replies Posted. An unbalanced entry replies Rejected
// and the ledger notes that the entry stays draft. Both replies pair with Post, on opposite operands.
#endregion

using TimeWarp.Ramani.Classes;
using TimeWarp.Ramani.Interactions;

namespace TimeWarp.Ramani.Interactions.Examples;

/// <summary>
/// The posting interaction used to prove the interaction DSL.
/// </summary>
public static class PostingFlow
{
  /// <summary>
  /// The classes the chart and journal lifelines name.
  /// </summary>
  /// <returns>The bound class model.</returns>
  public static ClassModelDefinition Ledger() =>
    ClassModel.Named("ledger")
      .Class("ChartOfAccounts").Done()
      .Class("JournalEntry").Done()
      .Build();

  /// <summary>
  /// The posting interaction.
  /// </summary>
  /// <returns>The built definition.</returns>
  public static InteractionDefinition Definition() =>
    Interaction.Named("PostJournalEntry")
      .BoundTo(Ledger())
      .Actor("client")
      .Participant("ledger")
      .Participant("chart", "ChartOfAccounts")
      .Participant("journal", "JournalEntry")
      .Call("Post", "client", "ledger")
      .Call("ResolveAccounts", "ledger", "chart")
      .Reply("Accounts", "chart", "ledger", "ResolveAccounts")
      .Alt("balance", static alt => alt
        .Operand("balanced", "debits == credits", static balanced => balanced
          .Call("Record", "ledger", "journal")
          .Reply("Recorded", "journal", "ledger", "Record")
          .Reply("Posted", "ledger", "client", "Post"))
        .Operand("unbalanced", "debits != credits", static unbalanced => unbalanced
          .Reply("Rejected", "ledger", "client", "Post")
          .Note("staysDraft", "ledger", "entry stays draft")))
      .Build();
}
