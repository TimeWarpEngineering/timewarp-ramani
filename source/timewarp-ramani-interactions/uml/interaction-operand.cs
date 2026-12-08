#region Purpose
// One operand of a combined fragment, with an optional guard and the messages it covers.
#endregion
#region Design
// Messages includes nested coverage, so a child operand's message is also listed on its ancestors.
// IN005 treats two operands as overlapping when they share a message and neither contains the other.
//
// Guard:
// Gets the guard text, or null when the operand has none. `else` is the default alt operand.
//
// Messages:
// Gets the message names this operand covers, including messages in nested fragments.
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

public sealed class InteractionOperand
{
  internal InteractionOperand(string name, string? guard, IReadOnlyList<string> messages)
  {
    Name = name;
    Guard = guard;
    Messages = messages;
  }

  public string Name { get; }

  public string? Guard { get; }

  public IReadOnlyList<string> Messages { get; }
}
