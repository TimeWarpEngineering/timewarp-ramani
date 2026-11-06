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
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

/// <summary>
/// A link between two instances, written as <see cref="Role"/> on <see cref="Source"/>.
/// </summary>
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

  /// <summary>Gets the instance that owns <see cref="Role"/>.</summary>
  public string Source { get; }

  /// <summary>Gets the navigation on the source instance's class.</summary>
  public string Role { get; }

  /// <summary>Gets the linked instance.</summary>
  public string Target { get; }

  /// <summary>Gets the association the link instantiates. Not null on a built object model.</summary>
  public Association? Association { get; }

  /// <summary>Gets whether <see cref="Source"/> sits at <see cref="Uml.Association.End1"/>, so <see cref="Role"/> is that end's role.</summary>
  public bool SourceIsEnd1 { get; }

  /// <summary>Gets the instance at <see cref="Uml.Association.End1"/>.</summary>
  public string End1Instance => SourceIsEnd1 ? Source : Target;

  /// <summary>Gets the instance at <see cref="Uml.Association.End2"/>.</summary>
  public string End2Instance => SourceIsEnd1 ? Target : Source;
}
