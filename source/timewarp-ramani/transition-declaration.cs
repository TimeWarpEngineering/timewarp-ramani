#region Purpose
// A transition ready for the state machine builder to resolve.
#endregion
#region Design
// SignalType is null for completions and exit bindings. ViaExitName identifies the source of
// an exit binding. A fault handler uses DoActivityFaulted and filters on FaultType.
// IsElse and GuardDelegate are mutually exclusive.
#endregion

namespace TimeWarp.Ramani;

internal sealed record TransitionDeclaration<TState>
(
  Type? SignalType,
  TransitionTarget<TState> TransitionTarget,
  Delegate? EffectDelegate,
  Delegate? GuardDelegate,
  bool IsElse
)
  where TState : struct, Enum
{
  public Type? FaultType { get; init; }

  public string? ViaExitName { get; init; }

  public bool IsCompletion => SignalType is null && ViaExitName is null;

  public string TriggerName =>
    ViaExitName is string exit ? $"exit point '{exit}'" : FaultType is Type faultType ? $"fault {faultType.Name}" : SignalType?.Name ?? "completion";
}
