#region Purpose
// Receives each completed run-to-completion step of a generated machine.
#endregion
#region Design
// The machine calls OnStep synchronously after each step completes and before it takes the
// next signal from the event pool. A host can buffer steps here for asynchronous storage.
// If the observer throws, the machine clears the event pool and propagates the exception,
// just as it does when a behavior throws.
#endregion

namespace TimeWarp.Ramani;

public interface IMachineStepObserver
{
  void OnStep(MachineStep machineStep);
}
