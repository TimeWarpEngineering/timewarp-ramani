#region Purpose
// One refusal a machine declares, as a coverage item of a TraceCoverage report (task 027).
#endregion
#region Design
// A refusal is a `.Refuse<T>(reason)` row of a state, a state's `.RefuseOthers(...)`, or the
// machine-wide `.RefuseOthers(...)` (documentation/refusals-and-exhaustiveness.md). The definition keeps
// them beside the UML model (State.Refusals, State.RefuseOthers, StateMachineDefinition.RefuseOthers),
// so this record names one of them by its state and refused type. State is null for the machine-wide
// refusal; SignalType is null for a RefuseOthers. Equality is by value, and State compares by
// reference, so two items of one definition are equal only when they name the same row.
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// A refusal a machine declares: a <c>.Refuse&lt;T&gt;()</c> row, a state's <c>.RefuseOthers(...)</c>, or the
/// machine-wide <c>.RefuseOthers(...)</c>.
/// </summary>
/// <param name="State">The state that declares the refusal; null for the machine-wide <c>RefuseOthers</c>.</param>
/// <param name="SignalType">The refused signal type; null for a <c>RefuseOthers</c>.</param>
public sealed record DeclaredRefusal(State? State, Type? SignalType)
{
  /// <summary>
  /// Gets a value indicating whether this is a <c>RefuseOthers</c> (of a state or of the machine).
  /// </summary>
  public bool IsRefuseOthers => SignalType is null;

  /// <summary>
  /// Returns the refusal as one line: <c>Locked: CloseDoor / refuse</c>, <c>Locked: others / refuse</c>,
  /// or <c>machine: others / refuse</c>.
  /// </summary>
  /// <returns>The refusal's description.</returns>
  public override string ToString() => $"{State?.Name ?? "machine"}: {SignalType?.Name ?? "others"} / refuse";
}
