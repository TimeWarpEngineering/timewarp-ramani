#region Purpose
// Thrown by a machine's event pump when a doActivity throws and no `.OnFault()` transition handles it.
#endregion
#region Design
// 060-008, consistent with MachineInvariantViolatedException: an unhandled fault is a gap
// in the model, so it is typed, names the machine and the state, and carries the activity's exception
// as InnerException. Nothing is rolled back and the state stays active. The step runs on the pump, so
// the exception reaches the host through the machine's Completion task (the pump stops) rather than
// through a caller's stack; see MachineMailbox.
//
// State:
// Gets the name of the state whose doActivity threw.
#endregion

namespace TimeWarp.Ramani;

public sealed class MachineDoActivityFaultedException : InvalidOperationException
{
  public MachineDoActivityFaultedException(string machineName, string state, Exception innerException)
    : base(FormatMessage(machineName, state, innerException), innerException)
  {
    MachineName = machineName;
    State = state;
  }

  public string MachineName { get; }

  public string State { get; }

  private static string FormatMessage(string machineName, string state, Exception innerException) =>
    $"Machine '{machineName}': the doActivity of state '{state}' threw {innerException.GetType().Name} and no .OnFault() "
    + "transition is enabled. Nothing is rolled back.";
}
