#region Purpose
// One explicit refusal of a state: the refused signal type and the reason (task 008, task 034).
#endregion
#region Design
// Not a UML metaclass: UML 2.5.1 has no refusal (14.2.3.9.1 discards an unmatched occurrence). The
// definition keeps refusals beside the UML model, on State.Refusals and State.RefuseOthersDelegate, so a
// diagram writer or a test can show refusals apart from transitions and from absent pairs. Trigger is
// a UML Trigger (14.2.4.1) so the signal type reads the same way a transition's trigger does.
// A constant refusal stores the reason text. A dynamic refusal stores the factory instead
// and leaves Reason null: the generated machine calls the factory with the context when the signal
// is refused. Diagrams read the trigger, not the reason, so both forms draw the same line.
//
// ReasonFactoryDelegate:
// Gets the factory that builds the reason from the context, or null when Reason is a constant.
#endregion

namespace TimeWarp.Ramani;

public sealed record StateRefusal(Trigger Trigger, string? Reason)
{
  public Delegate? ReasonFactoryDelegate { get; init; }
}
