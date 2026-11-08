#region Purpose
// Nested builder for the messages and nested fragments of one operand.
#endregion
#region Design
// Messages declared here are covered by this operand and by each ancestor operand. Cover is
// internal: it adds an already declared message so the IN005 test can share one message across
// two operands. UML gives each message one enclosing operand, so Cover is not an authoring method.
// The lambda form completes the operand when the lambda returns.
#endregion

namespace TimeWarp.Ramani.Interactions;

/// <summary>
/// Builds the contents of one interaction operand.
/// </summary>
public sealed class OperandBuilder
{
  private readonly InteractionBuilder Parent;
  private readonly string Name;
  private bool Completed;

  internal OperandBuilder(InteractionBuilder parent, string name)
  {
    Parent = parent;
    Name = name;
  }

  /// <summary>Declares a synchronous call in this operand.</summary>
  /// <param name="name">The message name.</param>
  /// <param name="sender">The sender lifeline.</param>
  /// <param name="receiver">The receiver lifeline.</param>
  /// <returns>This builder.</returns>
  public OperandBuilder Call(string name, string sender, string receiver) =>
    Message(name, sender, receiver, MessageSort.SynchronousCall, MessageKind.Complete, replyTo: null);

  /// <summary>Declares an asynchronous signal in this operand.</summary>
  /// <param name="name">The message name.</param>
  /// <param name="sender">The sender lifeline.</param>
  /// <param name="receiver">The receiver lifeline.</param>
  /// <returns>This builder.</returns>
  public OperandBuilder Signal(string name, string sender, string receiver) =>
    Message(name, sender, receiver, MessageSort.AsynchronousSignal, MessageKind.Complete, replyTo: null);

  /// <summary>Declares a reply in this operand.</summary>
  /// <param name="name">The reply name.</param>
  /// <param name="sender">The sender lifeline.</param>
  /// <param name="receiver">The receiver lifeline.</param>
  /// <param name="replyTo">The synchronous call this reply answers.</param>
  /// <returns>This builder.</returns>
  public OperandBuilder Reply(string name, string sender, string receiver, string replyTo) =>
    Message(name, sender, receiver, MessageSort.Reply, MessageKind.Complete, replyTo);

  /// <summary>Declares a create message in this operand.</summary>
  /// <param name="name">The message name.</param>
  /// <param name="sender">The sender lifeline.</param>
  /// <param name="receiver">The lifeline this message creates.</param>
  /// <returns>This builder.</returns>
  public OperandBuilder Create(string name, string sender, string receiver) =>
    Message(name, sender, receiver, MessageSort.Create, MessageKind.Complete, replyTo: null);

  /// <summary>Declares a delete message in this operand.</summary>
  /// <param name="name">The message name.</param>
  /// <param name="sender">The sender lifeline.</param>
  /// <param name="receiver">The lifeline this message destroys.</param>
  /// <returns>This builder.</returns>
  public OperandBuilder Delete(string name, string sender, string receiver) =>
    Message(name, sender, receiver, MessageSort.Delete, MessageKind.Complete, replyTo: null);

  /// <summary>Declares a lost message in this operand.</summary>
  /// <param name="name">The message name.</param>
  /// <param name="sender">The sender lifeline.</param>
  /// <returns>This builder.</returns>
  public OperandBuilder Lost(string name, string sender) =>
    Message(name, sender, receiver: null, MessageSort.AsynchronousSignal, MessageKind.Lost, replyTo: null);

  /// <summary>Declares a found message in this operand.</summary>
  /// <param name="name">The message name.</param>
  /// <param name="receiver">The receiver lifeline.</param>
  /// <returns>This builder.</returns>
  public OperandBuilder Found(string name, string receiver) =>
    Message(name, sender: null, receiver, MessageSort.AsynchronousSignal, MessageKind.Found, replyTo: null);

  /// <summary>Adds an already declared message to this operand's coverage.</summary>
  /// <param name="messageName">The message name.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the message is not declared, or this operand is complete.</exception>
  internal OperandBuilder Cover(string messageName)
  {
    InteractionBuilder.RequireIdentifier(messageName, "message");
    RequireOpen();
    if (!Parent.HasMessage(messageName))
    {
      throw new InvalidOperationException($"Message '{messageName}' is not declared.");
    }

    Parent.Cover(Name, messageName);
    return this;
  }

