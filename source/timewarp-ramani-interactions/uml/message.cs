#region Purpose
// One message in a built interaction.
#endregion
#region Design
// Sender is null on a found message. Receiver is null on a lost message. ReplyTo names the
// synchronous call a reply answers. Order is the declaration order used to place the message
// among fragments and notes. EnclosingOperand is the innermost operand, or null at the top level.
//
// Name:
// Gets the message name. Mermaid uses it as the arrow label.
//
// Sender:
// Gets the sender lifeline, or null for a found message.
//
// Receiver:
// Gets the receiver lifeline, or null for a lost message.
//
// MessageKind:
// Gets whether the message is complete, lost, or found.
//
// ReplyTo:
// Gets the synchronous call this reply answers, or null when this is not a reply.
//
// Order:
// Gets the declaration order of this message among the interaction's sequenced items.
//
// EnclosingOperand:
// Gets the innermost operand that contains this message, or null at the top level.
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

public sealed class Message
{
  internal Message
  (
    string name,
    string? sender,
    string? receiver,
    MessageSort messageSort,
    MessageKind messageKind,
    string? replyTo,
    int order,
    string? enclosingOperand
  )
  {
    Name = name;
    Sender = sender;
    Receiver = receiver;
    MessageSort = messageSort;
    MessageKind = messageKind;
    ReplyTo = replyTo;
    Order = order;
    EnclosingOperand = enclosingOperand;
  }

  public string Name { get; }

  public string? Sender { get; }

  public string? Receiver { get; }

  public MessageSort MessageSort { get; }

  public MessageKind MessageKind { get; }

  public string? ReplyTo { get; }

  public int Order { get; }

  public string? EnclosingOperand { get; }
}
