#region Purpose
// The machine builder verbs of task 008: `.Exhaustive()` and `.Signals<T1, ...>()`.
#endregion
#region Design
// Task 008. A (state, signal) pair is decided when the state, or a state that contains it, has an
// always-enabled transition group on the signal's type or a supertype (an unguarded row or an Else),
// a deferral of it, an explicit refusal of it, or a RefuseOthers. Any other pair falls through to the
// UML discard (14.2.3.9.1): the signal is Ignored. That stays legal: the generator reports every
// undecided pair as a warning (SM028), one diagnostic per state listing its signal types.
//
// `.Exhaustive()` opts the machine into a proof: an undecided pair is then an error (SM027), so a
// machine that compiles never reaches OnUnhandled for a signal of its universe. Exhaustive is a
// compile-time property only; it changes no generated dispatch and is not part of the definition hash.
//
// Signal universe. By default it is inferred: every signal type the chain names in `.On<T>()`,
// `.Defer<T>()` or `.Refuse<T>()` (not the machine's own records, InvariantViolated and the
// doActivity records). Blind spot: a signal type that no state of the chain mentions is not in the
// inferred universe, so a state that forgets it entirely is not caught, and at run time it is
// Ignored like any unknown signal. `.Signals<T1, ...>()` closes that gap: it adds the listed types to
// the universe (it can be called several times; the universe is the union with the inferred types),
// so a declared type that no state mentions is an undecided pair everywhere. A signal sent at run time
// that is outside the universe is still Ignored (or refused by a RefuseOthers).
//
// Which states are checked: every state that can be the innermost active state (a simple state or a
// submachine state's own rows; not a composite, whose active substate is checked with the composite as
// its container; not a final state, whose region has completed, 14.2.3.6). A submachine state is
// checked against its own rows and its containers only: the generator cannot see the submachine's
// rows from the containing chain. In an orthogonal state each region's states are checked against
// their own container chain, so a signal one region takes must be decided in the sibling regions too
// (a RefuseOthers on the orthogonal state does it for all of them).
//
// A group of guarded transitions with no Else does not decide a pair: when every guard is false the
// signal is ignored. Add `.Else()`, or a `.Refuse<T>()` that answers when the guards do not.
#endregion

namespace TimeWarp.Ramani;

