#region Purpose
// Receives each completed run-to-completion step of a generated machine.
#endregion
#region Design
// The machine calls OnStep synchronously after each step completes and before it takes the
// next signal from the event pool. A host can buffer steps here for asynchronous storage.
// If the observer throws, the machine restores configuration and history and propagates the
// exception, just as it does when a behavior throws. Context changes and external effects
// remain. Only sends from the failed step are dropped. Earlier sends run on the next drain
// if the pump continues.
#endregion

namespace TimeWarp.Ramani;

public interface IMachineStepObserver
{
  void OnStep(MachineStep machineStep);
}
