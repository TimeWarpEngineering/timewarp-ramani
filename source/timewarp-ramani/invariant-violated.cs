#region Purpose
// The typed event a machine raises when a state invariant does not hold.
#endregion
#region Design
// 060-007 invariant-violation policy (full decision in StateBuilder Design): a violation is not
// silent and not a bare exception. The machine raises this event against the violated state, and
// the state's `.OnViolation()` transitions handle it like any other signal: guards (with Else) pick
// the target, and the effect can read which invariant failed. The event is internal: an
// InvariantViolated sent from outside with Send enables no transition (the generated dispatch keeps
// violation transitions out of the signal switch), so only a real violation fires a handler.
// State and Invariant are names (the state's enum member name and the invariant's declared name),
// so the event is the same type for every machine and a step observer or journal can record it.
// Rejected: a generic InvariantViolated<TState> (one type per machine; a journal could not read it
// without the machine's enum).
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// Raised by a generated machine when an invariant of an active (or entering) state does not hold.
/// A state handles it with <see cref="StateBuilder{TState, TContext}.OnViolation"/>.
/// </summary>
/// <param name="State">The name of the state whose invariant failed.</param>
/// <param name="Invariant">The declared name of the failed invariant.</param>
public sealed record InvariantViolated(string State, string Invariant) : ISignal;
