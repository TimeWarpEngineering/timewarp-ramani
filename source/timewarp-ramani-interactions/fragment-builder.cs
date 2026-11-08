#region Purpose
// Nested builder for the operands of one combined fragment.
#endregion
#region Design
// The lambda form completes the fragment when the lambda returns. A later Operand throws.
// Else stores the guard text "else", which alt takes when no earlier operand's guard holds.
#endregion

namespace TimeWarp.Ramani.Interactions;

/// <summary>
/// Builds the operands of one combined fragment.
/// </summary>
public sealed class FragmentBuilder
{
  private readonly InteractionBuilder Parent;
  private readonly string Name;
  private bool Completed;

  internal FragmentBuilder(InteractionBuilder parent, string name)
  {
    Parent = parent;
    Name = name;
  }

  /// <summary>
  /// Adds an operand.
  /// </summary>
  /// <param name="name">The operand name, unique among operands of this interaction.</param>
  /// <param name="guard">The guard text, or null when the operand has none.</param>
  /// <param name="configure">Adds messages, notes, uses, and nested fragments.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when this fragment is already complete.</exception>
  public FragmentBuilder Operand(string name, string? guard, Action<OperandBuilder> configure)
  {
    RequireOpen();
    Parent.OpenOperand(Name, name, guard, configure);
    return this;
  }

  /// <summary>
  /// Adds an else operand. The guard text is <c>else</c>.
  /// </summary>
  /// <param name="name">The operand name.</param>
  /// <param name="configure">Adds the messages of the else branch.</param>
  /// <returns>This builder.</returns>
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
