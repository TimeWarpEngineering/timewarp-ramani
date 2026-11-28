#region Purpose
// The ledger use case model: bookkeepers post, reverse, and close; auditors read.
#endregion
#region Design
// Written first, as the target the DSL must express. Bookkeeper posts and reverses entries.
// Reverse Entry includes Post Journal Entry, because a reversal posts the opposite entry.
// Close Period extends Post Journal Entry at its periodClosed extension point when the period end
// is reached. Auditor specializes the read-only user, so it inherits View Ledger.
// The Ledger subject owns the four use cases. Its classifier names the Ledger class.
#endregion

using TimeWarp.Ramani.UseCases;

namespace TimeWarp.Ramani.UseCases.Examples;

/// <summary>
/// The ledger use case model used to prove the use case DSL.
/// </summary>
public static class LedgerUseCases
{
  /// <summary>
  /// The ledger model.
  /// </summary>
  /// <returns>The built definition.</returns>
  public static UseCaseModelDefinition Definition() =>
    UseCaseModel.Named("ledger")
      .Actor("Bookkeeper")
      .Actor("ReadOnlyUser", "Read-only user")
      .Actor("Auditor")
      .Subject("Ledger", classifier: "Ledger")
      .UseCase("PostJournalEntry", "Post Journal Entry")
        .In("Ledger")
        .ExtensionPoint("periodClosed", "period closed")
        .Done()
      .UseCase("ReverseEntry", "Reverse Entry").In("Ledger").Done()
      .UseCase("ClosePeriod", "Close Period").In("Ledger").Done()
      .UseCase("ViewLedger", "View Ledger").In("Ledger").Done()
      .Associate("Bookkeeper", "PostJournalEntry")
      .Associate("Bookkeeper", "ReverseEntry")
      .Associate("ReadOnlyUser", "ViewLedger")
      .Include("ReverseEntry", "PostJournalEntry")
      .Extend("ClosePeriod", "PostJournalEntry", "periodClosed", "period end reached")
      .Generalize("Auditor", "ReadOnlyUser")
      .Build();
}
