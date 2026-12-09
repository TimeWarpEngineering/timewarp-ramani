#region Purpose
// A constraint note on one lifeline.
#endregion

#region Design
// LifelineName:
// Gets the lifeline the note sits on.
//
// Order:
// Gets the declaration order of this note among the interaction's sequenced items.
//
// EnclosingOperand:
// Gets the operand that contains this note, or null at the top level.
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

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

  public string Name { get; }

  public string LifelineName { get; }

  public string Constraint { get; }

  public int Order { get; }

  public string? EnclosingOperand { get; }
}
