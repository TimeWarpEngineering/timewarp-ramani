#region Purpose
// A combined fragment: an operator, its operands, and loop bounds.
#endregion
#region Design
// Minimum and Maximum are read by IN007 and only meaningful for Loop. Null Maximum is unbounded.
// EnclosingOperand places the fragment inside another operand; null is the top level of the interaction.
//
// Operands:
// Gets the operands, in declaration order.
//
// Minimum:
// Gets the loop minimum, or null when the operator is not a loop.
//
// Maximum:
// Gets the loop maximum, or null when the loop is unbounded or the operator is not a loop.
//
// Order:
// Gets the declaration order of this fragment among the interaction's sequenced items.
//
// EnclosingOperand:
// Gets the operand that contains this fragment, or null at the top level.
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

public sealed class CombinedFragment
{
  internal CombinedFragment
  (
    string name,
    InteractionOperator interactionOperator,
    IReadOnlyList<InteractionOperand> operands,
    int? minimum,
    int? maximum,
    int order,
    string? enclosingOperand
  )
  {
    Name = name;
    InteractionOperator = interactionOperator;
    Operands = operands;
    Minimum = minimum;
    Maximum = maximum;
    Order = order;
    EnclosingOperand = enclosingOperand;
  }

  public string Name { get; }

  public InteractionOperator InteractionOperator { get; }

  public IReadOnlyList<InteractionOperand> Operands { get; }

  public int? Minimum { get; }

  public int? Maximum { get; }

  public int Order { get; }

  public string? EnclosingOperand { get; }
}
