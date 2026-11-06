#region Purpose
// The state builder verbs of 060-008: `.Do(...)`, `.Do<TResult>(...)`, `.OnFault<TException>()`
// and `.OnFault()`.
#endregion
#region Design
// Phase 4 (060-008): the doActivity and the event pump. Decisions with their sub-clauses; the task's
// Results repeat them.
//
// Which behaviors may be async (decision): only the doActivity. Entry, exit and effect behaviors,
// guards and invariants stay synchronous. 14.2.3.4.3 runs entry and exit to completion as part of
// the step, and 14.2.3.9.1 completes a step only when every behavior of its compound transition has
// completed; an awaited entry would hold the pump for as long as it awaits, so a stop or a liveness
// signal would wait behind it, which is the case the doActivity exists for ("executes concurrently
// with the State", 14.2.3.4.3). Long work belongs in `.Do`, which the pump never waits for. Rejected:
// Task-returning entry, exit and effect behaviors (each step would be awaited, Send would become
// async for every machine, and a slow entry would stall the pump), and a choice per behavior (two
// run-to-completion rules in one machine).
//
// `.Do(activity)` and `.Do<TResult>(activity, result)` (14.2.3.4.3, Figure 14.1 doActivity 0..1).
// - Start: after the entry behavior, in Enter_X, on the thread pool, with a CancellationToken from a
//   CancellationTokenSource linked to the machine's HostCancellation. Each start allocates a new
//   activation id. In a composite the activity starts before the substates are entered.
// - Abort: Exit_X cancels the token and clears the activation id before the exit behavior runs
//   (14.2.3.4.6 "aborted before the exit Behavior"); the pump does not wait for the activity to
//   unwind. Cancellation callbacks run off the pump (CancelAsync), so an abort that takes seconds
//   does not hold a step. An internal transition does not exit, so the activity keeps running; an
//   external self-transition exits and enters again, so it aborts and restarts with a new id.
// - Completion: the activity's end is posted to the pump (MachineMailbox), never handled on its own
//   thread. On the pump, an end whose activation id is not current is dropped and counted
//   (DroppedActivityEnds). Otherwise the result behavior applies the result to the context (it runs
//   on the pump, so the activity itself never writes the context), then the state's completion event
//   is generated (14.2.3.8.3): a simple state with a doActivity completes when the activity
//   completes, not on entry; a composite completes once its region is in a FinalState and its
//   activity has completed. Completion transitions keep their context-only guard: UML's completion
//   event carries no data, and the result is in the context before any guard reads it. Rejected:
//   completion guards that take the result (`(ctx, o) => o is Done` in example.md's sketch), which
//   would give completion transitions a typed trigger (SM015) and a second guard shape.
// - The activity receives the context so it can read its inputs; it must not write the context,
//   because it runs beside the pump. Its result reaches the context through the result behavior.
// - Restore: a restored state with a doActivity starts it again with a new activation id. The
//   activity is execution, not configuration; a restored state whose activity never runs would never
//   complete. No entry behavior runs (14.2.3.4.5).
//
// Fault policy, `.OnFault<TException>()` and `.OnFault()` (decision; UML 2.5.1 says nothing about a
// doActivity that raises, so the 060-007 violation policy decides it). A Do that throws posts
// DoActivityFaulted; the pump dispatches it against the owning state, then its containers
// (14.2.3.9.4 priority). Among one state's rows the most specific exception type that matches is
// tried first; a false guard falls through to the next less specific type, like `catch when`. With
// no row enabled the step throws the typed MachineDoActivityFaultedException and nothing rolls back;
// the pump stops and the host sees it on the machine's Completion task. `.Else()` is refused on a
// fault row (the fallback is a less specific type). Cancellation is not a fault: an
// OperationCanceledException thrown after the activation's own token was cancelled (by exit or by
// the host token) posts nothing, so a stop is never reported as a failure (example.md, the ganda
// wrapper bug). Rejected: fail the machine on any throw (no recovery path such as "max turns ->
// Failed"), swallow the exception (silent), and a completion with the exception as its result (a
// completion transition could fire on a failed activity).
#endregion

namespace TimeWarp.Ramani;

public sealed partial class StateBuilder<TState, TContext>
  where TState : struct, Enum
{
  /// <summary>
  /// Sets the doActivity: work that starts after the entry behavior, runs concurrently with the state on
  /// the thread pool, and is cancelled before the exit behavior (UML 2.5.1 14.2.3.4.3). When it completes,
  /// the state's completion event is generated; when it throws, <see cref="OnFault{TException}"/> rows handle it.
  /// </summary>
  /// <param name="activity">The activity. It may read the context but must not write it.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when a doActivity is already set.</exception>
  public StateBuilder<TState, TContext> Do(Func<TContext, CancellationToken, Task> activity)
  {
    ArgumentNullException.ThrowIfNull(activity);
    ThrowIfSubmachineScope("a doActivity");
    SetDoActivity(new DoActivityDeclaration(activity, ResultType: null, Result: null));
    return this;
  }

  /// <summary>
  /// Sets a doActivity that returns a result. On completion <paramref name="result"/> applies the result
  /// to the context, on the machine's pump, before the state's completion event is dispatched.
  /// </summary>
  /// <typeparam name="TResult">The activity's result type.</typeparam>
  /// <param name="activity">The activity. It may read the context but must not write it.</param>
  /// <param name="result">Applies the result to the context; completion guards then read it from there.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when a doActivity is already set.</exception>
  public StateBuilder<TState, TContext> Do<TResult>(Func<TContext, CancellationToken, Task<TResult>> activity, Action<TContext, TResult> result)
  {
    ArgumentNullException.ThrowIfNull(activity);
    ArgumentNullException.ThrowIfNull(result);
    ThrowIfSubmachineScope("a doActivity");
    SetDoActivity(new DoActivityDeclaration(activity, typeof(TResult), result));
    return this;
  }

  /// <summary>
  /// Starts declaring a transition taken when this state's doActivity (or, for a composite, a doActivity
  /// of a state inside it) throws <typeparamref name="TException"/>. Of one state's fault rows the most
  /// specific matching type is tried first.
  /// </summary>
  /// <typeparam name="TException">The exception type handled.</typeparam>
  /// <returns>The nested transition builder; its guard and effect read the <see cref="DoActivityFaulted"/> event.</returns>
  public TransitionBuilder<TState, TContext, DoActivityFaulted> OnFault<TException>()
    where TException : Exception
  {
    ThrowIfSubmachineScope("a fault transition");
    OpenTransitions++;
    return new(this, typeof(TException));
  }

  /// <summary>
  /// Starts declaring a transition taken when a doActivity throws any exception: <c>OnFault&lt;Exception&gt;()</c>.
  /// </summary>
  /// <returns>The nested transition builder.</returns>
  public TransitionBuilder<TState, TContext, DoActivityFaulted> OnFault() => OnFault<Exception>();

  private void SetDoActivity(DoActivityDeclaration declaration)
  {
    if (DoActivityDeclaration is not null)
    {
      throw new InvalidOperationException
      (
        $"State '{Id}' already has a doActivity. A State has at most one (UML 2.5.1 14.2.2, Figure 14.1 doActivity 0..1)."
      );
    }

    DoActivityDeclaration = declaration;
  }
}
