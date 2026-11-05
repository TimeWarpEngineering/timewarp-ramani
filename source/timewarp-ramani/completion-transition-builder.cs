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
// Targets: GoTo, GoToLocal and GoToHistory, with the same rules as TransitionBuilder. Rejected for
// this child: Internal (a completion event is generated once per entry, so an internal completion
// transition is an entry behavior written twice), and GoToChoice/GoToJunction (branch guards take
// the triggering signal, and a completion has none; a guarded completion row per branch says the
// same). A later child can add them with a completion-aware branch guard.
//
// Separate type, not TransitionBuilder<..., TSignal> over a marker signal: a marker type would let an
// author write `.On<CompletionMarker>()`, a completion transition with a trigger (SM015), and the
// guard would take a signal argument that carries nothing.
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// Declares one completion transition of a state: a transition with no trigger, enabled when the
/// state completes (UML 2.5.1 14.2.3.8.3). <see cref="Done"/> returns to the state builder.
/// </summary>
/// <typeparam name="TState">The enum whose members are the state ids.</typeparam>
/// <typeparam name="TContext">The type passed to the machine's behaviors.</typeparam>
public sealed class CompletionTransitionBuilder<TState, TContext> : INestedBuilder<StateBuilder<TState, TContext>>
  where TState : struct, Enum
{
  private readonly StateBuilder<TState, TContext> Parent;
  private TState? Target;
  private bool IsLocal;
  private bool IsHistory;
  private string? ExitPointName;
  private Action<TContext>? EffectBehavior;
  private Func<TContext, bool>? GuardCondition;
  private bool IsElse;

  internal CompletionTransitionBuilder(StateBuilder<TState, TContext> parent)
  {
    Parent = parent;
  }

  /// <summary>
  /// Sets the target state of an external completion transition.
  /// </summary>
  /// <param name="target">The target state.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when a target is already set.</exception>
  public CompletionTransitionBuilder<TState, TContext> GoTo(TState target)
  {
    ThrowIfTargetSet();
    Target = target;
    return this;
  }

  /// <summary>
  /// Sets the target of a local completion transition: a state inside the source composite state
  /// (UML 2.5.1 14.2.3.8.1 local).
  /// </summary>
  /// <param name="target">A state inside the source state.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when a target is already set.</exception>
  public CompletionTransitionBuilder<TState, TContext> GoToLocal(TState target)
  {
    ThrowIfTargetSet();
    Target = target;
    IsLocal = true;
    return this;
  }

  /// <summary>
  /// Targets the history pseudostate of a composite state (UML 2.5.1 14.2.3.7).
  /// </summary>
  /// <param name="composite">The composite state whose region declares <c>.History(...)</c>.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when a target is already set.</exception>
  public CompletionTransitionBuilder<TState, TContext> GoToHistory(TState composite)
  {
    ThrowIfTargetSet();
    Target = composite;
    IsHistory = true;
    return this;
  }

  /// <summary>
  /// Targets an exit point of this machine (UML 2.5.1 14.2.3.7 exitPoint, 060-009): every active state
  /// is exited, the effect runs, and the containing submachine state continues with the transition bound
  /// to that exit point.
  /// </summary>
  /// <param name="exitPoint">The exit point name, declared with <see cref="StateMachineBuilder{TState, TContext}.ExitPoint"/>.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when a target is already set.</exception>
  public CompletionTransitionBuilder<TState, TContext> ExitVia(string exitPoint)
  {
    ArgumentException.ThrowIfNullOrEmpty(exitPoint);
    ThrowIfTargetSet();
    ExitPointName = exitPoint;
    return this;
  }

  /// <summary>
  /// Sets the guard. The completion transition fires only when it returns true; when no completion
  /// transition of the state is enabled the completion event is discarded (UML 2.5.1 14.2.3.8.3).
  /// </summary>
  /// <param name="guard">The guard. It receives the context; a completion event carries no data.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when a guard or else is already set.</exception>
  public CompletionTransitionBuilder<TState, TContext> When(Func<TContext, bool> guard)
  {
    ArgumentNullException.ThrowIfNull(guard);
    ThrowIfGuardSet();
    GuardCondition = guard;
    return this;
  }

  /// <summary>
  /// Sets the else guard: enabled only when no other completion transition of this state is enabled.
  /// </summary>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when a guard or else is already set.</exception>
  public CompletionTransitionBuilder<TState, TContext> Else()
  {
    ThrowIfGuardSet();
    IsElse = true;
    return this;
  }

  /// <summary>
  /// Sets the effect behavior, which runs after the source state is exited and before the target is
  /// entered (UML 2.5.1 14.2.3.9.6).
  /// </summary>
  /// <param name="behavior">The effect behavior. It receives the context.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when an effect is already set.</exception>
  public CompletionTransitionBuilder<TState, TContext> Effect(Action<TContext> behavior)
  {
    ArgumentNullException.ThrowIfNull(behavior);
    if (EffectBehavior is not null)
    {
      throw new InvalidOperationException
      (
        "The completion transition already has an effect. A Transition has at most one (UML 2.5.1 14.2.2, Figure 14.1 effect 0..1)."
      );
    }

    EffectBehavior = behavior;
    return this;
  }

  /// <summary>
  /// Completes the completion transition and returns to the state builder.
  /// </summary>
  /// <returns>The state builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when no target is set.</exception>
  public StateBuilder<TState, TContext> Done()
  {
    if (Target is null && ExitPointName is null)
    {
      throw new InvalidOperationException
      (
        "The completion transition has no target. Call .GoTo(state), .GoToLocal(state), .GoToHistory(state) or .ExitVia(name) " +
        "(UML 2.5.1 14.2.3.8: a Transition terminates on a single target Vertex)."
      );
    }

    Parent.AddTransition
    (
      new TransitionDeclaration<TState>(SignalType: null, Target, IsInternal: false, PseudostateName: null, PseudostateKind: null, EffectBehavior, GuardCondition, IsElse)
      {
        IsLocal = IsLocal,
        IsHistory = IsHistory,
        ExitPointName = ExitPointName,
      }
    );
    return Parent;
  }

  private void ThrowIfTargetSet()
  {
    if (Target is not null || ExitPointName is not null)
    {
      throw new InvalidOperationException
      (
        $"The completion transition already targets '{(object?)Target ?? ExitPointName}'. A Transition has a single target Vertex (UML 2.5.1 14.2.3.8)."
      );
    }
  }

  private void ThrowIfGuardSet()
  {
    if (GuardCondition is not null || IsElse)
    {
      throw new InvalidOperationException
      (
        "The completion transition already has a guard. A Transition has at most one (UML 2.5.1 14.2.2, Figure 14.1 guard 0..1)."
      );
    }
  }
}
