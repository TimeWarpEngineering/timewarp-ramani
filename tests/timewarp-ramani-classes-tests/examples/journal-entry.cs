#region Purpose
// The hand-written body of the model operation JournalEntry.Post().
#endregion
#region Design
// The generator emits the public Post() with the model's contract guard and a private partial PostCore.
// This file implements PostCore. Records are immutable, so posting returns a new entry: the status is
// Posted, and each line points at a copy of its account whose balance moved by the signed amounts of
// every line that posts to it (debit positive, amount times FX rate). Lines that share an account share
// the copy. Each line's Entry back-reference still points at the draft, the shell limit task 003 records.
#endregion

using System.Collections.Generic;
using System.Linq;

namespace TimeWarp.Ramani.Classes.Examples;

public partial record JournalEntry
{
  private partial JournalEntry PostCore()
  {
    Dictionary<string, Account> posted = new(StringComparer.Ordinal);
    List<JournalLine> lines = new(Lines.Count);
    foreach (JournalLine journalLine in Lines)
    {
      string code = journalLine.Account.Code;
      if (!posted.TryGetValue(code, out Account? account))
      {
        decimal moved = Lines.Where(otherJournalLine => otherJournalLine.Account.Code == code).Sum(Signed);
        account = journalLine.Account with { Balance = journalLine.Account.Balance + moved };
        posted.Add(code, account);
      }

      lines.Add(journalLine with { Account = account });
    }

    return this with { Status = EntryStatus.Posted, Lines = lines };
  }

  private static decimal Signed(JournalLine journalLine)
  {
    decimal amount = journalLine.Amount.Amount * journalLine.FxRate;
    return journalLine.Side == EntrySide.Debit ? amount : -amount;
  }
}