public sealed partial class StateMachineBuilder<TState, TContext>
  where TState : struct, Enum
{
  private readonly List<Type> DeclaredSignalTypes = [];
  private bool IsExhaustiveMachine;

  /// <summary>
  /// Makes the generator prove that every state decides every signal of the machine's signal universe
  /// (a transition, a deferral, a refusal or a <c>RefuseOthers</c>): an undecided pair is a compile-time
  /// error (SM027) instead of a warning (SM028).
  /// </summary>
  /// <returns>This builder.</returns>
  public StateMachineBuilder<TState, TContext> Exhaustive()
  {
    IsExhaustiveMachine = true;
    return this;
  }

  /// <summary>
  /// Adds signal types to the machine's signal universe, so a type that no state mentions is still checked
  /// (task 008). Call it again to add more.
  /// </summary>
  /// <typeparam name="T1">A signal type of the machine.</typeparam>
  /// <returns>This builder.</returns>
  public StateMachineBuilder<TState, TContext> Signals<T1>()
    where T1 : ISignal
  {
    AddSignals(typeof(T1));
    return this;
  }

  /// <summary>
  /// Adds signal types to the machine's signal universe, so a type that no state mentions is still checked
  /// (task 008). Call it again to add more.
  /// </summary>
  /// <typeparam name="T1">A signal type of the machine.</typeparam>
  /// <typeparam name="T2">A signal type of the machine.</typeparam>
  /// <returns>This builder.</returns>
  public StateMachineBuilder<TState, TContext> Signals<T1, T2>()
    where T1 : ISignal
    where T2 : ISignal
  {
    AddSignals(typeof(T1), typeof(T2));
    return this;
  }

  /// <summary>
  /// Adds signal types to the machine's signal universe, so a type that no state mentions is still checked
  /// (task 008). Call it again to add more.
  /// </summary>
  /// <typeparam name="T1">A signal type of the machine.</typeparam>
  /// <typeparam name="T2">A signal type of the machine.</typeparam>
  /// <typeparam name="T3">A signal type of the machine.</typeparam>
  /// <returns>This builder.</returns>
  public StateMachineBuilder<TState, TContext> Signals<T1, T2, T3>()
    where T1 : ISignal
    where T2 : ISignal
    where T3 : ISignal
  {
    AddSignals(typeof(T1), typeof(T2), typeof(T3));
    return this;
  }

  /// <summary>
  /// Adds signal types to the machine's signal universe, so a type that no state mentions is still checked
  /// (task 008). Call it again to add more.
  /// </summary>
  /// <typeparam name="T1">A signal type of the machine.</typeparam>
  /// <typeparam name="T2">A signal type of the machine.</typeparam>
  /// <typeparam name="T3">A signal type of the machine.</typeparam>
  /// <typeparam name="T4">A signal type of the machine.</typeparam>
  /// <returns>This builder.</returns>
  public StateMachineBuilder<TState, TContext> Signals<T1, T2, T3, T4>()
    where T1 : ISignal
    where T2 : ISignal
    where T3 : ISignal
    where T4 : ISignal
  {
    AddSignals(typeof(T1), typeof(T2), typeof(T3), typeof(T4));
    return this;
  }

  /// <summary>
  /// Adds signal types to the machine's signal universe, so a type that no state mentions is still checked
  /// (task 008). Call it again to add more.
  /// </summary>
  /// <typeparam name="T1">A signal type of the machine.</typeparam>
  /// <typeparam name="T2">A signal type of the machine.</typeparam>
  /// <typeparam name="T3">A signal type of the machine.</typeparam>
  /// <typeparam name="T4">A signal type of the machine.</typeparam>
  /// <typeparam name="T5">A signal type of the machine.</typeparam>
  /// <returns>This builder.</returns>
  public StateMachineBuilder<TState, TContext> Signals<T1, T2, T3, T4, T5>()
    where T1 : ISignal
    where T2 : ISignal
    where T3 : ISignal
    where T4 : ISignal
    where T5 : ISignal
  {
    AddSignals(typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5));
    return this;
  }

  /// <summary>
  /// Adds signal types to the machine's signal universe, so a type that no state mentions is still checked
  /// (task 008). Call it again to add more.
  /// </summary>
  /// <typeparam name="T1">A signal type of the machine.</typeparam>
  /// <typeparam name="T2">A signal type of the machine.</typeparam>
  /// <typeparam name="T3">A signal type of the machine.</typeparam>
  /// <typeparam name="T4">A signal type of the machine.</typeparam>
  /// <typeparam name="T5">A signal type of the machine.</typeparam>
  /// <typeparam name="T6">A signal type of the machine.</typeparam>
  /// <returns>This builder.</returns>
  public StateMachineBuilder<TState, TContext> Signals<T1, T2, T3, T4, T5, T6>()
    where T1 : ISignal
    where T2 : ISignal
    where T3 : ISignal
    where T4 : ISignal
    where T5 : ISignal
    where T6 : ISignal
  {
    AddSignals(typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6));
    return this;
  }

  /// <summary>
  /// Adds signal types to the machine's signal universe, so a type that no state mentions is still checked
  /// (task 008). Call it again to add more.
  /// </summary>
  /// <typeparam name="T1">A signal type of the machine.</typeparam>
  /// <typeparam name="T2">A signal type of the machine.</typeparam>
  /// <typeparam name="T3">A signal type of the machine.</typeparam>
  /// <typeparam name="T4">A signal type of the machine.</typeparam>
  /// <typeparam name="T5">A signal type of the machine.</typeparam>
  /// <typeparam name="T6">A signal type of the machine.</typeparam>
  /// <typeparam name="T7">A signal type of the machine.</typeparam>
  /// <returns>This builder.</returns>
  public StateMachineBuilder<TState, TContext> Signals<T1, T2, T3, T4, T5, T6, T7>()
    where T1 : ISignal
    where T2 : ISignal
    where T3 : ISignal
    where T4 : ISignal
    where T5 : ISignal
    where T6 : ISignal
    where T7 : ISignal
  {
    AddSignals(typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7));
    return this;
  }

  /// <summary>
  /// Adds signal types to the machine's signal universe, so a type that no state mentions is still checked
  /// (task 008). Call it again to add more.
  /// </summary>
  /// <typeparam name="T1">A signal type of the machine.</typeparam>
  /// <typeparam name="T2">A signal type of the machine.</typeparam>
  /// <typeparam name="T3">A signal type of the machine.</typeparam>
  /// <typeparam name="T4">A signal type of the machine.</typeparam>
  /// <typeparam name="T5">A signal type of the machine.</typeparam>
  /// <typeparam name="T6">A signal type of the machine.</typeparam>
  /// <typeparam name="T7">A signal type of the machine.</typeparam>
  /// <typeparam name="T8">A signal type of the machine.</typeparam>
  /// <returns>This builder.</returns>
  public StateMachineBuilder<TState, TContext> Signals<T1, T2, T3, T4, T5, T6, T7, T8>()
    where T1 : ISignal
    where T2 : ISignal
    where T3 : ISignal
    where T4 : ISignal
    where T5 : ISignal
    where T6 : ISignal
    where T7 : ISignal
    where T8 : ISignal
  {
    AddSignals(typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7), typeof(T8));
    return this;
  }

  private void AddSignals(params Type[] types)
  {
    foreach (Type type in types)
    {
      if (!DeclaredSignalTypes.Contains(type))
      {
        DeclaredSignalTypes.Add(type);
      }
    }
  }
}
