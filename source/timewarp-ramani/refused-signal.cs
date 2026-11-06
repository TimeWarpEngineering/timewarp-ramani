#region Purpose
// The payload of a generated machine's SignalRefused event: a signal an explicit refusal row decided.
#endregion
#region Design
// Task 008. A refusal is an author's decision (`.Refuse<T>(reason)` or `.RefuseOthers(...)`), not a
// discard the author forgot, so it is reported apart from IgnoredSignal and carries the reason. The
// reason is also on the step (MachineStep.Reason, outcome Refused). Raised once per refused signal.
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// A signal a machine refused through an explicit <c>Refuse&lt;TSignal&gt;</c> or <c>RefuseOthers</c> row.
/// </summary>
/// <typeparam name="TContext">The machine's context type.</typeparam>
/// <param name="Signal">The refused signal.</param>
/// <param name="Configuration">The active configuration the signal was refused in.</param>
/// <param name="Context">The machine's context object.</param>
/// <param name="Reason">The refusal reason.</param>
public sealed record RefusedSignal<TContext>(ISignal Signal, MachineConfiguration Configuration, TContext Context, string Reason);
