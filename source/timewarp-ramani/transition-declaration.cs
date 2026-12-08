#region Purpose
// Built output of TransitionBuilder, handed to StateBuilder by Done().
#endregion
#region Design
// One signal trigger and exactly one target form:
// - Target: an external transition to a state (`.GoTo(state)`), or with IsLocal a local one
//   (`.GoToLocal(state)`);
// - IsInternal: an internal transition (`.Internal()`), whose target is its own source state;
// - PseudostateName with PseudostateKind: the first segment of a compound transition into a
//   choice or junction (`.GoToChoice(name)`, `.GoToJunction(name)`);
// - IsHistory with Target: a transition into the history pseudostate of the composite state Target
//   (`.GoToHistory(state)`).
// Effect is optional. Guard is the optional Func<TContext, TSignal, bool>; IsElse marks the
// else guard. Guard and IsElse are never both set (the builder refuses it).
// 060-007: SignalType is null for a completion transition (`.OnCompletion()`, 14.2.3.8.3: no
// trigger); its Guard is Func<TContext, bool> and its Effect Action<TContext>. A violation handler
// (`.OnViolation()`) is an ordinary declaration whose SignalType is InvariantViolated.
// 060-008: a fault handler (`.OnFault<TException>()`) is a declaration whose SignalType is
// DoActivityFaulted and whose FaultType is TException (System.Exception for `.OnFault()`).
//
// ExitPointName:
// The exit point a transition of a submachine ends on (`.ExitVia(name)`); Target is null.
//
// ViaExitName:
// The exit point whose ConnectionPointReference a `.ViaExit(name,...)` binding leaves from.
#endregion

namespace TimeWarp.Ramani;

internal sealed record TransitionDeclaration<TState>
(
  Type? SignalType,
  TState? Target,
  bool IsInternal,
  string? PseudostateName,
  PseudostateKind? PseudostateKind,
  Delegate? EffectDelegate,
  Delegate? GuardDelegate,
  bool IsElse
)
  where TState : struct, Enum
{
  public bool IsLocal { get; init; }

  public bool IsHistory { get; init; }

  public Type? FaultType { get; init; }

  public string? ExitPointName { get; init; }

  public string? ViaExitName { get; init; }

  public bool IsCompletion => SignalType is null && ViaExitName is null;

  public string TriggerName =>
    ViaExitName is string exit ? $"exit point '{exit}'" : FaultType is Type faultType ? $"fault {faultType.Name}" : SignalType?.Name ?? "completion";
}
