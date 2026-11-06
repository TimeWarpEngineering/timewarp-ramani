#region Purpose
// The state builder verbs of 060-007: `.Defer<TSignal>()`, `.Invariant(condition, name)`,
// `.OnViolation()` and `.OnCompletion()`.
#endregion
#region Design
// Phase 4 (060-007): deferral, state invariants and completion transitions. Each decision names its
// UML 2.5.1 sub-clause and the rejected options; the task's Results repeat them.
//
// Deferral, `.Defer<TSignal>()` (14.2.3.4.4 "Deferred Events", 14.5.9 deferrableTrigger,
// 14.2.3.9.1). A state lists signal types it keeps instead of discarding. A signal of a listed type,
// or of a compatible subtype (14.2.3.9.2), is deferred when it enables no transition.
// - Which transitions override a deferral. The spec keeps a deferred event out of dispatch "as long
//   as that State remains active", with one override: a transition on that trigger "whose source is
//   the deferring State". Ramani applies the firing priorities of 14.2.3.9.4 to make that precise:
//   dispatch walks the active states innermost first, and at each state an enabled transition fires
//   before that state's deferral is consulted. So the deferring state's own transition overrides the
//   deferral (the spec's override option), a transition of a substate overrides a composite's
//   deferral (higher priority), and a container's transition never fires while an inner state defers
//   the signal. Rejected: "an enabled transition anywhere wins" (lets a container's transition take a
//   signal its substate holds, against the "not dispatched" wording) and "any active deferral wins"
//   (blocks the override option and higher-priority substates).
// - SM014 matches the override rule: a state that defers a type and also has an unguarded transition
//   (or an Else) on it, or on a supertype of it, never defers it; the deferral is dead. With only
//   guarded transitions the deferral is the fallback when every guard is false, which is legal.
// - Release. After every step that changes the active configuration, every deferred signal goes
//   back to the front of the event pool, in its original order (the pool is a deque), and is
//   dispatched again before any queued signal. One that is still deferred returns to the deferred
//   queue without a new step report. Re-dispatching all of them, instead of releasing only types no
//   active state defers, keeps fresh and held signals consistent: a held signal is never overtaken
//   by a newer one of the same type that a new substate takes.
// - Bound: MachineLimits.DeferredQueueCapacity; see machine-limits.cs.
// - Persistence: the deferred queue is part of the execution state, like history, so a restored
//   machine keeps every request it accepted. It travels beside the configuration (MachineStep and
//   MachineSnapshot Deferred), not inside MachineConfiguration, because it holds signal objects that
//   need the host's payload contract to store and rebuild; the journal adapter stores it in full.
//   The parent draft placed it inside MachineConfiguration; that record stays strings only.
//
// State invariants, `.Invariant(condition, name)` (14.2.3.4 "a situation ... during which some
// invariant condition holds", 14.5.9 stateInvariant). Several per state, checked in declaration
// order; UML has one Constraint per state, and Ramani's list is its conjunction with a name per part
// so a violation says which part failed. The condition is Func<TContext, bool>, pure (SM020, the
// SM013 rule). A three-valued fact is mapped by the condition: unknown returns false, so unknown
// never passes (example.md, ganda MergedOrAbandoned).
// - When checked (decision). (1) As a state is entered, before its entry behavior and before any
//   substate: the example's central requirement, because an entry behavior can be irreversible
//   (ReleaseClaim). The machine is not yet "in" the state, so the state's entry and exit behaviors
//   never run and the rest of the compound transition is not entered. (2) At the start of each step,
//   before the signal is dispatched, for every active state: facts a host reads can drift between
//   steps (a worktree removed under a parked state, ganda 423 and 441), and the next step must not
//   act on them. (3) At the end of each step for every active state, outermost first: the violation
//   found on entry is handled first, then the completion events the step queued (each followed by
//   this check), then the check once no completion is pending, so an entry that breaks a container's
//   invariant does not lose its own completion event (060-007 review M5). Rejected: only after entry
//   (too late, the claim is gone), only at step end (misses (1) and (2)).
// - Violation (decision): the machine raises the typed event InvariantViolated(state, invariant)
//   against the violated state, and `.OnViolation()` transitions handle it, guarded with When/Else
//   when the target depends on data (example B4). On entry only the state's own handlers apply;
//   while active, the state's handlers and then its containers' (14.2.3.9.4 priority). A handler
//   must leave the state (GoTo or GoToHistory). No handler enabled: MachineInvariantViolatedException,
//   typed, nothing rolled back. The step's violations are reported with the step (MachineStep
//   Violations) and journaled. Rejected: throw and roll back (claim release and branch delete
//   cannot be undone), report only (a violation would be silent; the example's report-only case, a
//   write after Collected, is an outside event the host raises as a signal), a free-standing
//   InvariantViolated signal sent through the pool (it would wait behind queued signals that then
//   run in a state whose invariant is false).
// - Worktree drift (decision, draft open point): the invariant owns it. A `worktree-on-disk`
//   invariant with a declared violation transition catches drift at the start of the next step,
//   before any behavior acts on the missing tree. An `Observed` reconcile signal remains the tool for
//   facts that change the state without breaking an invariant. Rejected: an `Observed` transition in
//   every state (the draft's `Any(...)`), which duplicates the invariant and is skipped by any step
//   that arrives before the host sends Observed.
//
// Completion transitions, `.OnCompletion()` (14.2.3.8.3, 14.2.3.6). A simple state with no
// doActivity completes on entry, after its entry behavior; a composite completes when its region
// enters a FinalState. Completion events are dispatched before any pending signal, released deferred
// signals included, and fire only completion transitions; with none enabled the event is discarded,
// never deferred. doActivity completion is 060-008. The parent draft's SM016 also flagged "a simple
// state with no Do"; the spec says such a state completes on entry, so SM016 flags only a composite
// whose region has no FinalState.
#endregion

