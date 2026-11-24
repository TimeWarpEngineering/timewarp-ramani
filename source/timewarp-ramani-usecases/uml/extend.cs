#region Purpose
// One extend: the extension adds to the extended use case at its extension points.
#endregion
#region Design
// UML gives an Extend one or more extension locations. UC003 requires at least one and requires
// each to be declared on the extended use case. A null condition means the extension always applies.
#endregion

namespace TimeWarp.Ramani.UseCases.Uml;

/// <summary>
/// An extend (UML 2.5.1 Extend). <see cref="Extension"/> adds to <see cref="ExtendedCase"/>.
/// </summary>
public sealed class Extend
{
  internal Extend(string extension, string extendedCase, IReadOnlyList<string> extensionPoints, string? condition)
  {
    Extension = extension;
    ExtendedCase = extendedCase;
    ExtensionPoints = extensionPoints;
    Condition = condition;
  }

  /// <summary>Gets the use case that adds behavior.</summary>
  public string Extension { get; }

  /// <summary>Gets the use case that is extended.</summary>
  public string ExtendedCase { get; }

  /// <summary>Gets the names of the extension points on the extended use case, in declaration order.</summary>
  public IReadOnlyList<string> ExtensionPoints { get; }

  /// <summary>Gets the condition text, or null when the extension always applies.</summary>
  public string? Condition { get; }
}
