#region Purpose
// Run-time limits every generated machine shares.
#endregion
#region Design
// 060-007. DeferredQueueCapacity bounds the deferred queue. Decision: bounded, fail fast. A deferred
// signal is an accepted request (ganda's gc request held while the PR is open), so dropping one
// silently is wrong, and an unbounded queue hides a model that defers a signal in every state it can
// reach (it grows on every retry and every journal row carries it). When the queue is full the step
// that would defer one more signal throws before any behavior runs; the configuration is unchanged.
// The generated Step asks, before its start-of-step invariant check, whether the current
// configuration would defer the signal (guards only, no behavior), so a violation transition does not
// run before the refusal either (060-007 review M3). The one case left: a start-of-step violation
// transition moves the machine into a state that defers the signal, which the configuration before
// it did not; that deferral is refused when it is reached, after the violation transition.
// 64 is far above any example (the ganda machines hold one request at a time). Rejected: unbounded
// (unbounded journal rows), dropping the oldest or newest (silent loss), a per-machine builder
// setting (no example needs a different value; a later child can add one).
// CompletionStepLimit bounds the completion transitions one dispatched signal may fire. A cycle of
// completion transitions with no external event (A completes to B, B completes to A) never reaches
// a stable configuration (14.2.3.9.1); the step throws instead of hanging the host.
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// Limits shared by every generated machine.
/// </summary>
public static class MachineLimits
{
  /// <summary>
  /// The most signals a machine holds deferred at once. Deferring one more throws.
  /// </summary>
  public const int DeferredQueueCapacity = 64;

  /// <summary>
  /// The most completion transitions one dispatched signal may fire before the step throws.
  /// </summary>
  public const int CompletionStepLimit = 1000;
}
