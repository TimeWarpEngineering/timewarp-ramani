#region Purpose
// A named point in a use case where an extending use case may add behavior.
#endregion

namespace TimeWarp.Ramani.UseCases.Uml;

/// <summary>
/// An extension point (UML 2.5.1 ExtensionPoint).
/// </summary>
public sealed class ExtensionPoint
{
  internal ExtensionPoint(string name, string label)
  {
    Name = name;
    Label = label;
  }

  /// <summary>Gets the extension point name, unique within its use case.</summary>
  public string Name { get; }

  /// <summary>Gets the display text. It is the name unless a label was given.</summary>
  public string Label { get; }
}
