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
// A handler that throws fails the step like a behavior that throws.
// Configuration and history are restored. Context and external effects remain. Only sends
// from the failed step are dropped. Earlier sends run on the next drain if the pump continues.
#endregion

namespace TimeWarp.Ramani;

public sealed record IgnoredSignal<TContext>(ISignal Signal, MachineConfiguration MachineConfiguration, TContext Context);
