#region Purpose
// One send or receive event on a lifeline.
#endregion
#region Design
// Occurrences are derived at Build, one send and one receive for each end the message has.
// Order is the trace order of those events, which is what IN003 and IN004 read.
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

/// <summary>
/// A send or receive event (UML 2.5.1 MessageOccurrenceSpecification).
/// </summary>
public sealed class MessageOccurrence
{
  internal MessageOccurrence(string messageName, string lifelineName, OccurrenceKind kind, int order)
  {
    MessageName = messageName;
    LifelineName = lifelineName;
    Kind = kind;
    Order = order;
  }

  /// <summary>Gets the message this event belongs to.</summary>
  public string MessageName { get; }

  /// <summary>Gets the lifeline the event sits on.</summary>
  public string LifelineName { get; }

  /// <summary>Gets whether this is the send or the receive.</summary>
  public OccurrenceKind Kind { get; }

  /// <summary>Gets the position of this event in the interaction's occurrence order.</summary>
  public int Order { get; }
}
