#region Purpose
// The operator of a combined fragment.
#endregion

#region Design
// Alt:
// Alternative operands. One operand whose guard holds is taken.
//
// Opt:
// An optional operand, taken when its guard holds.
//
// Break:
// An operand that replaces the rest of the enclosing operand when its guard holds.
// A surrounding loop continues with its next iteration.
//
// Critical:
// A critical region. Operands are not interleaved with events outside the fragment.
//
// Neg:
// An invalid trace. The operand describes what must not happen.
//
// Ref:
// A reference frame. The body is an InteractionUse.
#endregion

namespace TimeWarp.Ramani.Interactions.Uml;

public enum InteractionOperator
{
  Alt,

  Opt,

  Loop,

  Par,

  Break,

  Critical,

  Neg,

  Ref,

  Seq,

  Strict,

  Ignore,

  Consider,
}
