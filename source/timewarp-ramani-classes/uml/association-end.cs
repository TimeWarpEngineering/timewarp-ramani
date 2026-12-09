#region Purpose
// One end of an association: the type that owns the navigation, its role and its multiplicity.
#endregion
#region Design
// The role is the property on the owning type, so the fluent call reads as C#: JournalEntry has
// Lines of JournalLine. On a UML drawing the role sits at the opposite end. The renderer places it there.
// In UML terms the triple is the memberEnd typed by the other end's type. A navigable end is owned by
// TypeName. A non-navigable end is owned by the association (UML 2.5.1 11.5.3.1): TypeName has no
// property for it, so the generator emits none, but its role still names the end for links and still
// counts as a member name of TypeName (CM007), so a link in an object model is never ambiguous.
//
// TypeName:
// Gets the type that owns Role when the end is navigable.
//
// Role:
// Gets the end's name, the property on TypeName when the end is navigable.
//
// Multiplicity:
// Gets the multiplicity literal of the navigation.
//
// IsNavigable:
// Gets whether TypeName can navigate Role. NonNavigable in the end's configure lambda clears it.
//
// Metaclass:
// Gets Metaclass.Property.
//
// Stereotypes:
// Gets the applied stereotypes, in the order Apply was called in the end's configure lambda.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public sealed class AssociationEnd : IStereotypedElement
{
  internal AssociationEnd(string typeName, string role, string multiplicity, bool isNavigable, IReadOnlyList<AppliedStereotype> stereotypes)
  {
    TypeName = typeName;
    Role = role;
    Multiplicity = multiplicity;
    IsNavigable = isNavigable;
    Stereotypes = stereotypes;
  }

  public string TypeName { get; }

  public string Role { get; }

  public string Multiplicity { get; }

  public bool IsNavigable { get; }

  public Metaclass Metaclass => Metaclass.Property;

  public IReadOnlyList<AppliedStereotype> Stereotypes { get; }
}
