#region Purpose
// UML 2.5.1 Constraint metaclass in its guard role: the condition a Transition needs to fire.
#endregion
#region Design
// 14.2.3.8 and Figure 14.1 (`guard 0..1`). Specification is the author's guard delegate:
// Func<TContext, TSignal, bool> on a state's transition, Func<TContext, ISignal, bool> on a choice
// or junction branch. The guard reads the context object and the triggering signal and returns
// true when the transition may fire. It must have no side effects (14.2.3.8: "guards ... are
// evaluated ... without side effects"; Ramani evaluates every sibling guard, see
// StateMachineBuilder).
// IsElse marks the predefined `else` guard (14.2.3.7): it holds when no sibling guard holds. Its
// Specification is null. UML defines `else` only on the outgoing Transitions of a choice or
// junction; Ramani also allows it among the transitions of one state on one trigger, where it
// lowers to the negation of the sibling guards (060-004 Design, task Results).
// 060-007: the same metaclass in its state invariant role (14.5.9 stateInvariant). Specification is
// the author's Func<TContext, bool> and Name the invariant's declared name; a guard has no Name.
#endregion

namespace TimeWarp.Ramani.Uml;

/// <summary>
/// A guard on a transition (UML 2.5.1 Constraint, 14.2.3.8).
/// </summary>
public sealed class Constraint
{
  /// <summary>
  /// The name UML gives the predefined else guard (14.2.3.7).
  /// </summary>
  public const string ElseName = "else";

  internal Constraint(Delegate? specification, bool isElse, string? name = null)
  {
    Name = name;
    Specification = specification;
    IsElse = isElse;
  }

  /// <summary>
  /// Gets the guard delegate, or null for the else guard.
  /// </summary>
  public Delegate? Specification { get; }

  /// <summary>
  /// Gets a value indicating whether this is the predefined else guard.
  /// </summary>
  public bool IsElse { get; }

  /// <summary>
  /// Gets the declared name of a state invariant; null for a guard.
  /// </summary>
  public string? Name { get; }
}
