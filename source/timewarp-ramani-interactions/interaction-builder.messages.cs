#region Purpose
// Message clauses on the interaction builder.
#endregion

namespace TimeWarp.Ramani.Interactions;

public sealed partial class InteractionBuilder
{
  /// <summary>Declares a synchronous call.</summary>
  /// <param name="name">The message name.</param>
  /// <param name="sender">The sender lifeline.</param>
  /// <param name="receiver">The receiver lifeline.</param>
  /// <returns>This builder.</returns>
  public InteractionBuilder Call(string name, string sender, string receiver) =>
    AddMessage(name, sender, receiver, MessageSort.SynchronousCall, MessageKind.Complete, replyTo: null, enclosingOperand: null);

  /// <summary>Declares an asynchronous signal.</summary>
  /// <param name="name">The message name.</param>
  /// <param name="sender">The sender lifeline.</param>
  /// <param name="receiver">The receiver lifeline.</param>
  /// <returns>This builder.</returns>
  public InteractionBuilder Signal(string name, string sender, string receiver) =>
    AddMessage(name, sender, receiver, MessageSort.AsynchronousSignal, MessageKind.Complete, replyTo: null, enclosingOperand: null);

  /// <summary>Declares a reply to a synchronous call.</summary>
  /// <param name="name">The reply name.</param>
  /// <param name="sender">The sender lifeline. This is the call's receiver.</param>
  /// <param name="receiver">The receiver lifeline. This is the call's sender.</param>
  /// <param name="replyTo">The synchronous call this reply answers.</param>
  /// <returns>This builder.</returns>
  public InteractionBuilder Reply(string name, string sender, string receiver, string replyTo) =>
    AddMessage(name, sender, receiver, MessageSort.Reply, MessageKind.Complete, replyTo, enclosingOperand: null);

  /// <summary>Declares a create message. It must be the first event on <paramref name="receiver"/>.</summary>
  /// <param name="name">The message name.</param>
  /// <param name="sender">The sender lifeline.</param>
  /// <param name="receiver">The lifeline this message creates.</param>
  /// <returns>This builder.</returns>
  public InteractionBuilder Create(string name, string sender, string receiver) =>
    AddMessage(name, sender, receiver, MessageSort.Create, MessageKind.Complete, replyTo: null, enclosingOperand: null);

  /// <summary>Declares a delete message. Later events on <paramref name="receiver"/> are illegal.</summary>
  /// <param name="name">The message name.</param>
  /// <param name="sender">The sender lifeline.</param>
  /// <param name="receiver">The lifeline this message destroys.</param>
  /// <returns>This builder.</returns>
  public InteractionBuilder Delete(string name, string sender, string receiver) =>
    AddMessage(name, sender, receiver, MessageSort.Delete, MessageKind.Complete, replyTo: null, enclosingOperand: null);

  /// <summary>Declares a lost message. It has a sender and no receiver.</summary>
  /// <param name="name">The message name.</param>
  /// <param name="sender">The sender lifeline.</param>
  /// <returns>This builder.</returns>
  public InteractionBuilder Lost(string name, string sender) =>
    AddMessage(name, sender, receiver: null, MessageSort.AsynchronousSignal, MessageKind.Lost, replyTo: null, enclosingOperand: null);

  /// <summary>Declares a found message. It has a receiver and no sender.</summary>
  /// <param name="name">The message name.</param>
  /// <param name="receiver">The receiver lifeline.</param>
  /// <returns>This builder.</returns>
  public InteractionBuilder Found(string name, string receiver) =>
    AddMessage(name, sender: null, receiver, MessageSort.AsynchronousSignal, MessageKind.Found, replyTo: null, enclosingOperand: null);

  internal InteractionBuilder AddMessage
  (
    string name,
    string? sender,
    string? receiver,
    MessageSort sort,
    MessageKind kind,
    string? replyTo,
    string? enclosingOperand
  )
  {
    RequireIdentifier(name, "message");
    if (sender is not null)
    {
      RequireIdentifier(sender, "lifeline");
    }

    if (receiver is not null)
    {
      RequireIdentifier(receiver, "lifeline");
    }

    if (replyTo is not null)
    {
      RequireIdentifier(replyTo, "message");
    }

    RequireOpen();
    if (!MessageNames.Add(name))
    {
      throw new InvalidOperationException($"Message '{name}' is already declared.");
    }

    Messages.Add(new Message(name, sender, receiver, sort, kind, replyTo, NextOrder++, enclosingOperand));
    if (enclosingOperand is not null)
    {
      Cover(enclosingOperand, name);
    }

    return this;
  }
}
