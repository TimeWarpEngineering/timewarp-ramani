#region Purpose
// Receives each completed run-to-completion step of a generated machine.
#endregion
#region Design
// Called synchronously, inside Start or Send, after each step completes and before the next signal
// is taken from the event pool. A journal adapter buffers steps here and appends them after Send
// returns (appending is asynchronous, a step is not). An observer that throws fails the step like a
// behavior that throws.
// Configuration and history are restored. Context and external effects remain. Only sends
// from the failed step are dropped. Earlier sends run on the next drain if the pump continues.
#endregion

namespace TimeWarp.Ramani;

public interface IMachineStepObserver
{
  void OnStep(MachineStep machineStep);
}
