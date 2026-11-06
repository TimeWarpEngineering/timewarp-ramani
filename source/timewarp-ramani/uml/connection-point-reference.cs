#region Purpose
// UML 2.5.1 ConnectionPointReference metaclass: a submachine state's use of an entry or exit point of
// its submachine.
#endregion
#region Design
// 14.2.3.5 and 14.5.4. A ConnectionPointReference is a Vertex owned by a submachine State (Figure 14.1
// `connection 0..*`). It refers to an entry point (`entry`) or an exit point (`exit`) of the submachine;
// Ramani refers to exactly one point by name, since the submachine is another generated class and its
// pseudostates are not objects of this definition (constraint entry_pseudostates / exit_pseudostates:
// the referenced point has the matching kind; the generator checks the names, SM017).
// An exit reference is the source of the transitions bound by `.ViaExit(name, ...)`: "the exit point
// ConnectionPointReference ... is the source of the Transition taken when the submachine leaves through
// that exit point" (14.2.3.5). An entry reference is entered when the submachine state is entered and
// its Guard (Ramani's `.ViaEntry(name, when)`) holds; see StateBuilder Design (060-009) for why Ramani
// selects the entry reference with a guard instead of a transition targeting it.
#endregion

namespace TimeWarp.Ramani.Uml;

/// <summary>
/// A submachine state's reference to an entry or exit point of its submachine (UML 2.5.1 14.2.3.5).
/// </summary>
public sealed class ConnectionPointReference : Vertex
{
  internal ConnectionPointReference(string name, PseudostateKind kind, State owner, Delegate? guard = null)
    : base(name)
  {
    Kind = kind;
    Owner = owner;
    Guard = guard;
  }

  /// <summary>
  /// Gets the kind of the referenced point: <see cref="PseudostateKind.EntryPoint"/> or <see cref="PseudostateKind.ExitPoint"/>.
  /// </summary>
  public PseudostateKind Kind { get; }

  /// <summary>
  /// Gets the submachine state that owns this reference.
  /// </summary>
  public State Owner { get; }

  /// <summary>
  /// Gets the guard that selects an entry reference when the submachine state is entered, or null for
  /// an unguarded entry reference and for every exit reference.
  /// </summary>
  public Delegate? Guard { get; }
}
