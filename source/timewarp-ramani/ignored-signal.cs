#region Purpose
// The payload of a generated machine's SignalIgnored event: a signal no row, deferral or refusal decided.
#endregion
#region Design
// Task 008. UML 2.5.1 14.2.3.9.1 discards an occurrence that enables no transition and is not
// deferred; Ramani keeps that default and makes the discard observable, so a host can log, count or
// assert on dropped signals without implementing OnUnhandled. The event is raised once per dispatched
// signal, after the whole active configuration was tried (innermost state first, then each container,
// 14.2.3.9.4), never once per level. Configuration is the configuration the signal was ignored in
// (an ignored signal changes nothing), and Context is the machine's bound context object.
// A handler that throws fails the step like a behavior that throws (the event pool is cleared).
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// A signal a machine ignored: no transition was enabled in the active configuration, no active state
/// defers it and none refuses it, so it was discarded (UML 2.5.1 14.2.3.9.1).
/// </summary>
/// <typeparam name="TContext">The machine's context type.</typeparam>
/// <param name="Signal">The ignored signal.</param>
/// <param name="Configuration">The active configuration the signal was ignored in.</param>
/// <param name="Context">The machine's context object.</param>
public sealed record IgnoredSignal<TContext>(ISignal Signal, MachineConfiguration Configuration, TContext Context);
