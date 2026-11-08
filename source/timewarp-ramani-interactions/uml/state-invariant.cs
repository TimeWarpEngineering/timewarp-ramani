#region Purpose
// A constraint note on one lifeline.
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

/// <summary>
/// A state invariant on a lifeline (UML 2.5.1 StateInvariant). Mermaid draws it as a note.
/// </summary>
public sealed class StateInvariant
{
  internal StateInvariant(string name, string lifelineName, string constraint, int order, string? enclosingOperand)
  {
    Name = name;
    LifelineName = lifelineName;
    Constraint = constraint;
    Order = order;
    EnclosingOperand = enclosingOperand;
  }

  /// <summary>Gets the invariant name.</summary>
  public string Name { get; }

  /// <summary>Gets the lifeline the note sits on.</summary>
  public string LifelineName { get; }

  /// <summary>Gets the constraint text.</summary>
  public string Constraint { get; }

  /// <summary>Gets the declaration order of this note among the interaction's sequenced items.</summary>
  public int Order { get; }

  /// <summary>Gets the operand that contains this note, or null at the top level.</summary>
  public string? EnclosingOperand { get; }
}
