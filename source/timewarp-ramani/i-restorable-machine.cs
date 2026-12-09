#region Purpose
// The surface every generated machine implements so a host (or a journal adapter) can observe its
// steps, take a snapshot, and restore it, without knowing the machine's state enum.
#endregion
#region Design
// 060-005. The generator adds this interface to the machine's partial class. Start, Send and
// IsStarted are the members the generator already emitted; Name and DefinitionHash are explicit
// implementations over the MachineName and DefinitionHash constants.
// Restore(snapshot, context) is the UML-conformant resume: it sets the active configuration and binds
// the context, and runs no entry, exit or effect behavior (14.2.3.4.5 entry runs "when the State is
// entered"; a restored state is not entered, it was already active). It refuses, before any change:
//   - a snapshot taken under another definition hash (MachineDefinitionChangedException);
//   - a configuration that is not valid for the definition (MachineConfigurationNotValidException):
//     060-006 adds a chain of states that is not parent to child, a composite as the innermost
//     state, and a history slot that names no composite with a history pseudostate or remembers a
//     path that does not fit it.
// A restored machine also restores its history slots, so a later history entry resumes where the
// composite was left, and its deferred queue (060-007, MachineSnapshot.Deferred): the
// signals stay deferred and are released to the front of the pool at the next Send. A snapshot with a
// deferred signal no state can defer, or more than MachineLimits.DeferredQueueCapacity, is refused.
// Restore checks no invariant and generates no completion event: nothing is entered.
// It does not migrate and does not fall back to the initial state.
// Contravariant in TContext, like a behavior parameter.
// Send stays void here. A journal calls this and reads steps from the observer. The generated public
// Send returns the MachineStep on a machine with no do-activity (null when a behavior queued the
// signal). A machine with a do-activity implements this with its public void Send; SendAsync returns
// the step.
//
// Name:
// Gets the machine name given to Machine.Named{TState, TContext}(string).
//
// DefinitionHash:
// Gets the lowercase hex SHA-256 of the machine definition, computed by the generator.
//
// IsStarted:
// Gets a value indicating whether Start or Restore has run.
//
// MachineConfiguration:
// Gets the active configuration; MachineConfiguration.EmptyMachineConfiguration before Start or Restore.
//
// MachineStepObserver:
// Gets or sets the observer told about each completed step.
//
// Start:
// Binds the context and runs the initial transition.
//
// Send:
// Sends a signal (run-to-completion). The step comes back from the generated public Send (no
// do-activity) or from SendAsync (a do-activity). This member stays void.
//
// Restore:
// Binds the context and restores the snapshot without running any behavior.
#endregion

namespace TimeWarp.Ramani;

public interface IRestorableMachine<in TContext>
{
  string Name { get; }

  string DefinitionHash { get; }

  bool IsStarted { get; }

  MachineConfiguration MachineConfiguration { get; }

  IMachineStepObserver? MachineStepObserver { get; set; }

  void Start(TContext context);

  void Send(ISignal signal);

  void Restore(MachineSnapshot machineSnapshot, TContext context);
}
