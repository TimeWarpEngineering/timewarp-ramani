#region Purpose
// One completed run-to-completion step, as reported to an IMachineStepObserver.
#endregion
#region Design
// Reported after the step's exit, effect and entry behaviors complete, with the configuration the
// step left (14.2.3.9.1: a step is complete when the machine is stable again). Signal is null for
// the Started step. Numbering is the observer's: a journal knows how many steps it already holds.
// 060-007: one step per dispatched signal. The completion transitions the step's configuration
// enables run inside the step, before it is reported, so a reported configuration never has a
// completion event pending (completion events are internal, not signals; they have dispatch
// priority, 14.2.3.8.3). Deferred is the deferred queue after the step, oldest first, reported before
// the step's release puts it back in the pool, so a journal row always holds every accepted request.
// Violations lists the invariant violations the step handled, in order (empty when none).
// Deferred, Violations and FiredTransitions each default to the shared empty array for their type.
// Record equality compares arrays by reference. Each observed step with fired rows owns its array.
// 060-008: the end of a doActivity is a step of its own, reported with the pump's record as Signal
// (DoActivityCompleted, outcome Taken; DoActivityFaulted, Taken when a fault transition fired). An end
// dropped as stale is not a step and is not reported.
// Task 008: Reason is the refusal reason of a Refused step, null for every other outcome, so the
// caller reads why a signal was refused from the step itself, not from a log.
//
// Deferred:
// Gets the deferred queue after the step, oldest first.
//
// Violations:
// Gets the invariant violations the step handled, in order.
//
// FiredTransitions:
// Rows in firing order within this machine, including initial rows. Empty without an observer.
// A submachine's own rows belong to its definition and are not included in the host's step.
//
// Reason:
// Gets the refusal reason of a MachineStepOutcome.Refused step; null for every other outcome.
#endregion

namespace TimeWarp.Ramani;

public sealed record MachineStep(ISignal? Signal, MachineStepOutcome MachineStepOutcome, MachineConfiguration MachineConfiguration)
{
  public IReadOnlyList<ISignal> Deferred { get; init; } = Array.Empty<ISignal>();

  public IReadOnlyList<InvariantViolated> Violations { get; init; } = Array.Empty<InvariantViolated>();

  public IReadOnlyList<FiredTransition> FiredTransitions { get; init; } = Array.Empty<FiredTransition>();

  public string? Reason { get; init; }
}
