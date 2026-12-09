#region Purpose
// A named point in a use case where an extending use case may add behavior.
#endregion

#region Design
// Name:
// Gets the extension point name, unique within its use case.
//
// Label:
// Gets the display text. It is the name unless a label was given.
#endregion

namespace TimeWarp.Ramani.UseCases.Uml;

public sealed class ExtensionPoint
{
  internal ExtensionPoint(string name, string label)
  {
    Name = name;
    Label = label;
  }

  public string Name { get; }

  public string Label { get; }
}
