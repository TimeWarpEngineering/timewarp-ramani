#region Purpose
// One explicit refusal of a state: the refused signal type and the reason (task 008).
#endregion
#region Design
// Not a UML metaclass: UML 2.5.1 has no refusal (14.2.3.9.1 discards an unmatched occurrence). The
// definition keeps refusals beside the UML model, on State.Refusals and State.RefuseOthers, so a
// diagram writer or a test can show refusals apart from transitions and from absent pairs. Trigger is
// a UML Trigger (14.2.4.1) so the signal type reads the same way a transition's trigger does.
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// An explicit refusal of a state: a signal of <see cref="Trigger"/>'s type (or a subtype) that enables no
/// transition of the state is refused with <see cref="Reason"/>.
/// </summary>
/// <param name="Trigger">The refused signal type.</param>
/// <param name="Reason">The refusal reason.</param>
public sealed record StateRefusal(Trigger Trigger, string Reason);
