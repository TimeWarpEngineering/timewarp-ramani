#region Purpose
// The active configuration of one submachine, as part of its containing machine's configuration: the
// submachine state that holds it and the submachine's own MachineConfiguration.
#endregion
#region Design
// 060-009. A submachine state is "semantically equivalent to a composite State" whose regions are the
// submachine's regions (UML 2.5.1 14.2.3.4.7), so the states active inside it are part of the
// containing machine's active configuration (14.2.3.1). They are not listed in ActiveStates: the
// submachine has its own state enum, and two submachine states may hold two instances of one machine,
// so a bare state name would be ambiguous. Instead the slot names the submachine state (the containing
// machine's enum member name) and nests the submachine's configuration, history slots and its own
// submachine slots included, so a chain of submachines nests once per level.
// The journal (060-005) stores MachineConfiguration as is, so the slot travels in every step row and
// Restore(snapshot) rebuilds the submachine from it. Value equality is structural, like
// MachineHistorySlot. Rejected: path-qualified names in ActiveStates ("Walking/Implementing"), which
// put a second grammar inside a state name and leave the submachine's history slots nowhere.
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// The active configuration of the submachine held by one submachine state (UML 2.5.1 14.2.3.4.7).
/// </summary>
public sealed record MachineSubmachineSlot
{
  /// <summary>
  /// Initializes a new instance of the <see cref="MachineSubmachineSlot"/> class.
  /// </summary>
  /// <param name="state">The submachine state's enum member name in the containing machine.</param>
  /// <param name="configuration">The submachine's active configuration.</param>
  /// <exception cref="ArgumentException">Thrown when <paramref name="state"/> is null or empty.</exception>
  /// <exception cref="ArgumentNullException">Thrown when <paramref name="configuration"/> is null.</exception>
  public MachineSubmachineSlot(string state, MachineConfiguration configuration)
  {
    ArgumentException.ThrowIfNullOrEmpty(state);
    ArgumentNullException.ThrowIfNull(configuration);
    State = state;
    Configuration = configuration;
  }

  /// <summary>
  /// Gets the submachine state's enum member name in the containing machine.
  /// </summary>
  public string State { get; }

  /// <summary>
  /// Gets the submachine's active configuration.
  /// </summary>
  public MachineConfiguration Configuration { get; }

  /// <inheritdoc/>
  public bool Equals(MachineSubmachineSlot? other)
  {
    if (other is null)
    {
      return false;
    }

    if (ReferenceEquals(this, other))
    {
      return true;
    }

    return string.Equals(State, other.State, StringComparison.Ordinal) && Configuration.Equals(other.Configuration);
  }

  /// <inheritdoc/>
  public override int GetHashCode() => HashCode.Combine(StringComparer.Ordinal.GetHashCode(State), Configuration);

  /// <inheritdoc/>
  public override string ToString() => State + ": " + Configuration;
}
