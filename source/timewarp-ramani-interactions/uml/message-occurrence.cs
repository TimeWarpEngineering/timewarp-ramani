#region Purpose
// One send or receive event on a lifeline.
#endregion
#region Design
// Occurrences are derived at Build, one send and one receive for each end the message has.
// Order is the trace order of those events, which is what IN003 and IN004 read.
//
// MessageName:
// Gets the message this event belongs to.
//
// LifelineName:
// Gets the lifeline the event sits on.
//
// OccurrenceKind:
// Gets whether this is the send or the receive.
//
// Order:
// Gets the position of this event in the interaction's occurrence order.
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

public sealed class MessageOccurrence
{
  internal MessageOccurrence(string messageName, string lifelineName, OccurrenceKind occurrenceKind, int order)
  {
    MessageName = messageName;
    LifelineName = lifelineName;
    OccurrenceKind = occurrenceKind;
    Order = order;
  }

  public string MessageName { get; }

  public string LifelineName { get; }

  public OccurrenceKind OccurrenceKind { get; }

  public int Order { get; }
}