namespace TimeWarp.Ramani;

public sealed partial class StateBuilder<TState, TContext>
  where TState : struct, Enum
{
  /// <summary>
  /// Starts declaring a completion transition: a transition with no trigger, enabled when this state
  /// completes (UML 2.5.1 14.2.3.8.3). A simple state completes on entry, after its entry behavior; a
  /// composite state completes when its region enters a final state.
  /// </summary>
  /// <returns>The nested completion transition builder.</returns>
  public CompletionTransitionBuilder<TState, TContext> OnCompletion()
  {
    OpenTransitions++;
    return new(this);
  }

  /// <summary>
  /// Starts declaring a transition taken when an invariant of this state (or, while it is active, of
  /// a state inside it) does not hold. It must leave the state with <c>GoTo</c> or <c>GoToHistory</c>.
  /// </summary>
  /// <returns>The nested transition builder; its guard and effect read the <see cref="InvariantViolated"/> event.</returns>
  public TransitionBuilder<TState, TContext, InvariantViolated> OnViolation()
  {
    ThrowIfSubmachineScope("a violation transition");
    OpenTransitions++;
    return new(this);
  }

  /// <summary>
  /// Defers <typeparamref name="TSignal"/> in this state: a signal of that type (or a subtype) that
  /// enables no transition is kept, not discarded, and dispatched again once the active configuration
  /// changes (UML 2.5.1 14.2.3.4.4 Deferred Events). A composite's deferral holds while it is active.
  /// </summary>
  /// <typeparam name="TSignal">The signal type to defer.</typeparam>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the type is already deferred here.</exception>
  public StateBuilder<TState, TContext> Defer<TSignal>()
    where TSignal : ISignal
  {
    ThrowIfSubmachineScope("a deferrable trigger");
    if (DeferredTypes.Contains(typeof(TSignal)))
    {
      throw new InvalidOperationException
      (
        $"State '{Id}' already defers {typeof(TSignal).Name}. A State lists each deferrable trigger once (UML 2.5.1 14.5.9 deferrableTrigger)."
      );
    }

    ThrowIfRefused(typeof(TSignal));
    DeferredTypes.Add(typeof(TSignal));
    return this;
  }

  /// <summary>
  /// Declares a state invariant: a condition that must hold while this state is active (UML 2.5.1
  /// 14.5.9 stateInvariant). It is checked as the state is entered (before its entry behavior), at the
  /// start of each step and at the end of each step. A violation raises <see cref="InvariantViolated"/>,
  /// handled by <see cref="OnViolation"/>; unhandled, it throws <see cref="MachineInvariantViolatedException"/>.
  /// </summary>
  /// <param name="condition">The condition. It must be pure; map an unknown fact to false.</param>
  /// <param name="name">The invariant's name, unique in this state.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the name is already used by an invariant of this state.</exception>
  public StateBuilder<TState, TContext> Invariant(Func<TContext, bool> condition, string name)
  {
    ArgumentNullException.ThrowIfNull(condition);
    ArgumentException.ThrowIfNullOrEmpty(name);
    ThrowIfSubmachineScope("a state invariant");
    foreach (InvariantDeclaration<TContext> existing in InvariantDeclarations)
    {
      if (existing.Name == name)
      {
        throw new InvalidOperationException
        (
          $"State '{Id}' already has an invariant named '{name}'. Invariant names are unique in a state, so a violation names one."
        );
      }
    }

    InvariantDeclarations.Add(new InvariantDeclaration<TContext>(name, condition));
    return this;
  }
}
