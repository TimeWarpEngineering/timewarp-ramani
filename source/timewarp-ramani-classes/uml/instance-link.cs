#region Purpose
// One link between two instances: an instance of a model association (UML 2.5.1 9.8, Link).
#endregion
#region Design
// The author writes the link from one side, as the role on the source instance's class, the same way
// the association is declared. The opposite end is implied, so a link is declared once.
// SourceIsEnd1 is stored, not derived from the role, because the two ends of an association between
// different classes may share a role name.
// Association is resolved at Build. After a successful Build it is never null. It is null only on the
// draft ObjectModelValidator checks, where an unknown role is OM006.
//
// Source:
// Gets the instance that owns Role.
//
// Role:
// Gets the navigation on the source instance's class.
//
// Association:
// Gets the association the link instantiates. Not null on a built object model.
//
// SourceIsEnd1:
// Gets whether Source sits at Uml.Association.End1AssociationEnd, so Role is that end's role.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public sealed class InstanceLink
{
  internal InstanceLink(string source, string role, string target, Association? association, bool sourceIsEnd1)
  {
    Source = source;
    Role = role;
    Target = target;
    Association = association;
    SourceIsEnd1 = sourceIsEnd1;
  }

  public string Source { get; }

  public string Role { get; }

  public string Target { get; }

  public Association? Association { get; }

  public bool SourceIsEnd1 { get; }

  public string End1Instance => SourceIsEnd1 ? Source : Target;

  public string End2Instance => SourceIsEnd1 ? Target : Source;
}
