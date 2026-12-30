#region Purpose
// One participant in a built interaction.
#endregion
#region Design
// ClassName is optional. When it is set, DefinitionValidator requires a bound class model that
// declares that class (IN009). IsActor selects Pele `actor` rather than `participant`.
//
// ClassName:
// Gets the class that types this lifeline, or null when the lifeline is untyped.
//
// IsActor:
// Gets whether Pele draws this lifeline as an actor.
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

public sealed class Lifeline
{
  internal Lifeline(string name, string? className, bool isActor)
  {
    Name = name;
    ClassName = className;
    IsActor = isActor;
  }

  public string Name { get; }

  public string? ClassName { get; }

  public bool IsActor { get; }

  public LifelineTarget? LifelineTarget { get; internal init; }
}
