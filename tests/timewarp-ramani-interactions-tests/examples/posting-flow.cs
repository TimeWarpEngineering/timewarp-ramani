#region Purpose
// The journal-entry posting interaction: client, ledger, chart of accounts, and journal.
#endregion
#region Design
// Chart and journal are typed by classes in a small bound class model. Client and ledger are
// untyped: the class model has no Client or Ledger classifier. The alt is the posting decision.
// A balanced entry is recorded and the call replies Posted. An unbalanced entry replies Rejected
// and the ledger notes that the entry stays draft. Both replies pair with Post, on opposite operands.
//
// Ledger:
// The classes the chart and journal lifelines name.
#endregion

using TimeWarp.Ramani.Classes;
using TimeWarp.Ramani.Interactions;

namespace TimeWarp.Ramani.Interactions.Examples;

public static class PostingFlow
{
  public static ClassModelDefinition Ledger() =>
    ClassModel.Named("ledger")
      .Class("ChartOfAccounts").Done()
      .Class("JournalEntry").Done()
      .Build();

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
      .Alt("balance", static altFragmentBuilder => altFragmentBuilder
        .Operand("balanced", "debits == credits", static balancedOperandBuilder => balancedOperandBuilder
          .Call("Record", "ledger", "journal")
          .Reply("Recorded", "journal", "ledger", "Record")
          .Reply("Posted", "ledger", "client", "Post"))
        .Operand("unbalanced", "debits != credits", static unbalancedOperandBuilder => unbalancedOperandBuilder
          .Reply("Rejected", "ledger", "client", "Post")
          .Note("staysDraft", "ledger", "entry stays draft")))
      .Build();
}
