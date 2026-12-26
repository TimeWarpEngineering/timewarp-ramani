#region Purpose
// Nested fluent builder for one completion transition: `.OnCompletion().When(guard).GoTo(target).Done()`,
// with `.Else()`, `.GoToLocal(state)`, `.GoToHistory(state)` and `.Effect(behavior)`.
#endregion
#region Design
// UML 2.5.1 14.2.3.8.3: a completion transition "has an implicit trigger"; the completion event of
// its source state enables it. So this builder has no signal type: the guard is
// Func<TContext, bool> and the effect Action<TContext>. A guard that wanted a signal has nothing to
// read; that mistake is SM015 at compile time. "A completion Transition may also have a guard"
// (14.2.3.8.3 NOTE): `.When` and `.Else` follow the transition rules of 060-004 (mutually exclusive
// guards, an explicit Else, fail fast at run time when two hold).
//
// Targets: GoTo, GoToLocal, GoToHistory and ExitVia, with the same rules as TransitionBuilder. Rejected for
// this child: Internal (a completion event is generated once per entry, so an internal completion
// transition is an entry behavior written twice), and GoToChoice/GoToJunction (branch guards take
// the triggering signal, and a completion has none; a guarded completion row per branch says the
// same). A later child can add them with a completion-aware branch guard.
//
// Separate type, not TransitionBuilder<..., TSignal> over a marker signal: a marker type would let an
// author write `.On<CompletionMarker>()`, a completion transition with a trigger (SM015), and the
// guard would take a signal argument that carries nothing.
//
// GoTo:
// Sets the target state of an external completion transition.
//
// GoToLocal:
// Sets the target of a local completion transition: a state inside the source composite state (UML
// 2.5.1 14.2.3.8.1 local).
//
// GoToHistory:
// Targets the history pseudostate of a composite state (UML 2.5.1 14.2.3.7).
//
// ExitVia:
// Targets an exit point of this machine (UML 2.5.1 14.2.3.7 exitPoint): every active
// state is exited, the effect runs, and the containing submachine state continues with the
// transition bound to that exit point.
//
// When:
// Sets the guard. The completion transition fires only when it returns true; when no completion
// transition of the state is enabled the completion event is discarded (UML 2.5.1 14.2.3.8.3).
//
// Else:
// Sets the else guard: enabled only when no other completion transition of this state is enabled.
//
// Effect:
// Sets the effect behavior, which runs after the source state is exited and before the target is
// entered (UML 2.5.1 14.2.3.9.6).
//
// Done:
// Completes the completion transition and returns to the state builder.
#endregion

namespace TimeWarp.Ramani;

public sealed class CompletionTransitionBuilder<TState, TContext>
  where TState : struct, Enum
{
  private readonly StateBuilder<TState, TContext> ParentStateBuilder;
  private readonly TransitionDraft<TState> TransitionDraft;

  internal CompletionTransitionBuilder(StateBuilder<TState, TContext> parentStateBuilder)
  {
    TransitionDraft = new("The completion transition");
    ParentStateBuilder = parentStateBuilder;
  }

  public CompletionTransitionBuilder<TState, TContext> GoTo(TState target)
  {
    TransitionDraft.SetTarget(new TransitionTarget<TState>.External(target));
    return this;
  }

  public CompletionTransitionBuilder<TState, TContext> GoToLocal(TState target)
  {
    TransitionDraft.SetTarget(new TransitionTarget<TState>.Local(target));
    return this;
  }

  public CompletionTransitionBuilder<TState, TContext> GoToHistory(TState composite)
  {
    TransitionDraft.SetTarget(new TransitionTarget<TState>.History(composite));
    return this;
  }

  public CompletionTransitionBuilder<TState, TContext> ExitVia(string exitPoint)
  {
    ArgumentException.ThrowIfNullOrEmpty(exitPoint);
    TransitionDraft.SetTarget(new TransitionTarget<TState>.ExitPoint(exitPoint));
    return this;
  }

  public CompletionTransitionBuilder<TState, TContext> When(Func<TContext, bool> guard)
  {
    ArgumentNullException.ThrowIfNull(guard);
    TransitionDraft.SetGuard(guard);
    return this;
  }

  public CompletionTransitionBuilder<TState, TContext> Else()
  {
    TransitionDraft.SetGuard(null);
    return this;
  }

  public CompletionTransitionBuilder<TState, TContext> Effect(Action<TContext> behavior)
  {
    ArgumentNullException.ThrowIfNull(behavior);
    TransitionDraft.SetEffect(behavior);
    return this;
  }

  public StateBuilder<TState, TContext> Done()
  {
    if (TransitionDraft.TransitionTarget is null)
    {
      throw new InvalidOperationException
      (
        "The completion transition has no target. Call .GoTo(state), .GoToLocal(state), .GoToHistory(state) or .ExitVia(name) " +
        "(UML 2.5.1 14.2.3.8: a Transition terminates on a single target Vertex)."
      );
    }

    ParentStateBuilder.AddTransition(TransitionDraft.Complete());
    return ParentStateBuilder;
  }
}
