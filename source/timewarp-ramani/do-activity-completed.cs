#region Purpose
// The item a doActivity posts to its machine's event pump when it returns: the completion of one
// activation of a state's `.Do(...)`.
#endregion
#region Design
// 060-008. A doActivity runs on the thread pool, concurrently with its state (UML 2.5.1 14.2.3.4.3).
// It never runs a transition on its own thread: when it returns, the generated machine posts this
// record to the activity lane of its MachineMailbox, and the pump handles it as one
// run-to-completion step (14.2.3.9.1). That step checks Activation first: each entry of the state
// allocates a new activation id, and exit clears it, so the end of an activation that is no longer
// current (the state was exited, or exited and entered again) is dropped and counted
// (DroppedActivityEnds), never handled. Only then does the result behavior run on the pump and the
// state's completion event get generated (14.2.3.8.3).
// It is an ISignal so a step observer and a journal see one record type per step (MachineStep
// Signal). The generated machine keeps it out of the signal dispatch: a DoActivityCompleted sent
// with Send is an ordinary signal that no transition takes, so a forged one cannot complete a state.
// State is the state's enum member name, as in InvariantViolated, so the record is one type for
// every machine. Result is the activity's return value (null for `.Do(Func<..., Task>)`), boxed so
// the record is not generic; the generated code casts it back to the declared TResult.
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// The completion of one activation of a state's doActivity, handled by the machine's event pump.
/// </summary>
/// <param name="State">The name of the state whose doActivity completed.</param>
/// <param name="Activation">The activation id allocated when the state was entered.</param>
/// <param name="Result">The activity's result; null when it returns no value.</param>
public sealed record DoActivityCompleted(string State, long Activation, object? Result) : ISignal;
