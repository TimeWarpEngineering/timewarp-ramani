#region Purpose
// The choices a trace makes at guards and loop bounds.
#endregion
#region Design
// Alt takes the first operand whose guard value is true. A guard text of "else" is the fallback
// when no earlier operand is taken. Opt and break read the same values. A loop uses Times when
// the scenario sets it, otherwise the fragment minimum. The count must lie inside the bounds.
//
// When:
// Sets whether an operand is taken.
//
// Times:
// Sets how many times a loop runs.
#endregion

namespace TimeWarp.Ramani.Interactions;

public sealed class TraceScenario
{
  private readonly Dictionary<string, bool> Guards = new(StringComparer.Ordinal);
  private readonly Dictionary<string, int> Loops = new(StringComparer.Ordinal);

  public TraceScenario When(string operandName, bool taken)
  {
    ArgumentException.ThrowIfNullOrEmpty(operandName);
    Guards[operandName] = taken;
    return this;
  }

  public TraceScenario Times(string fragmentName, int count)
  {
    ArgumentException.ThrowIfNullOrEmpty(fragmentName);
    if (count < 0)
    {
      throw new ArgumentOutOfRangeException(nameof(count), count, "A loop count is zero or more.");
    }

    Loops[fragmentName] = count;
    return this;
  }

  internal bool Taken(string operandName, string? guard)
  {
    if (string.Equals(guard, "else", StringComparison.Ordinal))
    {
      return false;
    }

    if (!Guards.TryGetValue(operandName, out bool taken))
    {
      throw new InvalidOperationException($"Trace has no value for operand '{operandName}'.");
    }

    return taken;
  }

  internal int Count(string fragmentName, int fallback)
  {
    if (!Loops.TryGetValue(fragmentName, out int count))
    {
      return fallback;
    }

    return count;
  }
}
