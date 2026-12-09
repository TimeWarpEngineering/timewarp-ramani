#region Purpose
// Nested builder for the operands of one combined fragment.
#endregion
#region Design
// The lambda form completes the fragment when the lambda returns. A later Operand throws.
// Else stores the guard text "else", which alt takes when no earlier operand's guard holds.
//
// Else:
// Adds an else operand. The guard text is `else`.
#endregion

namespace TimeWarp.Ramani.Interactions;

public sealed class FragmentBuilder
{
  private readonly InteractionBuilder ParentInteractionBuilder;
  private readonly string Name;
  private bool Completed;

  internal FragmentBuilder(InteractionBuilder parentInteractionBuilder, string name)
  {
    ParentInteractionBuilder = parentInteractionBuilder;
    Name = name;
  }

  public FragmentBuilder Operand(string name, string? guard, Action<OperandBuilder> configure)
  {
    RequireOpen();
    ParentInteractionBuilder.OpenOperand(Name, name, guard, configure);
    return this;
  }

  public FragmentBuilder Else(string name, Action<OperandBuilder> configure) => Operand(name, "else", configure);

  internal void Complete() => Completed = true;

  private void RequireOpen()
  {
    if (Completed)
    {
      throw new InvalidOperationException($"Combined fragment '{Name}' is already complete.");
    }
  }
}
