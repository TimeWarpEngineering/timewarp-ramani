#region Purpose
// One participant in a built interaction.
#endregion
#region Design
// ClassName is optional. When it is set, DefinitionValidator requires a bound class model that
// declares that class (IN009). IsActor selects Mermaid `actor` rather than `participant`.
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

/// <summary>
/// A lifeline (UML 2.5.1 Lifeline).
/// </summary>
public sealed class Lifeline
{
  internal Lifeline(string name, string? className, bool isActor)
  {
    Name = name;
    ClassName = className;
    IsActor = isActor;
  }

  /// <summary>Gets the lifeline name.</summary>
  public string Name { get; }

  /// <summary>Gets the class that types this lifeline, or null when the lifeline is untyped.</summary>
  public string? ClassName { get; }

  /// <summary>Gets whether Mermaid draws this lifeline as an actor.</summary>
  public bool IsActor { get; }
}
