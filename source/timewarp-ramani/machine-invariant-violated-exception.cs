#region Purpose
// Thrown when a state invariant does not hold and no `.OnViolation()` transition handles it.
#endregion
#region Design
// 060-007: an unhandled violation is a programming error in the model (example.md "throw reserved
// for violations that mean a programming error"). The exception is typed and names the machine, the
// state and the invariant, so a host's catch cannot confuse "an invariant fired" with "a behavior
// failed" (ganda 502, where an untyped throw was recorded as a child failure). Nothing is rolled
// back: behaviors that ran before the check stand (UML 2.5.1 14.2.3.4.5 and 14.2.3.4.6 give no undo,
// and the example's effects are irreversible). The event pool is cleared as for any failed step.
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// Thrown when a state invariant does not hold and no <c>.OnViolation()</c> transition is enabled.
/// </summary>
public sealed class MachineInvariantViolatedException : InvalidOperationException
{
  /// <summary>
  /// Creates the exception.
  /// </summary>
  /// <param name="machineName">The machine name.</param>
  /// <param name="state">The state whose invariant failed.</param>
  /// <param name="invariant">The declared name of the failed invariant.</param>
  /// <param name="isOnEntry">True when the invariant failed as the state was about to be entered.</param>
  public MachineInvariantViolatedException(string machineName, string state, string invariant, bool isOnEntry)
    : base(FormatMessage(machineName, state, invariant, isOnEntry))
  {
    MachineName = machineName;
    State = state;
    Invariant = invariant;
    IsOnEntry = isOnEntry;
  }

  /// <summary>
  /// Gets the machine name.
  /// </summary>
  public string MachineName { get; }

  /// <summary>
  /// Gets the name of the state whose invariant failed.
  /// </summary>
  public string State { get; }

  /// <summary>
  /// Gets the declared name of the failed invariant.
  /// </summary>
  public string Invariant { get; }

  /// <summary>
  /// Gets a value indicating whether the invariant failed before the state was entered (its entry
  /// behavior did not run) rather than while it was active.
  /// </summary>
  public bool IsOnEntry { get; }

  private static string FormatMessage(string machineName, string state, string invariant, bool isOnEntry)
  {
    string when = isOnEntry ? "before it was entered" : "while it was active";
    return $"Machine '{machineName}': invariant '{invariant}' of state '{state}' does not hold {when}, and no .OnViolation() "
      + "transition is enabled. Nothing is rolled back.";
  }
}
