#region Purpose
// Nested fluent builder for one Transition:
// `.On<TSignal>().When(guard).GoTo(target).Effect(behavior).Done()`, or `.Internal()`, `.Else()`,
// `.GoToChoice(name)`, `.GoToJunction(name)` in place of the guard or the target, and
// `.GoToLocal(state)`, `.GoToHistory(state)` in place of the target.
#endregion
#region Design
// Every method returns
// this builder, so `.When(...)` may come before or after the target and `.Effect(...)` after it, as
// the parent draft writes them. Done hands a TransitionDeclaration to the state builder.
//
// Target (14.2.3.8, Figure 14.1 target 1): exactly one of GoTo, GoToLocal, GoToHistory, Internal,
// GoToChoice and GoToJunction. Done without one, or a second one, throws.
// - GoTo: kind external. With composite states it exits every active state up to the least
//   common ancestor of source and target, so a transition from a composite to its own substate exits
//   and re-enters the composite (14.2.3.8.1 external).
// - GoToLocal: kind local. The source must be a composite State and the target a state
//   inside it (14.5.11.8 state_is_local); the source is not exited or re-entered, only its active
//   substates are (14.2.3.8.1 local). Rejected: a `.Local()` modifier after GoTo, which would let a
//   chain say GoTo(...).Local() and Local().GoTo(...) for one thing; a separate target verb keeps
//   "one target call" as the only rule, like GoToChoice.
// - GoToHistory: the target is the history pseudostate of the named composite state,
//   declared with `.History(kind, @default)` on it (14.2.3.7). Rejected: the example sketch's
//   `.GoTo(state, history: true)`, a Boolean flag the generator would have to read as a constant
//   and that reads as "go to the state" first; GoToHistory names the target vertex, as GoToChoice
//   does for a choice.
// - Internal: kind internal, target = source state, no exit or entry behavior
//   (14.2.3.8.1, 14.5.11.8 state_is_internal). Example: a re-run that changes nothing.
// - GoToChoice / GoToJunction: the transition is the first segment of a compound
//   transition through that pseudostate (14.2.3.7). The name must be declared with `.Choice(name)`
//   or `.Junction(name)` on the machine builder; Build checks it.
//
// Guard (060-004, Figure 14.1 guard 0..1): `.When(Func<TContext, TSignal, bool>)`.
// Decision, guard signature: `(TContext context, TSignal signal) => bool`, the signature the parent
// draft proposed. The guard reads the bound context object and the typed triggering signal.
// Rejected: `Func<TContext, bool>` (a guard could not read the signal's facts, where ganda's
// impure facts belong, see StateMachineBuilder Design), and `Func<..., string?>` returning a
// refusal reason (example.md question 6): UML guards are Boolean (14.2.3.8), and the reason is
// the business of the refusal transition's effect, which sees the same context and signal.
// `.Else()` is the else guard (14.2.3.7): it holds when no sibling transition of the same state on
// the same trigger is enabled. When and Else are mutually exclusive, and each is 0..1.
//
// Effect is the 0..1 effect Behavior (Figure 14.1). It is Action<TContext, TSignal> so the
// behavior can read the triggering signal's data (14.2.3.1 leaves the access method open; a typed
// parameter is the AOT-safe choice). A second Effect throws, like a second Entry or Exit.
//
// 060-007: `.OnViolation()` on a state returns this builder with TSignal = InvariantViolated. Such
// a transition must leave the violated state (GoTo or GoToHistory): when the invariant fails on
// entry, the state was never entered, so an internal, local or pseudostate target has no meaning;
// Done throws for them (SM023 at compile time). Neither violation nor fault rows can exit via a point.
//
// 060-008: `.OnFault<TException>()` returns this builder with TSignal = DoActivityFaulted and the
// exception type kept as FaultType. The type is a filter in front of the guard; rows of one state are
// tried most specific type first (see StateBuilder Design). `.Else()` is refused on a fault row: the
// fallback is a less specific OnFault, so "else" has one meaning per state.
//
// GoTo:
// Sets the target state of an external transition.
//
// GoToLocal:
// Sets the target of a local transition: a state inside the source composite state. The source is
// not exited; only its active substates are (UML 2.5.1 14.2.3.8.1 local).
//
// GoToHistory:
// Targets the history pseudostate of a composite state: the composite is entered and its last
// active substate (shallow) or configuration (deep) is restored (UML 2.5.1 14.2.3.7, 14.2.3.4.5).
//
// Internal:
// Makes this an internal transition: the state handles the signal without exiting or entering
// itself, so no exit or entry behavior runs (UML 2.5.1 14.2.3.8.1).
//
// GoToChoice:
// Targets a choice pseudostate declared with StateMachineBuilder{TState, TContext}.Choice. Its
// guards are evaluated after the source state is exited and this transition's effect has run (UML
// 2.5.1 14.2.3.7).
//
// GoToJunction:
// Targets a junction pseudostate declared with StateMachineBuilder{TState, TContext}.Junction. Its
// guards are evaluated before the source state is exited (UML 2.5.1 14.2.3.7).
//
// ExitVia:
// Targets an exit point of this machine, declared with StateMachineBuilder{TState,
// TContext}.ExitPoint. Every active state is exited, the effect runs, and the containing
// submachine state continues with the transition bound to that exit point (UML 2.5.1 14.2.3.7
// exitPoint).
//
// When:
// Sets the guard. The transition is enabled only when it returns true (UML 2.5.1 14.2.3.9.2). The
// guard must have no side effects: it may be evaluated even when the transition does not fire.
//
// Else:
// Sets the else guard: the transition is enabled only when no other transition of this state on
// the same signal type is enabled (UML 2.5.1 14.2.3.7 else).
//
// Effect:
// Sets the effect behavior, which runs after the source state is exited and before the target
// state is entered (UML 2.5.1 14.2.3.9.6). On an internal transition it is the only behavior that
// runs.
//
// Done:
// Completes the transition and returns to the state builder.
#endregion

