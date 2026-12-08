#region Purpose
// Message clauses on the interaction builder.
#endregion

#region Design
// Reply:
// Declares a reply to a synchronous call.
//
// Create:
// Declares a create message. It must be the first event on receiver.
//
// Delete:
// Declares a delete message. Later events on receiver are illegal.
//
// Lost:
// Declares a lost message. It has a sender and no receiver.
//
// Found:
// Declares a found message. It has a receiver and no sender.
#endregion

namespace TimeWarp.Ramani.Interactions;

public sealed partial class InteractionBuilder
{
  public InteractionBuilder Call(string name, string sender, string receiver) =>
    AddMessage(name, sender, receiver, MessageSort.SynchronousCall, MessageKind.Complete, replyTo: null, enclosingOperand: null);

  public InteractionBuilder Signal(string name, string sender, string receiver) =>
    AddMessage(name, sender, receiver, MessageSort.AsynchronousSignal, MessageKind.Complete, replyTo: null, enclosingOperand: null);

  public InteractionBuilder Reply(string name, string sender, string receiver, string replyTo) =>
    AddMessage(name, sender, receiver, MessageSort.Reply, MessageKind.Complete, replyTo, enclosingOperand: null);

  public InteractionBuilder Create(string name, string sender, string receiver) =>
    AddMessage(name, sender, receiver, MessageSort.Create, MessageKind.Complete, replyTo: null, enclosingOperand: null);

  public InteractionBuilder Delete(string name, string sender, string receiver) =>
    AddMessage(name, sender, receiver, MessageSort.Delete, MessageKind.Complete, replyTo: null, enclosingOperand: null);

  public InteractionBuilder Lost(string name, string sender) =>
    AddMessage(name, sender, receiver: null, MessageSort.AsynchronousSignal, MessageKind.Lost, replyTo: null, enclosingOperand: null);

  public InteractionBuilder Found(string name, string receiver) =>
    AddMessage(name, sender: null, receiver, MessageSort.AsynchronousSignal, MessageKind.Found, replyTo: null, enclosingOperand: null);

  internal InteractionBuilder AddMessage
  (
    string name,
    string? sender,
    string? receiver,
    MessageSort messageSort,
    MessageKind messageKind,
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

    Messages.Add(new Message(name, sender, receiver, messageSort, messageKind, replyTo, NextOrder++, enclosingOperand));
    if (enclosingOperand is not null)
    {
      Cover(enclosingOperand, name);
    }

    return this;
  }
}
