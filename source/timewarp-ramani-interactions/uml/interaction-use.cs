#region Purpose
// An interaction use: a reference to another interaction in the same model.
#endregion
#region Design
// RefersTo is an interaction name in the same catalog: the root or an Also collaborator.
// IN008 requires that name to exist and the use graph to be acyclic.
//
// RefersTo:
// Gets the interaction this use refers to.
//
// Lifelines:
// Gets the lifelines the use covers.
//
// Order:
// Gets the declaration order of this use among the interaction's sequenced items.
//
// EnclosingOperand:
// Gets the operand that contains this use, or null at the top level.
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

public sealed class InteractionUse
{
  internal InteractionUse
  (
    string name,
    string refersTo,
    IReadOnlyList<string> lifelines,
    int order,
    string? enclosingOperand
  )
  {
    Name = name;
    RefersTo = refersTo;
    Lifelines = lifelines;
    Order = order;
    EnclosingOperand = enclosingOperand;
  }

  public string Name { get; }

  public string RefersTo { get; }

  public IReadOnlyList<string> Lifelines { get; }

  public int Order { get; }

  public string? EnclosingOperand { get; }
}
