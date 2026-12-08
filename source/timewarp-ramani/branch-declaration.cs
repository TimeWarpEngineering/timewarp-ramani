#region Purpose
// One outgoing transition of a choice or junction, as declared by PseudostateBuilder.
#endregion
#region Design
// Guard is the author's Func<TContext, ISignal, bool>; it is null exactly when IsElse is true.
#endregion

namespace TimeWarp.Ramani;

internal sealed record BranchDeclaration<TState>(Delegate? GuardDelegate, bool IsElse, TState Target)
  where TState : struct, Enum;
