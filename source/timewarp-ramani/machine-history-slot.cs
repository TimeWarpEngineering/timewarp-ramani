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
// A list rather than a single leaf name keeps one shape for orthogonal regions (060-010), where a
// deep history remembers several leaves. Value equality is element by element, as in
// MachineConfiguration. 060-006.
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// The remembered configuration of one composite state's history pseudostate.
/// </summary>
public sealed record MachineHistorySlot
{
  /// <summary>
  /// Initializes a new instance of the <see cref="MachineHistorySlot"/> class.
  /// </summary>
  /// <param name="state">The composite state's enum member name.</param>
  /// <param name="configuration">The remembered states below the composite, outermost first.</param>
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

  /// <summary>
  /// Gets the composite state's enum member name.
  /// </summary>
  public string State { get; }

  /// <summary>
  /// Gets the remembered states below the composite, outermost first.
  /// </summary>
  public IReadOnlyList<string> Configuration { get; }

  /// <inheritdoc/>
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

  /// <inheritdoc/>
  public override int GetHashCode()
  {
    HashCode hash = default;
    hash.Add(State, StringComparer.Ordinal);
    foreach (string state in Configuration)
    {
      hash.Add(state, StringComparer.Ordinal);
    }

    return hash.ToHashCode();
  }

  /// <inheritdoc/>
  public override string ToString() => State + ": [" + string.Join(", ", Configuration) + "]";
}
