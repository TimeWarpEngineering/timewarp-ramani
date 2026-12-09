#region Purpose
// Built output of PseudostateBuilder, handed to StateMachineBuilder by Done().
#endregion
#region Design
// A choice or junction (Kind) with its name and outgoing branches in declaration order. Each branch
// is a guard (Func<TContext, ISignal, bool>, null for else) and a target state.
#endregion

namespace TimeWarp.Ramani;

internal sealed record PseudostateDeclaration<TState>(string Name, PseudostateKind PseudostateKind, IReadOnlyList<BranchDeclaration<TState>> Branches)
  where TState : struct, Enum;
