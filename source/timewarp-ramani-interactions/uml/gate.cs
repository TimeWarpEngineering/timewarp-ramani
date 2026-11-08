#region Purpose
// A gate where a message enters or leaves the interaction.
#endregion
#region Design
// Mermaid has no gate. A lost or found message whose Gate.MessageName matches uses the gate name
// as the missing end of the arrow. Other gates are part of the model and are not drawn.
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

/// <summary>
/// A gate on the interaction frame (UML 2.5.1 Gate).
/// </summary>
public sealed class Gate
{
  internal Gate(string name, string? messageName)
  {
    Name = name;
    MessageName = messageName;
  }

  /// <summary>Gets the gate name.</summary>
  public string Name { get; }

  /// <summary>Gets the message that passes through this gate, or null when the gate is unnamed on a message.</summary>
  public string? MessageName { get; }
}
