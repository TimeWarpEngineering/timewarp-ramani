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
// its Guard (Ramani's `.ViaEntry(name, when)`) holds; see StateBuilder Design for why Ramani
// selects the entry reference with a guard instead of a transition targeting it.
//
// PseudostateKind:
// Gets the kind of the referenced point: PseudostateKind.EntryPoint or PseudostateKind.ExitPoint.
//
// OwnerState:
// Gets the submachine state that owns this reference.
//
// GuardDelegate:
// Gets the guard that selects an entry reference when the submachine state is entered, or null for
// an unguarded entry reference and for every exit reference.
#endregion

namespace TimeWarp.Ramani.Uml;

public sealed class ConnectionPointReference : Vertex
{
  internal ConnectionPointReference(string name, PseudostateKind pseudostateKind, State ownerState, Delegate? guardDelegate = null)
    : base(name)
  {
    PseudostateKind = pseudostateKind;
    OwnerState = ownerState;
    GuardDelegate = guardDelegate;
  }

  public PseudostateKind PseudostateKind { get; }

  public State OwnerState { get; }

  public Delegate? GuardDelegate { get; }
}
