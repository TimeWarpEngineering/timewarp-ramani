#region Purpose
// UML 2.5.1 State metaclass: a stable vertex with optional entry and exit behaviors.
#endregion
#region Design
// 14.2.3.4 and 14.5.9. Id is the author's enum member, boxed so the model stays non-generic
// (StateMachineDefinition is one type for all machines). Entry and Exit are the 0..1 behaviors of
// Figure 14.1, stored as the author's Action<TContext> delegate.
// 14.2.3.4.1 kinds: IsComposite, IsOrthogonal and IsSubmachineState are derived (readOnly in
// Figure 14.1). 060-006 adds Regions: a composite state owns one Region (`.State(id, s => ...)` with
// substates), so IsComposite is computed from Regions. Orthogonal regions (060-010) and submachines
// (060-009) are later children; until then a State has at most one region and IsOrthogonal stays
// false. Regions is set by the builder after every State exists, because a region's transitions may
// target states anywhere in the machine; it never changes after Build returns.
// 060-007: DeferrableTriggers (14.5.9 deferrableTrigger, one Trigger per deferred signal type) and
// Invariants (14.5.9 stateInvariant; UML has 0..1, Ramani a named list whose conjunction is that
// Constraint, see StateBuilder Design). Both are set at construction and empty for a FinalState.
// 060-008: DoActivity is the 0..1 doActivity Behavior of Figure 14.1 (`.Do(...)`), the author's
// delegate; null for a state without one and always null for a FinalState (14.5.2.5 no_state_behavior).
// 060-009: Submachine is the type of the generated machine a submachine State refers to (Figure 14.1
// `submachine 0..1`; the referenced StateMachine is another generated class, so the model keeps its
// type, not its definition) and Connections its ConnectionPointReferences (`connection 0..*`). A State
// has a submachine or regions, never both (14.5.9.8 submachine_or_regions).
// Task 008: Refusals and RefuseOthers keep the state's explicit refusals beside the UML model (UML has
// no refusal, see state-refusal.cs); both are empty for a FinalState.
// The type is not sealed because FinalState is a State (14.5.2.3).
#endregion

namespace TimeWarp.Ramani.Uml;

/// <summary>
/// A situation in which the machine stays until a transition fires (UML 2.5.1 State, 14.2.3.4).
/// </summary>
public class State : Vertex
{
  internal State(Enum id, Delegate? entry, Delegate? exit, IReadOnlyList<Trigger>? deferrableTriggers = null, IReadOnlyList<Constraint>? invariants = null)
    : base(id.ToString())
  {
    DeferrableTriggers = deferrableTriggers ?? [];
    Invariants = invariants ?? [];
    Id = id;
    Entry = entry;
    Exit = exit;
  }

  /// <summary>
  /// Gets the enum member that identifies this state.
  /// </summary>
  public Enum Id { get; }

  /// <summary>
  /// Gets the entry behavior, or null when none is declared.
  /// </summary>
  public Delegate? Entry { get; }

  /// <summary>
  /// Gets the exit behavior, or null when none is declared.
  /// </summary>
  public Delegate? Exit { get; }

  /// <summary>
  /// Gets the doActivity behavior (UML 2.5.1 14.2.3.4.3), or null when the state has none.
  /// </summary>
  public Delegate? DoActivity { get; internal init; }

  /// <summary>
  /// Gets the regions this state owns, in declaration order: empty for a simple state, one for a composite
  /// state (060-006), two or more for an orthogonal state (060-010).
  /// </summary>
  public IReadOnlyList<Region> Regions { get; private set; } = [];

  /// <summary>
  /// Gets a value indicating whether the state has no regions and no submachine (14.2.3.4.1).
  /// </summary>
  public bool IsSimple => !IsComposite && !IsSubmachineState;

  /// <summary>
  /// Gets a value indicating whether the state owns at least one region (14.2.3.4.1).
  /// </summary>
  public bool IsComposite => Regions.Count > 0;

  /// <summary>
  /// Gets a value indicating whether the state owns two or more regions (14.2.3.4.1).
  /// </summary>
  public bool IsOrthogonal => Regions.Count > 1;

  /// <summary>
  /// Gets a value indicating whether the state refers to a submachine (14.2.3.4.1).
  /// </summary>
  public bool IsSubmachineState => Submachine is not null;

  /// <summary>
  /// Gets the type of the generated machine this submachine state refers to, or null when it is not a
  /// submachine state (UML 2.5.1 14.2.3.4.7).
  /// </summary>
  public Type? Submachine { get; internal init; }

  /// <summary>
  /// Gets the connection point references of a submachine state, entry references first, in declaration
  /// order (UML 2.5.1 14.2.3.5); empty for any other state.
  /// </summary>
  public IReadOnlyList<ConnectionPointReference> Connections { get; private set; } = [];

  /// <summary>
  /// Gets the triggers this state defers (UML 2.5.1 14.5.9 deferrableTrigger).
  /// </summary>
  public IReadOnlyList<Trigger> DeferrableTriggers { get; }

  /// <summary>
  /// Gets the explicit refusals of this state, in declaration order (task 008; not a UML metaclass).
  /// </summary>
  public IReadOnlyList<StateRefusal> Refusals { get; internal init; } = [];

  /// <summary>
  /// Gets the reason factory of this state's <c>RefuseOthers</c> default refusal, or null when it has none (task 008).
  /// </summary>
  public Delegate? RefuseOthers { get; internal init; }

  /// <summary>
  /// Gets the state invariants, in declaration order (UML 2.5.1 14.5.9 stateInvariant).
  /// </summary>
  public IReadOnlyList<Constraint> Invariants { get; }

  internal void SetRegions(IReadOnlyList<Region> regions) => Regions = regions;

  internal void SetConnections(IReadOnlyList<ConnectionPointReference> connections) => Connections = connections;
}
