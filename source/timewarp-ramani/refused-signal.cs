#region Purpose
// The payload of a generated machine's SignalRefused event: a signal an explicit refusal row decided.
#endregion
#region Design
// Task 008. A refusal is an author's decision (`.Refuse<T>(reason)` or `.RefuseOthers(...)`), not a
// discard the author forgot, so it is reported apart from IgnoredSignal and carries the reason. The
// reason is also on the step (MachineStep.Reason, outcome Refused). Raised once per refused signal.
#endregion

namespace TimeWarp.Ramani;

public sealed record RefusedSignal<TContext>(ISignal Signal, MachineConfiguration MachineConfiguration, TContext Context, string Reason);
