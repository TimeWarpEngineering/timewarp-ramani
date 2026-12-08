#region Purpose
// One extend: the extension adds to the extended use case at its extension points.
#endregion
#region Design
// UML gives an Extend one or more extension locations. UC003 requires at least one and requires
// each to be declared on the extended use case. A null condition means the extension always applies.
//
// Extension:
// Gets the use case that adds behavior.
//
// ExtendedCase:
// Gets the use case that is extended.
//
// ExtensionPoints:
// Gets the names of the extension points on the extended use case, in declaration order.
//
// Condition:
// Gets the condition text, or null when the extension always applies.
#endregion

namespace TimeWarp.Ramani.UseCases.Uml;

public sealed class Extend
{
  internal Extend(string extension, string extendedCase, IReadOnlyList<string> extensionPoints, string? condition)
  {
    Extension = extension;
    ExtendedCase = extendedCase;
    ExtensionPoints = extensionPoints;
    Condition = condition;
  }

  public string Extension { get; }

  public string ExtendedCase { get; }

  public IReadOnlyList<string> ExtensionPoints { get; }

  public string? Condition { get; }
}
