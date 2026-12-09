#region Purpose
// A class model that applies DomainProfile to every element kind a first-cut profile reaches.
#endregion
#region Design
// The generator reads this chain too, so the applications must be well formed: every stereotype's profile
// is applied, every tag is a constant, and each stereotype extends the metaclass it is applied to.
// Role carries two stereotypes; only «AggregateRoot» has tags, and Persistence and Audited are given while
// Schema keeps its default.
#endregion

using TimeWarp.Ramani.Classes;
using static TimeWarp.Ramani.Classes.Examples.Profiles.DomainProfile;

namespace TimeWarp.Ramani.Classes.Examples.Profiles;

public static class RolesModel
{
  public static ClassModelDefinition Definition() =>
    ClassModel.Named("roles")
      .ApplyProfile<DomainProfile>()
      .Enumeration("Scope", static scope => scope
        .Literal("Tenant")
        .Literal("Platform")
        .Apply(new Lookup(Size: 2)))
      .Abstract("Principal", static principal => principal
        .Attribute("Name", "string"))
      .Class("Role", static role => role
        .Attribute("Code", "string")
        .Attribute("Scope", "Scope")
        .Apply(new AggregateRoot("roles", Persistence: Persistence.View, Audited: true))
        .Apply(new ValueObject()))
      .Class("Grant", static grant => grant
        .Attribute("Permission", "string")
        .Apply(new ValueObject()))
      .Composition("Role", "Grants", "0..*", "Grant", "Role", "1", static grants => grants.Apply(new Owned()))
      .Generalization("Role", "Principal", static generalization => generalization.Apply(new Specializes()))
      .Build();
}
