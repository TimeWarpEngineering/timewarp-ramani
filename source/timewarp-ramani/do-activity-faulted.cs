#region Purpose
// The item a doActivity posts to its machine's event pump when it throws, and the event that
// `.OnFault<TException>()` transitions handle.
#endregion
#region Design
// 060-008 fault policy (full decision in StateBuilder Design). UML 2.5.1 gives a doActivity that
// raises an exception no state machine semantics (14.2.3.4.3 covers completion and abort only), so
// Ramani follows its 060-007 violation policy: the failure is a typed event, handled by declared
// transitions, and never silent. The pump dispatches this record against the state that owns the
// activity: its `.OnFault<TException>()` rows first, then each container's (14.2.3.9.4 priority).
// Among one state's rows the most specific exception type that matches wins, and a guard that is
// false falls through to the next, less specific type, like `catch (T) when (...)`. With no row
// enabled the step throws MachineDoActivityFaultedException and nothing rolls back.
// A cancellation the machine asked for (exit) or the host asked for (its token) is not a fault: the
// activity posts nothing. Only an exception thrown while the activation's own token is not
// cancelled is a fault, OperationCanceledException included (a timeout inside the activity).
// Activation works as in DoActivityCompleted: the fault of an activation that is not current is
// dropped and counted. Like that record, a DoActivityFaulted sent with Send takes no transition.
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// A doActivity threw. Handled by <c>.OnFault&lt;TException&gt;()</c> transitions of the state that
/// owns the activity, or of a state that contains it.
/// </summary>
/// <param name="State">The name of the state whose doActivity threw.</param>
/// <param name="Activation">The activation id allocated when the state was entered.</param>
/// <param name="Exception">The exception the activity threw.</param>
public sealed record DoActivityFaulted(string State, long Activation, Exception Exception) : ISignal;
