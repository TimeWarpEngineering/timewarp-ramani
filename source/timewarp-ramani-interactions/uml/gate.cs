#region Purpose
// A gate where a message enters or leaves the interaction.
#endregion
#region Design
// Mermaid has no gate. A lost or found message whose Gate.MessageName matches uses the gate name
// as the missing end of the arrow. Other gates are part of the model and are not drawn.
//
// MessageName:
// Gets the message that passes through this gate, or null when the gate is unnamed on a message.
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

public sealed class Gate
{
  internal Gate(string name, string? messageName)
  {
    Name = name;
    MessageName = messageName;
  }

  public string Name { get; }

  public string? MessageName { get; }
}
