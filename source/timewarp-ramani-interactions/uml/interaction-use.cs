#region Purpose
// An interaction use: a reference to another interaction in the same model.
#endregion
#region Design
// RefersTo is an interaction name in the same catalog: the root or an Also collaborator.
// IN008 requires that name to exist and the use graph to be acyclic.
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

/// <summary>
/// A reference to another interaction (UML 2.5.1 InteractionUse).
/// </summary>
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

  /// <summary>Gets the use name.</summary>
  public string Name { get; }

  /// <summary>Gets the interaction this use refers to.</summary>
  public string RefersTo { get; }

  /// <summary>Gets the lifelines the use covers.</summary>
  public IReadOnlyList<string> Lifelines { get; }

  /// <summary>Gets the declaration order of this use among the interaction's sequenced items.</summary>
  public int Order { get; }

  /// <summary>Gets the operand that contains this use, or null at the top level.</summary>
  public string? EnclosingOperand { get; }
}
