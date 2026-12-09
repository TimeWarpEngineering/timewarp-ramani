#region Purpose
// UML 2.5.1 Transition metaclass: a directed arc from one source vertex to one target vertex.
#endregion
#region Design
// 14.2.3.8 and 14.5.11. Source and Target are single vertices (multiplicity 1 in Figure 14.1).
// Triggers are disjunctive (14.2.3.8). Effect is the 0..1 effect Behavior of Figure 14.1, stored as
// the author's Action<TContext, TSignal> delegate; the initial transition has none.
// Guard is the 0..1 guard Constraint of Figure 14.1; null means the transition is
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
//
// Triggers:
// Gets the triggers. Any one of them enables the transition.
//
// EffectDelegate:
// Gets the effect behavior, run between the exit of the source and the entry of the target, or
// null when none is declared (UML 2.5.1 14.2.3.9.6).
//
// GuardConstraint:
// Gets the guard, or null when the transition is unguarded (UML 2.5.1 14.2.3.8).
//
// IsCompletion:
// Gets a value indicating whether this is a completion transition: no trigger, from a State (UML
// 2.5.1 14.2.3.8.3).
//
// FaultType:
// Gets the exception type a fault transition handles; null for any other transition.
#endregion

namespace TimeWarp.Ramani.Uml;

public sealed class Transition
{
  internal Transition
  (
    Vertex sourceVertex,
    Vertex targetVertex,
    TransitionKind transitionKind,
    IReadOnlyList<Trigger> triggers,
    Delegate? effectDelegate = null,
    Constraint? guardConstraint = null
  )
  {
    SourceVertex = sourceVertex;
    TargetVertex = targetVertex;
    TransitionKind = transitionKind;
    Triggers = triggers;
    EffectDelegate = effectDelegate;
    GuardConstraint = guardConstraint;
  }

  public Vertex SourceVertex { get; }

  public Vertex TargetVertex { get; }

  public TransitionKind TransitionKind { get; }

  public IReadOnlyList<Trigger> Triggers { get; }

  public Delegate? EffectDelegate { get; }

  public Constraint? GuardConstraint { get; }

  public bool IsCompletion => Triggers.Count == 0 && SourceVertex is State;

  public Type? FaultType { get; internal init; }
}
