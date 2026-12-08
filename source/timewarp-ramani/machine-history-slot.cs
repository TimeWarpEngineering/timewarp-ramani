#region Purpose
// One remembered history value of a machine execution: what a composite state's history pseudostate
// restores on the next history entry.
#endregion
#region Design
// UML 2.5.1 14.2.3.7: a history pseudostate "represents the most recent active" substate (shallow) or
// state configuration (deep) of its Region. The value exists only after the composite was exited
// once, so a slot is present only then; a machine with no slot behaves as on first entry.
// State is the composite state's enum member name. Configuration is the remembered states below it,
// outermost first, by enum member name, like MachineConfiguration.ActiveStates:
//   shallow  exactly one name, the direct substate that was active when the composite was exited;
//   deep     the path from that direct substate down to the innermost active state.
// A list rather than a single leaf name keeps one shape for orthogonal regions, where a
// deep history remembers several leaves. Value equality is element by element, as in
// MachineConfiguration. 060-006.
//
// MachineHistorySlot constructor:
// Initializes a new instance of the MachineHistorySlot class.
//
// State:
// Gets the composite state's enum member name.
//
// Configuration:
// Gets the remembered states below the composite, outermost first.
#endregion

namespace TimeWarp.Ramani;

public sealed record MachineHistorySlot
{
  public MachineHistorySlot(string state, IReadOnlyList<string> configuration)
  {
    ArgumentException.ThrowIfNullOrEmpty(state);
    ArgumentNullException.ThrowIfNull(configuration);
    string[] copy = new string[configuration.Count];
    for (int i = 0; i < copy.Length; i++)
    {
      copy[i] = configuration[i] ?? throw new ArgumentNullException(nameof(configuration), "A remembered state name is null.");
    }

    State = state;
    Configuration = copy;
  }

  public string State { get; }

  public IReadOnlyList<string> Configuration { get; }

  public bool Equals(MachineHistorySlot? other)
  {
    if (other is null)
    {
      return false;
    }

    if (ReferenceEquals(this, other))
    {
      return true;
    }

    return string.Equals(State, other.State, StringComparison.Ordinal) && MachineConfiguration.SequenceEquals(Configuration, other.Configuration);
  }

  public override int GetHashCode()
  {
    HashCode hashCode = default;
    hashCode.Add(State, StringComparer.Ordinal);
    foreach (string state in Configuration)
    {
      hashCode.Add(state, StringComparer.Ordinal);
    }

    return hashCode.ToHashCode();
  }

  public override string ToString() => State + ": [" + string.Join(", ", Configuration) + "]";
}
