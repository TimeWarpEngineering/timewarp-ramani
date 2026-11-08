#region Purpose
// The operator of a combined fragment.
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

/// <summary>
/// The operator of a <see cref="CombinedFragment"/> (UML 2.5.1 InteractionOperatorKind).
/// </summary>
public enum InteractionOperator
{
  /// <summary>Alternative operands. One operand whose guard holds is taken.</summary>
  Alt,

  /// <summary>An optional operand, taken when its guard holds.</summary>
  Opt,

  /// <summary>A repeated operand.</summary>
  Loop,

  /// <summary>Operands that run in parallel.</summary>
  Par,

  /// <summary>An operand that replaces the rest of the enclosing fragment when its guard holds.</summary>
  Break,

  /// <summary>A critical region. Operands are not interleaved with events outside the fragment.</summary>
  Critical,

  /// <summary>An invalid trace. The operand describes what must not happen.</summary>
  Neg,

  /// <summary>A reference frame. The body is an <see cref="InteractionUse"/>.</summary>
  Ref,

  /// <summary>Weak sequencing of the operands.</summary>
  Seq,

  /// <summary>Strict sequencing of the operands.</summary>
  Strict,

  /// <summary>Message types the operand ignores.</summary>
  Ignore,

  /// <summary>Message types the operand considers.</summary>
  Consider,
}
