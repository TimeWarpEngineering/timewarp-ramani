#region Purpose
// Thrown when a state invariant does not hold and no `.OnViolation()` transition handles it.
#endregion
#region Design
// 060-007: an unhandled violation is a programming error in the model (example.md "throw reserved
// for violations that mean a programming error"). The exception is typed and names the machine, the
// state and the invariant, so a host's catch cannot confuse "an invariant fired" with "a behavior
// failed" (ganda 502, where an untyped throw was recorded as a child failure). Configuration and
// history return to their starting values. Context and external effects remain. Only sends from
// the failed step are dropped. Earlier sends survive for the next drain.
//
// State:
// Gets the name of the state whose invariant failed.
//
// Invariant:
// Gets the declared name of the failed invariant.
//
// IsOnEntry:
// Gets a value indicating whether the invariant failed before the state was entered (its entry
// behavior did not run) rather than while it was active.
#endregion

namespace TimeWarp.Ramani;

public sealed class MachineInvariantViolatedException : InvalidOperationException
{
  public MachineInvariantViolatedException(string machineName, string state, string invariant, bool isOnEntry)
    : base(FormatMessage(machineName, state, invariant, isOnEntry))
  {
    MachineName = machineName;
    State = state;
    Invariant = invariant;
    IsOnEntry = isOnEntry;
  }

  public string MachineName { get; }

  public string State { get; }

  public string Invariant { get; }

  public bool IsOnEntry { get; }

  private static string FormatMessage(string machineName, string state, string invariant, bool isOnEntry)
  {
    string when = isOnEntry ? "before it was entered" : "while it was active";
    return $"Machine '{machineName}': invariant '{invariant}' of state '{state}' does not hold {when}, and no .OnViolation() "
      + "transition is enabled. Configuration and history are restored. Context and external effects remain.";
  }
}