namespace TimeWarp.Ramani;

public sealed class TransitionBuilder<TState, TContext, TSignal>
  where TState : struct, Enum
  where TSignal : ISignal
{
  private readonly StateBuilder<TState, TContext> ParentStateBuilder;
  private TState? Target;
  private bool IsInternal;
  private bool IsLocal;
  private bool IsHistory;
  private string? PseudostateName;
  private PseudostateKind? PseudostateKind;
  private string? ExitPointName;
  private Action<TContext, TSignal>? EffectBehavior;
  private Func<TContext, TSignal, bool>? GuardCondition;
  private bool IsElse;
  private readonly Type? FaultType;

  internal TransitionBuilder(StateBuilder<TState, TContext> parentStateBuilder, Type? faultType = null)
  {
    ParentStateBuilder = parentStateBuilder;
    FaultType = faultType;
  }

  private bool HasTarget => Target is not null || IsInternal || PseudostateName is not null || ExitPointName is not null;

  public TransitionBuilder<TState, TContext, TSignal> GoTo(TState target)
  {
    ThrowIfTargetSet();
    Target = target;
    return this;
  }

  public TransitionBuilder<TState, TContext, TSignal> GoToLocal(TState target)
  {
    ThrowIfTargetSet();
    Target = target;
    IsLocal = true;
    return this;
  }

  public TransitionBuilder<TState, TContext, TSignal> GoToHistory(TState composite)
  {
    ThrowIfTargetSet();
    Target = composite;
    IsHistory = true;
    return this;
  }

  public TransitionBuilder<TState, TContext, TSignal> Internal()
  {
    ThrowIfTargetSet();
    IsInternal = true;
    return this;
  }

  public TransitionBuilder<TState, TContext, TSignal> GoToChoice(string name)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    ThrowIfTargetSet();
    PseudostateName = name;
    PseudostateKind = Uml.PseudostateKind.Choice;
    return this;
  }

  public TransitionBuilder<TState, TContext, TSignal> GoToJunction(string name)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    ThrowIfTargetSet();
    PseudostateName = name;
    PseudostateKind = Uml.PseudostateKind.Junction;
    return this;
  }

  public TransitionBuilder<TState, TContext, TSignal> ExitVia(string exitPoint)
  {
    ArgumentException.ThrowIfNullOrEmpty(exitPoint);
    ThrowIfTargetSet();
    ExitPointName = exitPoint;
    return this;
  }

  public TransitionBuilder<TState, TContext, TSignal> When(Func<TContext, TSignal, bool> guard)
  {
    ArgumentNullException.ThrowIfNull(guard);
    ThrowIfGuardSet();
    GuardCondition = guard;
    return this;
  }

  public TransitionBuilder<TState, TContext, TSignal> Else()
  {
    ThrowIfGuardSet();
    IsElse = true;
    return this;
  }

  public TransitionBuilder<TState, TContext, TSignal> Effect(Action<TContext, TSignal> behavior)
  {
    ArgumentNullException.ThrowIfNull(behavior);
    if (EffectBehavior is not null)
    {
      throw new InvalidOperationException
      (
        $"The transition on {typeof(TSignal).Name} already has an effect. A Transition has at most one (UML 2.5.1 14.2.2, Figure 14.1 effect 0..1)."
      );
    }

    EffectBehavior = behavior;
    return this;
  }

  public StateBuilder<TState, TContext> Done()
  {
    if (!HasTarget)
    {
      throw new InvalidOperationException
      (
        $"The transition on {typeof(TSignal).Name} has no target. Call .GoTo(state), .GoToLocal(state), .GoToHistory(state), " +
        ".Internal(), .GoToChoice(name), .GoToJunction(name) or .ExitVia(name) (UML 2.5.1 14.2.3.8: a Transition terminates on a single target Vertex)."
      );
    }

    if (ExitPointName is not null && (typeof(TSignal) == typeof(InvariantViolated) || FaultType is not null))
    {
      string kind = FaultType is null ? "violation" : "fault";
      throw new InvalidOperationException($"A {kind} transition cannot target an exit point with .ExitVia(name).");
    }

    if (typeof(TSignal) == typeof(InvariantViolated) && (IsInternal || IsLocal || PseudostateName is not null))
    {
      throw new InvalidOperationException
      (
        "A violation transition (.OnViolation()) leaves the violated state: use .GoTo(state) or .GoToHistory(state). " +
        "Internal, local, choice and junction targets are not supported, because the state may not have been entered " +
        "(an invariant is checked before the entry behavior)."
      );
    }

    if (FaultType is null && (typeof(TSignal) == typeof(DoActivityFaulted) || typeof(TSignal) == typeof(DoActivityCompleted)))
    {
      throw new InvalidOperationException
      (
        $".On<{typeof(TSignal).Name}>() takes the event pump's own record as a signal. Use .OnFault<TException>() for a " +
        "doActivity that throws and .OnCompletion() for one that completes."
      );
    }

    if (FaultType is not null && IsElse)
    {
      throw new InvalidOperationException
      (
        $"A fault transition (.OnFault<{FaultType.Name}>()) cannot use .Else(). Declare the fallback as a less specific " +
        ".OnFault<TException>() (or .OnFault()): the most specific matching exception type is tried first."
      );
    }

    ParentStateBuilder.AddTransition
    (
      new TransitionDeclaration<TState>(typeof(TSignal), Target, IsInternal, PseudostateName, PseudostateKind, EffectBehavior, GuardCondition, IsElse)
      {
        IsLocal = IsLocal,
        IsHistory = IsHistory,
        FaultType = FaultType,
        ExitPointName = ExitPointName,
      }
    );
    return ParentStateBuilder;
  }

  private void ThrowIfTargetSet()
  {
    if (HasTarget)
    {
      string existing = IsInternal ? "is internal" : $"already targets '{(object?)Target ?? PseudostateName ?? ExitPointName}'";
      throw new InvalidOperationException
      (
        $"The transition on {typeof(TSignal).Name} {existing}. A Transition has a single target Vertex (UML 2.5.1 14.2.3.8)."
      );
    }
  }

  private void ThrowIfGuardSet()
  {
    if (GuardCondition is not null || IsElse)
    {
      throw new InvalidOperationException
      (
        $"The transition on {typeof(TSignal).Name} already has a guard. A Transition has at most one (UML 2.5.1 14.2.2, Figure 14.1 guard 0..1)."
      );
    }
  }
}
