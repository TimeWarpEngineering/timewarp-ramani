#region Purpose
// One operand of a combined fragment, with an optional guard and the messages it covers.
#endregion
#region Design
// Messages includes nested coverage, so a child operand's message is also listed on its ancestors.
// IN005 treats two operands as overlapping when they share a message and neither contains the other.
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

/// <summary>
/// An operand of a <see cref="CombinedFragment"/> (UML 2.5.1 InteractionOperand).
/// </summary>
public sealed class InteractionOperand
{
  internal InteractionOperand(string name, string? guard, IReadOnlyList<string> messages)
  {
    Name = name;
    Guard = guard;
    Messages = messages;
  }

  /// <summary>Gets the operand name.</summary>
  public string Name { get; }

  /// <summary>Gets the guard text, or null when the operand has none. <c>else</c> is the default alt operand.</summary>
  public string? Guard { get; }

  /// <summary>Gets the message names this operand covers, including messages in nested fragments.</summary>
  public IReadOnlyList<string> Messages { get; }
}
