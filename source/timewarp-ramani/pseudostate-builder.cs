#region Purpose
// Nested fluent builder for a choice or junction pseudostate:
// `.Choice(name).When(guard, target).Else(target).Done()`, the same for `.Junction(name)`.
#endregion
#region Design
// Implements TimeWarp.Builder INestedBuilder<StateMachineBuilder<TState, TContext>>. Each `When`
// or `Else` declares one outgoing Transition of the pseudostate (14.2.3.7): a guard and a target
// state. Done hands a PseudostateDeclaration to the machine builder, which rejects a name declared
// twice and checks every target.
//
// Guard signature: `(TContext context, ISignal signal) => bool`. It is the transition guard
// signature with TSignal = ISignal, because transitions on different signal types may enter one
// pseudostate, so the signal type is not known here. A guard that needs a signal's data matches it
// (`signal is MoveDone { Proof: ... }`). Rejected: a generic `Choice<TSignal>` (one more type check
// for every incoming transition, for a convenience a pattern match already gives).
//
// Else (14.2.3.7): "a predefined guard denoted 'else' may be defined for at most one outgoing
// Transition"; a second Else throws. A pseudostate with no Else whose guards are not provably
// exhaustive is SM006 at compile time; a literal-`true` branch beside another non-else branch
// provably overlaps it and is SM003.
// Outgoing segments carry no effect in this child: a branch is a guard and a target. The effect of
// the compound transition is the incoming transition's `.Effect(...)`.
// Targets are states only; chaining a pseudostate into another is later work.
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// Declares a choice or junction pseudostate. <see cref="Done"/> returns to the machine builder.
/// </summary>
/// <typeparam name="TState">The enum whose members are the state ids.</typeparam>
/// <typeparam name="TContext">The type passed to the machine's behaviors.</typeparam>
public sealed class PseudostateBuilder<TState, TContext> : INestedBuilder<StateMachineBuilder<TState, TContext>>
  where TState : struct, Enum
{
  private readonly StateMachineBuilder<TState, TContext> Parent;
  private readonly string Name;
  private readonly PseudostateKind Kind;
  private readonly List<BranchDeclaration<TState>> Branches = [];

  internal PseudostateBuilder(StateMachineBuilder<TState, TContext> parent, string name, PseudostateKind kind)
  {
    Parent = parent;
    Name = name;
    Kind = kind;
  }

  /// <summary>
  /// Declares an outgoing transition to <paramref name="target"/>, taken when <paramref name="guard"/> holds.
  /// </summary>
  /// <param name="guard">The guard. It must have no side effects.</param>
  /// <param name="target">The target state.</param>
  /// <returns>This builder.</returns>
  public PseudostateBuilder<TState, TContext> When(Func<TContext, ISignal, bool> guard, TState target)
  {
    ArgumentNullException.ThrowIfNull(guard);
    Branches.Add(new BranchDeclaration<TState>(guard, IsElse: false, target));
    return this;
  }

  /// <summary>
  /// Declares the else transition to <paramref name="target"/>, taken when no other guard holds
  /// (UML 2.5.1 14.2.3.7).
  /// </summary>
  /// <param name="target">The target state.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when an else transition is already declared.</exception>
  public PseudostateBuilder<TState, TContext> Else(TState target)
  {
    if (Branches.Exists(static branch => branch.IsElse))
    {
      throw new InvalidOperationException
      (
        $"{Kind} '{Name}' already has an else transition. The else guard may be defined for at most one outgoing " +
        "Transition (UML 2.5.1 14.2.3.7)."
      );
    }

    Branches.Add(new BranchDeclaration<TState>(Guard: null, IsElse: true, target));
    return this;
  }

  /// <summary>
  /// Completes the pseudostate and returns to the machine builder.
  /// </summary>
  /// <returns>The machine builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the name is already declared.</exception>
  public StateMachineBuilder<TState, TContext> Done()
  {
    Parent.AddPseudostate(new PseudostateDeclaration<TState>(Name, Kind, Branches.ToArray()));
    return Parent;
  }
}
