#region Purpose
// Receives each completed run-to-completion step of a generated machine.
#endregion
#region Design
// Called synchronously, inside Start or Send, after each step completes and before the next signal
// is taken from the event pool. A journal adapter buffers steps here and appends them after Send
// returns (appending is asynchronous, a step is not). An observer that throws fails the step like a
// behavior that throws: the event pool is cleared and the exception propagates.
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// Receives completed run-to-completion steps from a machine.
/// </summary>
public interface IMachineStepObserver
{
  /// <summary>
  /// Called after a step completes.
  /// </summary>
  /// <param name="step">The completed step.</param>
  void OnStep(MachineStep step);
}
