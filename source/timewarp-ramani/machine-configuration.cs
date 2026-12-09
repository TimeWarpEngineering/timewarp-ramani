#region Purpose
// The active state configuration of one machine execution, as a value that can be stored and restored.
#endregion
#region Design
// UML 2.5.1 14.2.3.1 and 14.2.3.4.4: the run-time state of a StateMachine is its active state
// configuration, a tree of active states (one per active region). The persisted form is not
// specified by UML, so this record is a library choice:
//   ActiveStates   the active states by enum member name, outermost first. A flat machine (phase 1
//                  and 2) has exactly one. Composite states list the composite and then its
//                  active substates; orthogonal regions list each region's states in
//                  region declaration order. Names, not numeric enum values, so reordering enum
//                  members does not move a stored configuration to another state; renaming one is a
//                  definition change, which the definition hash covers.
//   History        one MachineHistorySlot per composite state whose history pseudostate
//                  has a remembered value, in the order the states are declared. Empty for a flat
//                  machine and before any composite with history was exited. A history slot is part
//                  of the execution's state: without it, a restored machine would take the default
//                  history transition on the next history entry, as if the composite had never been
//                  left (UML 2.5.1 14.2.3.4.5 history entry).
// 060-007 revised the plan to put the deferred queue here: it holds signal objects, which need the
// host's payload contract to store and rebuild, so it travels beside the configuration
// (MachineStep.Deferred, MachineSnapshot.Deferred) and this record stays state names only.
// The JSON shape (MachineJournalJsonContext) is { activeStates, history }. A row written before
// 060-006 has no `history` member and reads back with an empty History.
// Value equality compares both lists element by element (a record over IReadOnlyList would compare
// the lists by reference), so "configuration after restore equals configuration before" is a plain
// Equals. The constructor copies the lists, so a caller cannot change a configuration after the fact.
// Rejected: a list of enum values typed TState. It makes the snapshot generic, so a journal adapter
// could not read a row without knowing the machine's enum, and numbers drift on reorder.
// 060-010 kept the order planned above: the orthogonal state, then its first region's states (depth
// first), then the next region's. Restore reads the list back in that order, one state per active
// region, so no new member is needed and the JSON shape is unchanged.
// 060-009: Submachines holds one MachineSubmachineSlot per active submachine state, with the nested
// configuration of the submachine it holds (see machine-submachine-slot.cs). It is null, not empty,
// when the machine has no active submachine, so a configuration without one serializes (and its
// journal row hashes) exactly as before.
//
// EmptyMachineConfiguration:
// Gets the configuration of a machine that is not started: no active state.
//
// MachineConfiguration constructor:
// Creates a configuration from the active state names, outermost first, and the history slots.
//
// ActiveStates:
// Gets the active state names, outermost first.
//
// History:
// Gets the remembered history slots, one per composite state that has one.
//
// Submachines:
// Gets the configurations of the active submachines, one per active submachine state, or
// null when no submachine is active.
#endregion

namespace TimeWarp.Ramani;

public sealed record MachineConfiguration
{
  public static MachineConfiguration EmptyMachineConfiguration { get; } = new([]);

  public MachineConfiguration
  (
    IReadOnlyList<string> activeStates,
    IReadOnlyList<MachineHistorySlot>? history = null,
    IReadOnlyList<MachineSubmachineSlot>? submachines = null
  )
  {
    ArgumentNullException.ThrowIfNull(activeStates);
    string[] copy = new string[activeStates.Count];
    for (int i = 0; i < copy.Length; i++)
    {
      copy[i] = activeStates[i] ?? throw new ArgumentNullException(nameof(activeStates), "An active state name is null.");
    }

    MachineHistorySlot[] slots = new MachineHistorySlot[history?.Count ?? 0];
    for (int i = 0; i < slots.Length; i++)
    {
      slots[i] = history![i] ?? throw new ArgumentNullException(nameof(history), "A history slot is null.");
    }

    ActiveStates = copy;
    History = slots;
    if (submachines is { Count: > 0 })
    {
      MachineSubmachineSlot[] nested = new MachineSubmachineSlot[submachines.Count];
      for (int i = 0; i < nested.Length; i++)
      {
        nested[i] = submachines[i] ?? throw new ArgumentNullException(nameof(submachines), "A submachine slot is null.");
      }

      Submachines = nested;
    }
  }

  public IReadOnlyList<string> ActiveStates { get; }

  public IReadOnlyList<MachineHistorySlot> History { get; }

  public IReadOnlyList<MachineSubmachineSlot>? Submachines { get; }

  public bool Equals(MachineConfiguration? other)
  {
    if (other is null)
    {
      return false;
    }

    if (ReferenceEquals(this, other))
    {
      return true;
    }

    if (!SequenceEquals(ActiveStates, other.ActiveStates) || History.Count != other.History.Count)
    {
      return false;
    }

    for (int i = 0; i < History.Count; i++)
    {
      if (!History[i].Equals(other.History[i]))
      {
        return false;
      }
    }

    IReadOnlyList<MachineSubmachineSlot> submachines = Submachines ?? [];
    IReadOnlyList<MachineSubmachineSlot> otherSubmachines = other.Submachines ?? [];
    if (submachines.Count != otherSubmachines.Count)
    {
      return false;
    }

    for (int i = 0; i < submachines.Count; i++)
    {
      if (!submachines[i].Equals(otherSubmachines[i]))
      {
        return false;
      }
    }

    return true;
  }

  public override int GetHashCode()
  {
    HashCode hashCode = default;
    foreach (string state in ActiveStates)
    {
      hashCode.Add(state, StringComparer.Ordinal);
    }

    foreach (MachineHistorySlot machineHistorySlot in History)
    {
      hashCode.Add(machineHistorySlot);
    }

    foreach (MachineSubmachineSlot machineSubmachineSlot in Submachines ?? [])
    {
      hashCode.Add(machineSubmachineSlot);
    }

    return hashCode.ToHashCode();
  }

  public override string ToString() =>
    "[" + string.Join(", ", ActiveStates) + "]"
    + (History.Count == 0 ? string.Empty : " history {" + string.Join("; ", History) + "}")
    + (Submachines is null ? string.Empty : " submachines {" + string.Join("; ", Submachines) + "}");

  internal static bool SequenceEquals(IReadOnlyList<string> left, IReadOnlyList<string> right)
  {
    if (left.Count != right.Count)
    {
      return false;
    }

    for (int i = 0; i < left.Count; i++)
    {
      if (!string.Equals(left[i], right[i], StringComparison.Ordinal))
      {
        return false;
      }
    }

    return true;
  }
}
