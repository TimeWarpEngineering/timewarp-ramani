#region Purpose
// An execution specification: the activation bar on a lifeline, from a call's receive to the matching reply's send.
#endregion
#region Design
// Derived at Build from each reply whose ReplyTo names a synchronous call. The bar is on the
// call's receiver. Two replies in different alt operands produce two specifications that share
// a start. Mermaid closes the bar at each reply and reopens it in each later alt operand.
//
// LifelineName:
// Gets the lifeline the activation sits on.
//
// StartMessage:
// Gets the message whose receive starts the activation.
//
// FinishMessage:
// Gets the message whose send finishes the activation.
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

public sealed class ExecutionSpecification
{
  internal ExecutionSpecification(string name, string lifelineName, string startMessage, string finishMessage)
  {
    Name = name;
    LifelineName = lifelineName;
    StartMessage = startMessage;
    FinishMessage = finishMessage;
  }

  public string Name { get; }

  public string LifelineName { get; }

  public string StartMessage { get; }

  public string FinishMessage { get; }
}
