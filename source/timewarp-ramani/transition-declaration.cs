#region Purpose
// Built output of TransitionBuilder, handed to StateBuilder by Done().
#endregion
#region Design
// One signal trigger and exactly one target form (060-004, 060-006):
// - Target: an external transition to a state (`.GoTo(state)`), or with IsLocal a local one
//   (`.GoToLocal(state)`, 060-006);
// - IsInternal: an internal transition (`.Internal()`), whose target is its own source state;
// - PseudostateName with PseudostateKind: the first segment of a compound transition into a
//   choice or junction (`.GoToChoice(name)`, `.GoToJunction(name)`);
// - IsHistory with Target: a transition into the history pseudostate of the composite state Target
//   (`.GoToHistory(state)`, 060-006).
// Effect is optional (060-002). Guard is the optional Func<TContext, TSignal, bool>; IsElse marks the
// else guard (060-004). Guard and IsElse are never both set (the builder refuses it).
// 060-007: SignalType is null for a completion transition (`.OnCompletion()`, 14.2.3.8.3: no
// trigger); its Guard is Func<TContext, bool> and its Effect Action<TContext>. A violation handler
// (`.OnViolation()`) is an ordinary declaration whose SignalType is InvariantViolated.
// 060-008: a fault handler (`.OnFault<TException>()`) is a declaration whose SignalType is
// DoActivityFaulted and whose FaultType is TException (System.Exception for `.OnFault()`).
#endregion

namespace TimeWarp.Ramani;

internal sealed record TransitionDeclaration<TState>
(
  Type? SignalType,
  TState? Target,
  bool IsInternal,
  string? PseudostateName,
  PseudostateKind? PseudostateKind,
  Delegate? Effect,
  Delegate? Guard,
  bool IsElse
)
  where TState : struct, Enum
{
  public bool IsLocal { get; init; }

  public bool IsHistory { get; init; }

  public Type? FaultType { get; init; }

  // 060-009: the exit point a transition of a submachine ends on (`.ExitVia(name)`); Target is null.
  public string? ExitPointName { get; init; }

  // 060-009: the exit point whose ConnectionPointReference a `.ViaExit(name, ...)` binding leaves from.
  public string? ViaExitName { get; init; }

  public bool IsCompletion => SignalType is null && ViaExitName is null;

  public string TriggerName =>
    ViaExitName is string exit ? $"exit point '{exit}'" : FaultType is Type fault ? $"fault {fault.Name}" : SignalType?.Name ?? "completion";
}
