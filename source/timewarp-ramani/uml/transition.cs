#region Purpose
// UML 2.5.1 Transition metaclass: a directed arc from one source vertex to one target vertex.
#endregion
#region Design
// 14.2.3.8 and 14.5.11. Source and Target are single vertices (multiplicity 1 in Figure 14.1).
// Triggers are disjunctive (14.2.3.8). Effect is the 0..1 effect Behavior of Figure 14.1, stored as
// the author's Action<TContext, TSignal> delegate (060-002); the initial transition has none.
// Guard is the 0..1 guard Constraint of Figure 14.1 (060-004); null means the transition is
// unguarded. The initial transition never has one (14.5.6.7 outgoing_from_initial): the builder
// cannot declare it, and the generator reports SM005 when an author tries.
// Kind is External (the Figure 14.1 default) or Internal (060-004, `.Internal()`): an internal
// transition has its State as both source and target and runs no exit or entry behavior
// (14.2.3.8.1, 14.5.11.8 state_is_internal). Local (060-006, `.GoToLocal(state)`): the source is a
// composite State and the target a state inside it; the source is not exited (14.2.3.8.1, 14.5.11.8
// state_is_local). A transition into a history pseudostate (`.GoToHistory(state)`) has that
// pseudostate as its Target.
// A transition into a choice or junction is the first segment of a compound transition; the
// pseudostate's outgoing transitions are the later segments (14.2.3.7).
// 060-007: a completion transition (14.2.3.8.3) has no Triggers and a State as its source;
// IsCompletion is derived from that. A violation transition has one Trigger on InvariantViolated.
// 060-008: a fault transition (`.OnFault<TException>()`) has one Trigger on DoActivityFaulted and
// FaultType, the exception type it handles.
#endregion

namespace TimeWarp.Ramani.Uml;

/// <summary>
/// A directed arc between two vertices (UML 2.5.1 Transition, 14.2.3.8).
/// </summary>
public sealed class Transition
{
  internal Transition
  (
    Vertex source,
    Vertex target,
    TransitionKind kind,
    IReadOnlyList<Trigger> triggers,
    Delegate? effect = null,
    Constraint? guard = null
  )
  {
    Source = source;
    Target = target;
    Kind = kind;
    Triggers = triggers;
    Effect = effect;
    Guard = guard;
  }

  /// <summary>
  /// Gets the source vertex.
  /// </summary>
  public Vertex Source { get; }

  /// <summary>
  /// Gets the target vertex.
  /// </summary>
  public Vertex Target { get; }

  /// <summary>
  /// Gets the transition kind.
  /// </summary>
  public TransitionKind Kind { get; }

  /// <summary>
  /// Gets the triggers. Any one of them enables the transition.
  /// </summary>
  public IReadOnlyList<Trigger> Triggers { get; }

  /// <summary>
  /// Gets the effect behavior, run between the exit of the source and the entry of the target, or
  /// null when none is declared (UML 2.5.1 14.2.3.9.6).
  /// </summary>
  public Delegate? Effect { get; }

  /// <summary>
  /// Gets the guard, or null when the transition is unguarded (UML 2.5.1 14.2.3.8).
  /// </summary>
  public Constraint? Guard { get; }

  /// <summary>
  /// Gets a value indicating whether this is a completion transition: no trigger, from a State
  /// (UML 2.5.1 14.2.3.8.3).
  /// </summary>
  public bool IsCompletion => Triggers.Count == 0 && Source is State;

  /// <summary>
  /// Gets the exception type a fault transition handles; null for any other transition.
  /// </summary>
  public Type? FaultType { get; internal init; }
}