  /// <summary>Declares a note in this operand.</summary>
  /// <param name="name">The invariant name.</param>
  /// <param name="lifeline">The lifeline the note sits on.</param>
  /// <param name="constraint">The note text.</param>
  /// <returns>This builder.</returns>
  public OperandBuilder Note(string name, string lifeline, string constraint)
  {
    RequireOpen();
    Parent.AddNote(name, lifeline, constraint, Name);
    return this;
  }

  /// <summary>Declares an interaction use in this operand.</summary>
  /// <param name="name">The use name.</param>
  /// <param name="refersTo">The interaction name.</param>
  /// <param name="lifelines">The lifelines the use covers.</param>
  /// <returns>This builder.</returns>
  public OperandBuilder Use(string name, string refersTo, params string[] lifelines)
  {
    RequireOpen();
    Parent.AddUse(name, refersTo, lifelines, Name);
    return this;
  }

  /// <summary>Declares a nested alt fragment.</summary>
  /// <param name="name">The fragment name.</param>
  /// <param name="configure">Adds operands.</param>
  /// <returns>This builder.</returns>
  public OperandBuilder Alt(string name, Action<FragmentBuilder> configure) =>
    Fragment(InteractionOperator.Alt, name, configure);

  /// <summary>Declares a nested opt fragment.</summary>
  /// <param name="name">The fragment and operand name.</param>
  /// <param name="guard">The guard text, or null.</param>
  /// <param name="configure">Adds the messages of the operand.</param>
  /// <returns>This builder.</returns>
  public OperandBuilder Opt(string name, string? guard, Action<OperandBuilder> configure) =>
    Single(InteractionOperator.Opt, name, minimum: null, maximum: null, guard, configure);

  /// <summary>Declares a nested loop fragment.</summary>
  /// <param name="name">The fragment and operand name.</param>
  /// <param name="minimum">The minimum repetitions.</param>
  /// <param name="maximum">The maximum repetitions, or null when unbounded.</param>
  /// <param name="guard">The guard text, or null.</param>
  /// <param name="configure">Adds the messages of the body.</param>
  /// <returns>This builder.</returns>
  public OperandBuilder Loop(string name, int minimum, int? maximum, string? guard, Action<OperandBuilder> configure) =>
    Single(InteractionOperator.Loop, name, minimum, maximum, guard, configure);

  /// <summary>Declares a nested par fragment.</summary>
  /// <param name="name">The fragment name.</param>
  /// <param name="configure">Adds operands.</param>
  /// <returns>This builder.</returns>
  public OperandBuilder Par(string name, Action<FragmentBuilder> configure) =>
    Fragment(InteractionOperator.Par, name, configure);

  /// <summary>Declares a nested break fragment.</summary>
  /// <param name="name">The fragment and operand name.</param>
  /// <param name="guard">The guard text, or null.</param>
  /// <param name="configure">Adds the messages of the operand.</param>
  /// <returns>This builder.</returns>
  public OperandBuilder Break(string name, string? guard, Action<OperandBuilder> configure) =>
    Single(InteractionOperator.Break, name, minimum: null, maximum: null, guard, configure);

  /// <summary>Declares a nested critical fragment.</summary>
  /// <param name="name">The fragment name.</param>
  /// <param name="configure">Adds operands.</param>
  /// <returns>This builder.</returns>
  public OperandBuilder Critical(string name, Action<FragmentBuilder> configure) =>
    Fragment(InteractionOperator.Critical, name, configure);

  /// <summary>Declares a nested combined fragment.</summary>
  /// <param name="operator">The operator.</param>
  /// <param name="name">The fragment name.</param>
  /// <param name="configure">Adds operands.</param>
  /// <returns>This builder.</returns>
  public OperandBuilder Fragment(InteractionOperator @operator, string name, Action<FragmentBuilder> configure)
  {
    RequireOpen();
    Parent.AddFragment(@operator, name, minimum: null, maximum: null, Name, configure);
    return this;
  }

  internal void Complete() => Completed = true;

  private OperandBuilder Single
  (
    InteractionOperator @operator,
    string name,
    int? minimum,
    int? maximum,
    string? guard,
    Action<OperandBuilder> configure
  )
  {
    RequireOpen();
    Parent.AddSingle(@operator, name, minimum, maximum, guard, configure, Name);
    return this;
  }

  private OperandBuilder Message
  (
    string name,
    string? sender,
    string? receiver,
    MessageSort sort,
    MessageKind kind,
    string? replyTo
  )
  {
    RequireOpen();
    Parent.AddMessage(name, sender, receiver, sort, kind, replyTo, Name);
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
