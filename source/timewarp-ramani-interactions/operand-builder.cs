#region Purpose
// Nested builder for the messages and nested fragments of one operand.
#endregion
#region Design
// Messages declared here are covered by this operand and by each ancestor operand. Cover is
// internal: it adds an already declared message so the IN005 test can share one message across
// two operands. UML gives each message one enclosing operand, so Cover is not an authoring method.
// The lambda form completes the operand when the lambda returns.
//
// Call:
// Declares a synchronous call in this operand.
//
// Signal:
// Declares an asynchronous signal in this operand.
//
// Reply:
// Declares a reply in this operand.
//
// Create:
// Declares a create message in this operand.
//
// Delete:
// Declares a delete message in this operand.
//
// Lost:
// Declares a lost message in this operand.
//
// Found:
// Declares a found message in this operand.
//
// Cover:
// Adds an already declared message to this operand's coverage.
//
// Note:
// Declares a note in this operand.
//
// Use:
// Declares an interaction use in this operand.
#endregion

namespace TimeWarp.Ramani.Interactions;

public sealed class OperandBuilder
{
  private readonly InteractionBuilder ParentInteractionBuilder;
  private readonly string Name;
  private bool Completed;

  internal OperandBuilder(InteractionBuilder parentInteractionBuilder, string name)
  {
    ParentInteractionBuilder = parentInteractionBuilder;
    Name = name;
  }

  public OperandBuilder Call(string name, string sender, string receiver) =>
    Message(name, sender, receiver, MessageSort.SynchronousCall, MessageKind.Complete, replyTo: null);

  public OperandBuilder Signal(string name, string sender, string receiver) =>
    Message(name, sender, receiver, MessageSort.AsynchronousSignal, MessageKind.Complete, replyTo: null);

  public OperandBuilder Reply(string name, string sender, string receiver, string replyTo) =>
    Message(name, sender, receiver, MessageSort.Reply, MessageKind.Complete, replyTo);

  public OperandBuilder Create(string name, string sender, string receiver) =>
    Message(name, sender, receiver, MessageSort.Create, MessageKind.Complete, replyTo: null);

  public OperandBuilder Delete(string name, string sender, string receiver) =>
    Message(name, sender, receiver, MessageSort.Delete, MessageKind.Complete, replyTo: null);

  public OperandBuilder Lost(string name, string sender) =>
    Message(name, sender, receiver: null, MessageSort.AsynchronousSignal, MessageKind.Lost, replyTo: null);

  public OperandBuilder Found(string name, string receiver) =>
    Message(name, sender: null, receiver, MessageSort.AsynchronousSignal, MessageKind.Found, replyTo: null);

  internal OperandBuilder Cover(string messageName)
  {
    InteractionBuilder.RequireIdentifier(messageName, "message");
    RequireOpen();
    if (!ParentInteractionBuilder.HasMessage(messageName))
    {
      throw new InvalidOperationException($"Message '{messageName}' is not declared.");
    }

    ParentInteractionBuilder.Cover(Name, messageName);
    return this;
  }

  public OperandBuilder Note(string name, string lifeline, string constraint)
  {
    RequireOpen();
    ParentInteractionBuilder.AddNote(name, lifeline, constraint, Name);
    return this;
  }

  public OperandBuilder Use(string name, string refersTo, params string[] lifelines)
  {
    RequireOpen();
    ParentInteractionBuilder.AddUse(name, refersTo, lifelines, Name);
    return this;
  }

  public OperandBuilder Alt(string name, Action<FragmentBuilder> configure) =>
    Fragment(InteractionOperator.Alt, name, configure);

  public OperandBuilder Opt(string name, string? guard, Action<OperandBuilder> configure) =>
    Single(InteractionOperator.Opt, name, minimum: null, maximum: null, guard, configure);

  public OperandBuilder Loop(string name, int minimum, int? maximum, string? guard, Action<OperandBuilder> configure) =>
    Single(InteractionOperator.Loop, name, minimum, maximum, guard, configure);

  public OperandBuilder Par(string name, Action<FragmentBuilder> configure) =>
    Fragment(InteractionOperator.Par, name, configure);

  public OperandBuilder Break(string name, string? guard, Action<OperandBuilder> configure) =>
    Single(InteractionOperator.Break, name, minimum: null, maximum: null, guard, configure);

  public OperandBuilder Critical(string name, Action<FragmentBuilder> configure) =>
    Fragment(InteractionOperator.Critical, name, configure);

  public OperandBuilder Fragment(InteractionOperator interactionOperator, string name, Action<FragmentBuilder> configure)
  {
    RequireOpen();
    ParentInteractionBuilder.AddFragment(interactionOperator, name, minimum: null, maximum: null, Name, configure);
    return this;
  }

  internal void Complete() => Completed = true;

  private OperandBuilder Single
  (
    InteractionOperator interactionOperator,
    string name,
    int? minimum,
    int? maximum,
    string? guard,
    Action<OperandBuilder> configure
  )
  {
    RequireOpen();
    ParentInteractionBuilder.AddSingle(interactionOperator, name, minimum, maximum, guard, configure, Name);
    return this;
  }

  private OperandBuilder Message
  (
    string name,
    string? sender,
    string? receiver,
    MessageSort messageSort,
    MessageKind messageKind,
    string? replyTo
  )
  {
    RequireOpen();
    ParentInteractionBuilder.AddMessage(name, sender, receiver, messageSort, messageKind, replyTo, Name);
    return this;
  }

  private void RequireOpen()
  {
    if (Completed)
    {
      throw new InvalidOperationException($"Operand '{Name}' is already complete.");
    }
  }
}
