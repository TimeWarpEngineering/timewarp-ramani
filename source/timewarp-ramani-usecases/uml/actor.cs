#region Purpose
// One role that a user or another system plays toward a subject.
#endregion
#region Design
// Name is an identifier so Mermaid can use it as the actor id. Label is the display text and
// defaults to the name.
//
// Name:
// Gets the actor name, unique among the elements of the model.
//
// Label:
// Gets the display text. It is the name unless a label was given.
#endregion

namespace TimeWarp.Ramani.UseCases.Uml;

public sealed class Actor
{
  internal Actor(string name, string label)
  {
    Name = name;
    Label = label;
  }

  public string Name { get; }

  public string Label { get; }
}
