#region Purpose
// One refusal a machine declares, as a coverage item of a TraceCoverage report.
#endregion
#region Design
// A refusal is a `.Refuse<T>(reason)` row of a state, a state's `.RefuseOthers(...)`, or the
// machine-wide `.RefuseOthers(...)` (documentation/refusals-and-exhaustiveness.md). The definition keeps
// them beside the UML model (State.Refusals, State.RefuseOthersDelegate,
// StateMachineDefinition.RefuseOthersDelegate), so this record names one of them by its state and
// refused type. State is null for the machine-wide refusal; SignalType is null for a RefuseOthers.
// Equality is by value, and State compares by
// reference, so two items of one definition are equal only when they name the same row.
//
// IsRefuseOthers:
// Gets a value indicating whether this is a `RefuseOthers` (of a state or of the machine).
//
// ToString:
// Returns the refusal as one line: `Locked: CloseDoor / refuse`, `Locked: others / refuse`, or
// `machine: others / refuse`.
#endregion

namespace TimeWarp.Ramani;

public sealed record DeclaredRefusal(State? State, Type? SignalType)
{
  public bool IsRefuseOthers => SignalType is null;

  public override string ToString() => $"{State?.Name ?? "machine"}: {SignalType?.Name ?? "others"} / refuse";
}
