#region Purpose
// What one run-to-completion step did with its occurrence: start, taken, or discarded.
#endregion
#region Design
// 060-005 accepts the example's Outcome field. Started is the initial compound transition run by
// Start (14.2.3.9.1 "Upon creation, a StateMachine will perform its initialization"). Taken means
// the dispatched signal fired a transition, external or internal (an internal transition can leave
// the configuration unchanged, so Outcome cannot be derived from the configuration). Discarded
// means it enabled no transition and was not deferred (14.2.3.9.1: such an occurrence is discarded).
// A step that throws has no outcome: it is not a completed step.
// Deferred (060-007): the signal enabled no transition and an active state defers it. A released
// signal that is deferred again is not reported a second time (nothing changed).
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// What a completed run-to-completion step did.
/// </summary>
public enum MachineStepOutcome
{
  /// <summary>
  /// The initial transition ran (Start).
  /// </summary>
  Started,

  /// <summary>
  /// The dispatched signal fired a transition.
  /// </summary>
  Taken,

  /// <summary>
  /// The dispatched signal enabled no transition and was discarded.
  /// </summary>
  Discarded,

  /// <summary>
  /// The dispatched signal enabled no transition and an active state defers it, so it is held in the
  /// deferred queue (UML 2.5.1 14.2.3.4.4 Deferred Events; 060-007).
  /// </summary>
  Deferred,
}
