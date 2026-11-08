#region Purpose
// A combined fragment: an operator, its operands, and loop bounds.
#endregion
#region Design
// Minimum and Maximum are read by IN007 and only meaningful for Loop. Null Maximum is unbounded.
// EnclosingOperand places the fragment inside another operand; null is the top level of the interaction.
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

/// <summary>
/// A combined fragment (UML 2.5.1 CombinedFragment).
/// </summary>
public sealed class CombinedFragment
{
  internal CombinedFragment
  (
    string name,
    InteractionOperator @operator,
    IReadOnlyList<InteractionOperand> operands,
    int? minimum,
    int? maximum,
    int order,
    string? enclosingOperand
  )
  {
    Name = name;
    Operator = @operator;
    Operands = operands;
    Minimum = minimum;
    Maximum = maximum;
    Order = order;
    EnclosingOperand = enclosingOperand;
  }

  /// <summary>Gets the fragment name.</summary>
  public string Name { get; }

  /// <summary>Gets the operator.</summary>
  public InteractionOperator Operator { get; }

  /// <summary>Gets the operands, in declaration order.</summary>
  public IReadOnlyList<InteractionOperand> Operands { get; }

  /// <summary>Gets the loop minimum, or null when the operator is not a loop.</summary>
  public int? Minimum { get; }

  /// <summary>Gets the loop maximum, or null when the loop is unbounded or the operator is not a loop.</summary>
  public int? Maximum { get; }

  /// <summary>Gets the declaration order of this fragment among the interaction's sequenced items.</summary>
  public int Order { get; }

  /// <summary>Gets the operand that contains this fragment, or null at the top level.</summary>
  public string? EnclosingOperand { get; }
}
