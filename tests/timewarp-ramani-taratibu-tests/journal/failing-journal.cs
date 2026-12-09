#region Purpose
// An IJournal wrapper that fails chosen appends, so tests can show a failed write keeps the step.
#endregion
#region Design
// 060-005 review M1. Wraps InMemoryJournal. FailNext appends throw IOException before the inner
// append, as a durable journal whose write fails; nothing is stored for a failed append.
#endregion

namespace RamaniJournalTests;

public sealed class FailingJournal : IJournal
{
  private readonly InMemoryJournal InnerInMemoryJournal = new();

  public int FailNext { get; set; }

  public int Attempts { get; private set; }

  public IReadOnlyList<JournalEntry> Entries => InnerInMemoryJournal.Entries;

  public Task AppendAsync(JournalEntry entry, CancellationToken cancellationToken = default)
  {
    Attempts++;
    if (FailNext > 0)
    {
      FailNext--;
      throw new IOException($"Simulated append failure for '{entry.NodeId}'.");
    }

    return InnerInMemoryJournal.AppendAsync(entry, cancellationToken);
  }
}
