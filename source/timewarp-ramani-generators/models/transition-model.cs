#region Purpose
// Equatable model of one Transition from a State, triggered by a signal.
#endregion
#region Design
// One trigger (TriggerId points into MachineModel.Triggers). Location is the `.On<TSignal>()` call,
// where SM002 and SM003 are reported.
// Target forms:
//   TargetKind State    external transition; Target is the state name.
//   IsInternal          internal transition (14.2.3.8.1); Target is the source state name and no
//                       exit or entry runs.
//   TargetKind Choice/Junction  first segment of a compound transition; Target is the pseudostate
//                       name (see PseudostateModel).
//   TargetKind History a transition into the history pseudostate of the composite state
//                       named by Target (`.GoToHistory(state)`).
//   TargetKind ExitPoint a transition of a submachine to its exit point named by Target
//                       (`.ExitVia(name)`): every active state is exited and the containing state continues.
//   IsViaExit a `.ViaExit(name, ...)` binding of a submachine state: no trigger,
//                       context-only guard and effect, TriggerId -2 - k (k distinct per exit point).
//   IsLocal a local transition (`.GoToLocal(state)`, 14.2.3.8.1): Target is a
//                       state inside the composite Source, and Source is not exited.
// Guard is the `.When(...)` guard (null when unguarded); IsElse marks `.Else()`. Never both.
// 060-007:
//   IsCompletion        a completion transition (`.OnCompletion()`, 14.2.3.8.3): no trigger, so
//                       TriggerId is -1; its guard takes the context only and its effect too.
//   IsViolation         a violation transition (`.OnViolation()`): its trigger is InvariantViolated,
//                       raised by the machine itself, so it is kept out of the signal dispatch.
// 060-008:
//   IsFault             a fault transition (`.OnFault<TException>()`): its trigger is DoActivityFaulted,
//                       raised by the pump when a doActivity throws, so it is kept out of the signal
//                       dispatch like a violation transition. FaultType is the fully qualified
//                       exception type and FaultDepth its distance from System.Exception; two types
//                       that both match one exception are on one inheritance chain, so the deeper one
//                       is the more specific and is tried first.
//
// SourceOrdinal:
// Declaration order at this state, before dispatch groups rows by trigger.
//
// ViaExitPoint:
// The exit point whose ConnectionPointReference this `.ViaExit(name,...)` row leaves from.
// TriggerId is negative and distinct per (source, exit point), so each binding group is its own group.
//
// IsSignalRow:
// A row of the signal dispatch switch: not a completion, violation, fault or exit point transition.
#endregion

namespace TimeWarp.Ramani.Generators;

internal enum TransitionTargetKind
{
  State,
  Choice,
  Junction,
  History,
  ExitPoint,
}

internal sealed record TransitionModel
(
  string Source,
  string Target,
  TransitionTargetKind TransitionTargetKind,
  bool IsInternal,
  int TriggerId,
  ActivityModel? GuardActivityModel,
  bool IsElse,
  ActivityModel? EffectActivityModel,
  LocationInfo LocationInfo
)
{
  public int SourceOrdinal { get; init; }

  public bool IsLocal { get; init; }

  public bool IsCompletion { get; init; }

  public bool IsViolation { get; init; }

  public string? FaultType { get; init; }

  public int FaultDepth { get; init; }

  public bool IsFault => FaultType is not null;

  public string? ViaExitPoint { get; init; }

  public bool IsViaExit => ViaExitPoint is not null;

  public bool IsSignalRow => !IsCompletion && !IsViolation && !IsFault && !IsViaExit;

  public bool IsUnguarded => GuardActivityModel is null && !IsElse || GuardActivityModel is { IsConstantTrue: true };
}
