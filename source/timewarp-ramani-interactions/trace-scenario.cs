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

  internal void ValidateNames(IEnumerable<InteractionDefinition> interactions)
  {
    HashSet<string> operands = new(StringComparer.Ordinal);
    HashSet<string> loops = new(StringComparer.Ordinal);
    foreach (InteractionDefinition interactionDefinition in interactions)
    {
      foreach (CombinedFragment combinedFragment in interactionDefinition.Fragments)
      {
        if (combinedFragment.InteractionOperator == InteractionOperator.Loop)
        {
          loops.Add(combinedFragment.Name);
        }

        foreach (InteractionOperand interactionOperand in combinedFragment.Operands)
        {
          operands.Add(interactionOperand.Name);
        }
      }
    }

    foreach (string name in Guards.Keys)
    {
      if (!operands.Contains(name))
      {
        throw new ArgumentException($"Unknown operand '{name}'.");
      }
    }

    foreach (string name in Loops.Keys)
    {
      if (!loops.Contains(name))
      {
        throw new ArgumentException($"Unknown loop '{name}'.");
      }
    }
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
