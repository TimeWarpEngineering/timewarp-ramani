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
// composite was left (060-006), and its deferred queue (060-007, MachineSnapshot.Deferred): the
// signals stay deferred and are released to the front of the pool at the next Send. A snapshot with a
// deferred signal no state can defer, or more than MachineLimits.DeferredQueueCapacity, is refused.
// Restore checks no invariant and generates no completion event: nothing is entered.
// It does not migrate and does not fall back to the initial state.
// Contravariant in TContext, like a behavior parameter.
// Send stays void here. A journal calls this and reads steps from the observer. The generated public
// Send returns the MachineStep on a machine with no do-activity (null when a behavior queued the
// signal). A machine with a do-activity implements this with its public void Send; SendAsync returns
// the step.
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// A generated state machine whose steps can be observed and whose configuration can be restored.
/// </summary>
/// <typeparam name="TContext">The context type passed to the machine's behaviors.</typeparam>
public interface IRestorableMachine<in TContext>
{
  /// <summary>
  /// Gets the machine name given to <see cref="Machine.Named{TState, TContext}(string)"/>.
  /// </summary>
  string Name { get; }

  /// <summary>
  /// Gets the lowercase hex SHA-256 of the machine definition, computed by the generator.
  /// </summary>
  string DefinitionHash { get; }

  /// <summary>
  /// Gets a value indicating whether Start or Restore has run.
  /// </summary>
  bool IsStarted { get; }

  /// <summary>
  /// Gets the active configuration; <see cref="MachineConfiguration.Empty"/> before Start or Restore.
  /// </summary>
  MachineConfiguration Configuration { get; }

  /// <summary>
  /// Gets or sets the observer told about each completed step.
  /// </summary>
  IMachineStepObserver? StepObserver { get; set; }

  /// <summary>
  /// Binds the context and runs the initial transition.
  /// </summary>
  /// <param name="context">The context object passed to every behavior.</param>
  void Start(TContext context);

  /// <summary>
  /// Sends a signal (run-to-completion). The step comes back from the generated public Send
  /// (no do-activity) or from SendAsync (a do-activity). This member stays void.
  /// </summary>
  /// <param name="signal">The signal.</param>
  void Send(ISignal signal);

  /// <summary>
  /// Binds the context and restores <paramref name="snapshot"/> without running any behavior.
  /// </summary>
  /// <param name="snapshot">The stored definition hash and configuration.</param>
  /// <param name="context">The context object passed to every behavior.</param>
  /// <exception cref="MachineDefinitionChangedException">The snapshot was taken under another definition.</exception>
  /// <exception cref="MachineConfigurationNotValidException">The configuration is not valid for this definition.</exception>
  void Restore(MachineSnapshot snapshot, TContext context);
}
