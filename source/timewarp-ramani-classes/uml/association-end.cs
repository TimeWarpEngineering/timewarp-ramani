#region Purpose
// One end of an association: the type that owns the navigation, its role and its multiplicity.
#endregion
#region Design
// The role is the property on the owning type, so the fluent call reads as C#: JournalEntry has
// Lines of JournalLine. On a UML drawing the role sits at the opposite end. The renderer places it there.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

/// <summary>
/// An association end. <see cref="Role"/> is the navigation property on <see cref="TypeName"/>.
/// </summary>
public sealed class AssociationEnd
{
  internal AssociationEnd(string typeName, string role, string multiplicity)
  {
    TypeName = typeName;
    Role = role;
    Multiplicity = multiplicity;
  }

  /// <summary>Gets the type that owns <see cref="Role"/>.</summary>
  public string TypeName { get; }

  /// <summary>Gets the role name.</summary>
  public string Role { get; }

  /// <summary>Gets the multiplicity literal of the navigation.</summary>
  public string Multiplicity { get; }
}
