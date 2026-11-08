#region Purpose
// One message in a built interaction.
#endregion
#region Design
// Sender is null on a found message. Receiver is null on a lost message. ReplyTo names the
// synchronous call a reply answers. Order is the declaration order used to place the message
// among fragments and notes. EnclosingOperand is the innermost operand, or null at the top level.
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

/// <summary>
/// A message (UML 2.5.1 Message).
/// </summary>
public sealed class Message
{
  internal Message
  (
    string name,
    string? sender,
    string? receiver,
    MessageSort sort,
    MessageKind kind,
    string? replyTo,
    int order,
    string? enclosingOperand
  )
  {
    Name = name;
    Sender = sender;
    Receiver = receiver;
    Sort = sort;
    Kind = kind;
    ReplyTo = replyTo;
    Order = order;
    EnclosingOperand = enclosingOperand;
  }

  /// <summary>Gets the message name. Mermaid uses it as the arrow label.</summary>
  public string Name { get; }

  /// <summary>Gets the sender lifeline, or null for a found message.</summary>
  public string? Sender { get; }

  /// <summary>Gets the receiver lifeline, or null for a lost message.</summary>
  public string? Receiver { get; }

  /// <summary>Gets the message sort.</summary>
  public MessageSort Sort { get; }

  /// <summary>Gets whether the message is complete, lost, or found.</summary>
  public MessageKind Kind { get; }

  /// <summary>Gets the synchronous call this reply answers, or null when this is not a reply.</summary>
  public string? ReplyTo { get; }

  /// <summary>Gets the declaration order of this message among the interaction's sequenced items.</summary>
  public int Order { get; }

  /// <summary>Gets the innermost operand that contains this message, or null at the top level.</summary>
  public string? EnclosingOperand { get; }
}
