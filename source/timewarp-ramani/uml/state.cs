#region Purpose
// UML 2.5.1 State metaclass: a stable vertex with optional entry and exit behaviors.
#endregion
#region Design
// 14.2.3.4 and 14.5.9. Id is the author's enum member, boxed so the model stays non-generic
// (StateMachineDefinition is one type for all machines). Entry and Exit are the 0..1 behaviors of
// Figure 14.1, stored as the author's Action<TContext> delegate.
// 14.2.3.4.1 kinds: IsComposite, IsOrthogonal and IsSubmachineState are derived (readOnly in
// Figure 14.1). 060-006 adds Regions: a composite state owns one Region (`.State(id, s => ...)` with
// substates), so IsComposite is computed from Regions. Orthogonal regions and submachines
// are later children; until then a State has at most one region and IsOrthogonal stays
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
//
// IdEnum:
// Gets the enum member that identifies this state.
//
// EntryDelegate:
// Gets the entry behavior, or null when none is declared.
//
// ExitDelegate:
// Gets the exit behavior, or null when none is declared.
//
// DoActivityDelegate:
// Gets the doActivity behavior (UML 2.5.1 14.2.3.4.3), or null when the state has none.
//
// Regions:
// Gets the regions this state owns, in declaration order: empty for a simple state, one for a
// composite state, two or more for an orthogonal state.
//
// IsSimple:
// Gets a value indicating whether the state has no regions and no submachine (14.2.3.4.1).
//
// IsComposite:
// Gets a value indicating whether the state owns at least one region (14.2.3.4.1).
//
// IsOrthogonal:
// Gets a value indicating whether the state owns two or more regions (14.2.3.4.1).
//
// IsSubmachineState:
// Gets a value indicating whether the state refers to a submachine (14.2.3.4.1).
//
// SubmachineType:
// Gets the type of the generated machine this submachine state refers to, or null when it is not a
// submachine state (UML 2.5.1 14.2.3.4.7).
//
// Connections:
// Gets the connection point references of a submachine state, entry references first, in
// declaration order (UML 2.5.1 14.2.3.5); empty for any other state.
//
// DeferrableTriggers:
// Gets the triggers this state defers (UML 2.5.1 14.5.9 deferrableTrigger).
//
// Refusals:
// Gets the explicit refusals of this state, in declaration order (not a UML metaclass).
//
// RefuseOthersDelegate:
// Gets the reason factory of this state's `RefuseOthers` default refusal, or null when it has none.
//
// Invariants:
// Gets the state invariants, in declaration order (UML 2.5.1 14.5.9 stateInvariant).
#endregion

namespace TimeWarp.Ramani.Uml;

public class State : Vertex
{
  internal State(Enum @enum, Delegate? @delegate, Delegate? exitDelegate, IReadOnlyList<Trigger>? deferrableTriggers = null, IReadOnlyList<Constraint>? invariants = null)
    : base(@enum.ToString())
  {
    DeferrableTriggers = deferrableTriggers ?? [];
    Invariants = invariants ?? [];
    IdEnum = @enum;
    EntryDelegate = @delegate;
    ExitDelegate = exitDelegate;
  }

  public Enum IdEnum { get; }

  public Delegate? EntryDelegate { get; }

  public Delegate? ExitDelegate { get; }

  public Delegate? DoActivityDelegate { get; internal init; }

  public IReadOnlyList<Region> Regions { get; private set; } = [];

  public bool IsSimple => !IsComposite && !IsSubmachineState;

  public bool IsComposite => Regions.Count > 0;

  public bool IsOrthogonal => Regions.Count > 1;

  public bool IsSubmachineState => SubmachineType is not null;

  public Type? SubmachineType { get; internal init; }

  public IReadOnlyList<ConnectionPointReference> Connections { get; private set; } = [];

  public IReadOnlyList<Trigger> DeferrableTriggers { get; }

  public IReadOnlyList<StateRefusal> Refusals { get; internal init; } = [];

  public Delegate? RefuseOthersDelegate { get; internal init; }

  public IReadOnlyList<Constraint> Invariants { get; }

  internal void SetRegions(IReadOnlyList<Region> regions) => Regions = regions;

  internal void SetConnections(IReadOnlyList<ConnectionPointReference> connections) => Connections = connections;
}
