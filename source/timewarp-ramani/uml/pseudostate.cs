#region Purpose
// UML 2.5.1 Pseudostate metaclass: a transient vertex such as initial, choice or junction.
#endregion
#region Design
// 14.2.3.7 and 14.5.6. The initial pseudostate of the top region is unnamed (Name is null).
// 060-004 adds named choice and junction pseudostates (`.Choice(name)`, `.Junction(name)`). Their
// names share the region's namespace with the state ids (7.8.10 members_distinguishable).
// Junction: a static conditional branch; the guards of every segment are evaluated before any
// exit behavior runs. Choice: a dynamic conditional branch; its outgoing guards are evaluated after
// the exit behaviors and the incoming transition's effect have run (14.2.3.7).
// 060-006 adds the unnamed ShallowHistory and DeepHistory pseudostates of a composite state's region
// (`.History(kind, @default)`); the default history transition is the pseudostate's one outgoing
// transition (14.5.6.7 history_vertices: at most one).
#endregion

namespace TimeWarp.Ramani.Uml;

/// <summary>
/// A transient vertex that chains transitions (UML 2.5.1 Pseudostate, 14.2.3.7).
/// </summary>
public sealed class Pseudostate : Vertex
{
  internal Pseudostate(PseudostateKind kind, string? name = null)
    : base(name)
  {
    Kind = kind;
  }

  /// <summary>
  /// Gets the pseudostate kind.
  /// </summary>
  public PseudostateKind Kind { get; }
}
