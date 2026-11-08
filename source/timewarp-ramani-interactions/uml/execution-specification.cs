#region Purpose
// An execution specification: the activation bar on a lifeline, from a call's receive to the matching reply's send.
#endregion
#region Design
// Derived at Build from each reply whose ReplyTo names a synchronous call. The bar is on the
// call's receiver. Two replies in different alt operands produce two specifications that share
// a start, and the Mermaid emitter activates once and deactivates on each reply.
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

/// <summary>
/// An activation (UML 2.5.1 ExecutionSpecification).
/// </summary>
public sealed class ExecutionSpecification
{
  internal ExecutionSpecification(string name, string lifelineName, string startMessage, string finishMessage)
  {
    Name = name;
    LifelineName = lifelineName;
    StartMessage = startMessage;
    FinishMessage = finishMessage;
  }

  /// <summary>Gets the specification name, <c>call/reply</c>.</summary>
  public string Name { get; }

  /// <summary>Gets the lifeline the activation sits on.</summary>
  public string LifelineName { get; }

  /// <summary>Gets the message whose receive starts the activation.</summary>
  public string StartMessage { get; }

  /// <summary>Gets the message whose send finishes the activation.</summary>
  public string FinishMessage { get; }
}
