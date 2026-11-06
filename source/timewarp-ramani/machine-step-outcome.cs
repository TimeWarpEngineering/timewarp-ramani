#region Purpose
// What one run-to-completion step did with its occurrence: start, taken, ignored, refused or deferred.
#endregion
#region Design
// 060-005 accepts the example's Outcome field. Started is the initial compound transition run by
// Start (14.2.3.9.1 "Upon creation, a StateMachine will perform its initialization"). Taken means
// the dispatched signal fired a transition, external or internal (an internal transition can leave
// the configuration unchanged, so Outcome cannot be derived from the configuration).
// Deferred (060-007): the signal enabled no transition and an active state defers it. A released
// signal that is deferred again is not reported a second time (nothing changed).
// A step that throws has no outcome: it is not a completed step.
//
// Task 008 splits "no transition" in two, because they mean different things to a host:
// - Ignored: no row matched anywhere in the active configuration, nothing defers it and nothing
//   refuses it, so the occurrence is discarded (14.2.3.9.1). Possibly a bug: a forgotten pair. It
//   was named Discarded before task 008; the value (2) and the journal's wire name ("Discarded", JsonStringEnumMemberName) are
//   kept, so a journal written before the rename still reads back.
// - Refused: an explicit `.Refuse<T>(reason)` or `.RefuseOthers(...)` said no. A design decision; the
//   step carries the reason (MachineStep.Reason). UML has no refusal: the occurrence is still consumed
//   without a transition, so for the UML model a Refused step is a discard the author wrote down.
#endregion

using System.Text.Json.Serialization;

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
  /// The dispatched signal enabled no transition in any active state, no active state defers it and
  /// none refuses it, so it was discarded (UML 2.5.1 14.2.3.9.1). Possibly a forgotten (state, signal)
  /// pair; the generated machine raises its <c>SignalIgnored</c> event.
  /// </summary>
  [JsonStringEnumMemberName("Discarded")]
  Ignored,

  /// <summary>
  /// The dispatched signal enabled no transition and an active state defers it, so it is held in the
  /// deferred queue (UML 2.5.1 14.2.3.4.4 Deferred Events; 060-007).
  /// </summary>
  Deferred,

  /// <summary>
  /// The dispatched signal was refused by an explicit <c>Refuse&lt;TSignal&gt;</c> or <c>RefuseOthers</c>
  /// row; <see cref="MachineStep.Reason"/> holds the reason, and the generated machine raises its
  /// <c>SignalRefused</c> event.
  /// </summary>
  Refused,
}
