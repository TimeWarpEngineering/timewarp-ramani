#region Purpose
// One end of an association: the type that owns the navigation, its role and its multiplicity.
#endregion
#region Design
// The role is the property on the owning type, so the fluent call reads as C#: JournalEntry has
// Lines of JournalLine. On a UML drawing the role sits at the opposite end. The renderer places it there.
//
// TypeName:
// Gets the type that owns Role.
//
// Multiplicity:
// Gets the multiplicity literal of the navigation.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public sealed class AssociationEnd
{
  internal AssociationEnd(string typeName, string role, string multiplicity)
  {
    TypeName = typeName;
    Role = role;
    Multiplicity = multiplicity;
  }

  public string TypeName { get; }

  public string Role { get; }

  public string Multiplicity { get; }
}
