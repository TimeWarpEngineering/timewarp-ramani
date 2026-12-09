#region Purpose
// UML 2.5.1 Vertex metaclass: an abstract node in a Region graph.
#endregion
#region Design
// 14.2.3.3 and 14.5.13: Vertex is the common base of State, Pseudostate (and, later,
// ConnectionPointReference). The model is immutable and built only by the Ramani builders, so
// constructors are internal. Name is the NamedElement name: the enum member name for a State,
// null for an unnamed Pseudostate such as initial.
// Incoming and outgoing (derived ends in Figure 14.1) are queries on the owning Region, not
// stored back-references; that keeps the graph acyclic and the types simple.
// Container is the one back-reference: the Region that owns the vertex (Figure 14.1
// `container 0..1`). Hierarchy needs it to find a state's parent (Container.State) and so the
// least common ancestor of a transition. The builder sets it once, while building the regions.
//
// Name:
// Gets the vertex name, or null for an unnamed pseudostate.
//
// ContainerRegion:
// Gets the region that owns this vertex (UML 2.5.1 Figure 14.1 container).
#endregion

namespace TimeWarp.Ramani.Uml;

public abstract class Vertex
{
  private protected Vertex(string? name)
  {
    Name = name;
  }

  public string? Name { get; }

  public Region? ContainerRegion { get; internal set; }
}
