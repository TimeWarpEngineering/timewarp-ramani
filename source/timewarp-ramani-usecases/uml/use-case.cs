#region Purpose
// One behavior a subject offers to its actors.
#endregion
#region Design
// Subjects lists the subject names in declaration order. UML allows several. UC004 allows at most
// one, so Pele can draw each use case inside one boundary. ExtensionPoints are the points an
// Extend may name.
#endregion

namespace TimeWarp.Ramani.UseCases.Uml;

/// <summary>
/// A use case (UML 2.5.1 UseCase).
/// </summary>
public sealed class UseCase
{
  internal UseCase(string name, string label, IReadOnlyList<string> subjects, IReadOnlyList<ExtensionPoint> extensionPoints)
  {
    Name = name;
    Label = label;
    Subjects = subjects;
    ExtensionPoints = extensionPoints;
  }

  /// <summary>Gets the use case name, unique among the elements of the model.</summary>
  public string Name { get; }

  /// <summary>Gets the display text. It is the name unless a label was given.</summary>
  public string Label { get; }

  /// <summary>Gets the names of the subjects this use case belongs to, in declaration order.</summary>
  public IReadOnlyList<string> Subjects { get; }

  /// <summary>Gets the extension points, in declaration order.</summary>
  public IReadOnlyList<ExtensionPoint> ExtensionPoints { get; }
}
