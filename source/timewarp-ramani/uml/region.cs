#region Purpose
// UML 2.5.1 Region metaclass: owns vertices and the transitions between them.
#endregion
#region Design
// 14.2.3.2 and 14.5.8. Phase 0 and phase 1 have one top region per machine, owned by the
// StateMachineDefinition (constraint `owned`, 14.5.8.6). Initial is the region's single initial
// pseudostate (constraint `initial_vertex`); the builder refuses a region without one, see
// StateMachineBuilder (default activation, 14.2.3.2).
// Outgoing and Incoming are the derived Vertex ends of Figure 14.1, computed from Transitions.
// 060-006: a composite State owns a Region too (`state 0..1` in Figure 14.1; constraint `owned`: a
// Region belongs to a StateMachine or a State, never both). State is that owner, null for the top
// region. History is the region's history pseudostate, null when it has none; Ramani allows at most
// one per region, of either kind (UML allows one deep and one shallow, 14.5.8.6 deep_history_vertex
// and shallow_history_vertex; see StateBuilder Design for why Ramani keeps one).
// A transition is owned by the region that owns its source vertex.
// 060-010: a State owns one Region per `.Region(name, ...)`, named as declared (the implicit region of
// 060-006 is named after its state). History is set only on an implicit region (RegionBuilder Design).
//
// State:
// Gets the composite state that owns this region, or null for a top region of the machine.
//
// History:
// Gets the region's shallow or deep history pseudostate, or null when it has none.
//
// Initial:
// Gets the initial pseudostate, the region's default entry point.
//
// Subvertices:
// Gets the vertices the region owns, including Initial.
//
// Transitions:
// Gets the transitions the region owns.
//
// Outgoing:
// Returns the transitions whose source is vertex.
//
// Incoming:
// Returns the transitions whose target is vertex.
#endregion

namespace TimeWarp.Ramani.Uml;

public sealed class Region
{
  internal Region
  (
    string name,
    Pseudostate initial,
    IReadOnlyList<Vertex> subvertices,
    IReadOnlyList<Transition> transitions,
    State? state = null,
    Pseudostate? history = null
  )
  {
    Name = name;
    Initial = initial;
    Subvertices = subvertices;
    Transitions = transitions;
    State = state;
    History = history;
    foreach (Vertex vertex in subvertices)
    {
      vertex.Container = this;
    }
  }

  public State? State { get; }

  public Pseudostate? History { get; }

  public string Name { get; }

  public Pseudostate Initial { get; }

  public IReadOnlyList<Vertex> Subvertices { get; }

  public IReadOnlyList<Transition> Transitions { get; }

  public IReadOnlyList<Transition> Outgoing(Vertex vertex)
  {
    List<Transition> outgoing = [];
    foreach (Transition transition in Transitions)
    {
      if (ReferenceEquals(transition.Source, vertex))
      {
        outgoing.Add(transition);
      }
    }

    return outgoing;
  }

  public IReadOnlyList<Transition> Incoming(Vertex vertex)
  {
    List<Transition> incoming = [];
    foreach (Transition transition in Transitions)
    {
      if (ReferenceEquals(transition.Target, vertex))
      {
        incoming.Add(transition);
      }
    }

    return incoming;
  }
}
