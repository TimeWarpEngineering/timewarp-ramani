#region Purpose
// A clock that advances one second per read, so row timestamps are known in tests.
#endregion

namespace RamaniJournalTests;

public sealed class FixedTimeProvider : TimeProvider
{
  public static readonly DateTimeOffset Origin = new(2026, 11, 2, 12, 0, 0, TimeSpan.Zero);

  private int Reads;

  public override DateTimeOffset GetUtcNow() => Origin.AddSeconds(Reads++);
}
