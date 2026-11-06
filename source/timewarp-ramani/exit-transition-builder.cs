#region Purpose
// Builder for one transition bound to a submachine's exit point:
// `.ViaExit("done", x => x.When(ctx => ctx.HasNext).GoTo(S.Walking).Effect(Actions.Merge))`.
#endregion
#region Design
// 060-009. The transition leaves the submachine state's exit ConnectionPointReference (UML 2.5.1
// 14.2.3.5): it is taken when the submachine reaches that exit point, after the submachine's states and
// then the submachine state are exited. It has no trigger, so, like a completion transition, its guard
// and effect read the context only. Several bindings of one exit point form one group: their guards
// must be mutually exclusive, with `.Else()` for the fallback (the 060-004 rule, SM003 at compile time,
// fail fast at run time). If no binding of the reached exit point is enabled the step throws: the
// compound transition has nowhere to go.
// The lambda completes the transition when it returns, like `.State(id, s => ...)`, so there is no
// Done. Targets: a state (GoTo) or a composite's history (GoToHistory). Rejected: the sketch's
// `.GoTo(a).When(g).Else(b)` (two targets on one transition; write two ViaExit bindings instead).
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// Declares one transition leaving a submachine state through an exit point of its submachine.
/// </summary>
/// <typeparam name="TState">The enum whose members are the state ids.</typeparam>
/// <typeparam name="TContext">The type passed to the machine's behaviors.</typeparam>
public sealed class ExitTransitionBuilder<TState, TContext>
  where TState : struct, Enum
{
  private readonly string ExitPoint;
  private TState? Target;
  private bool IsHistory;
  private Action<TContext>? EffectBehavior;
  private Func<TContext, bool>? GuardCondition;
  private bool IsElse;

  internal ExitTransitionBuilder(string exitPoint)
  {
    ExitPoint = exitPoint;
  }

  /// <summary>
  /// Sets the target state.
  /// </summary>
  /// <param name="target">The target state.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when a target is already set.</exception>
  public ExitTransitionBuilder<TState, TContext> GoTo(TState target)
  {
    ThrowIfTargetSet();
    Target = target;
    return this;
  }

  /// <summary>
  /// Targets the history pseudostate of a composite state (UML 2.5.1 14.2.3.7).
  /// </summary>
  /// <param name="composite">The composite state whose region declares <c>.History(...)</c>.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when a target is already set.</exception>
  public ExitTransitionBuilder<TState, TContext> GoToHistory(TState composite)
  {
    ThrowIfTargetSet();
    Target = composite;
    IsHistory = true;
    return this;
  }

  /// <summary>
  /// Sets the guard. Of the bindings of one exit point, exactly one must be enabled when the submachine
  /// leaves through it.
  /// </summary>
  /// <param name="guard">The guard. It receives the context; leaving through an exit point carries no data.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when a guard or else is already set.</exception>
  public ExitTransitionBuilder<TState, TContext> When(Func<TContext, bool> guard)
  {
    ArgumentNullException.ThrowIfNull(guard);
    ThrowIfGuardSet();
    GuardCondition = guard;
    return this;
  }

  /// <summary>
  /// Sets the else guard: enabled only when no other binding of this exit point is enabled.
  /// </summary>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when a guard or else is already set.</exception>
  public ExitTransitionBuilder<TState, TContext> Else()
  {
    ThrowIfGuardSet();
    IsElse = true;
    return this;
  }

  /// <summary>
  /// Sets the effect behavior, which runs after the submachine and the submachine state are exited and
  /// before the target is entered (UML 2.5.1 14.2.3.9.6).
  /// </summary>
  /// <param name="behavior">The effect behavior. It receives the context.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when an effect is already set.</exception>
  public ExitTransitionBuilder<TState, TContext> Effect(Action<TContext> behavior)
  {
    ArgumentNullException.ThrowIfNull(behavior);
    if (EffectBehavior is not null)
    {
      throw new InvalidOperationException
      (
        $"The transition from exit point '{ExitPoint}' already has an effect. A Transition has at most one (UML 2.5.1 14.2.2, Figure 14.1 effect 0..1)."
      );
    }

    EffectBehavior = behavior;
    return this;
  }

  internal TransitionDeclaration<TState> Complete()
  {
    if (Target is null)
    {
      throw new InvalidOperationException
      (
        $"The transition from exit point '{ExitPoint}' has no target. Call .GoTo(state) or .GoToHistory(state) " +
        "(UML 2.5.1 14.2.3.8: a Transition terminates on a single target Vertex)."
      );
    }

    return new TransitionDeclaration<TState>(SignalType: null, Target, IsInternal: false, PseudostateName: null, PseudostateKind: null, EffectBehavior, GuardCondition, IsElse)
    {
      IsHistory = IsHistory,
      ViaExitName = ExitPoint,
    };
  }

  private void ThrowIfTargetSet()
  {
    if (Target is not null)
    {
      throw new InvalidOperationException
      (
        $"The transition from exit point '{ExitPoint}' already targets '{Target}'. A Transition has a single target Vertex (UML 2.5.1 14.2.3.8)."
      );
    }
  }

  private void ThrowIfGuardSet()
  {
    if (GuardCondition is not null || IsElse)
    {
      throw new InvalidOperationException
      (
        $"The transition from exit point '{ExitPoint}' already has a guard. A Transition has at most one (UML 2.5.1 14.2.2, Figure 14.1 guard 0..1)."
      );
    }
  }
}
