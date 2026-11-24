#region Purpose
// One role that a user or another system plays toward a subject.
#endregion
#region Design
// Name is an identifier so Mermaid can use it as the actor id. Label is the display text and
// defaults to the name.
#endregion

namespace TimeWarp.Ramani.UseCases.Uml;

/// <summary>
/// An actor (UML 2.5.1 Actor).
/// </summary>
public sealed class Actor
{
  internal Actor(string name, string label)
  {
    Name = name;
    Label = label;
  }

  /// <summary>Gets the actor name, unique among the elements of the model.</summary>
  public string Name { get; }

  /// <summary>Gets the display text. It is the name unless a label was given.</summary>
  public string Label { get; }
}
