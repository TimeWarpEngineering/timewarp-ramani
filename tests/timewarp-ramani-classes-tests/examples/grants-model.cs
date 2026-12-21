#region Purpose
// A class model in the shape of the Role pilot (architecture task 580): a derived attribute, Property
// stereotypes on attributes and association ends, and non-navigable ends.
#endregion
#region Design
// The generator reads this chain, so the test assembly compiles what it emits. Role.IsProductRole is
// derived: the generator declares it partial and the partial record below implements it. The part end of
// the composition is non-navigable, so PermissionGrant has no Role property and needs no back-reference
// shell. Auditor.Watches is a one-way plain association: Role has no Auditors property. Reviewer.Reviews
// is the reverse one-way case: its End1 (Role.Reviewers) is non-navigable, so only End2 navigates.
// GrantsProfile extends Property only, so every Apply here is on an attribute or an association end.
#endregion

using TimeWarp.Ramani.Classes;
using static TimeWarp.Ramani.Classes.Examples.Grants.GrantsProfile;

namespace TimeWarp.Ramani.Classes.Examples.Grants;

[Profile("Grants")]
public abstract class GrantsProfile : Profile
{
  [Extends(Metaclass.Property)]
  public sealed record Column(int MaxLength = 0) : Stereotype;

  [Extends(Metaclass.Property)]
  public sealed record OwnedEnd(string? Table = null) : Stereotype;
}

public static class GrantsModel
{
  public static ClassModelDefinition Definition() =>
    ClassModel.Named("grants")
      .ApplyProfile<GrantsProfile>()
      .Class("Role", static roleClassBuilder => roleClassBuilder
        .Attribute("Name", "string", static nameAttributeBuilder => nameAttributeBuilder.Apply(new Column(MaxLength: 64)))
        .Attribute("IsProductRole", "bool", static flagAttributeBuilder => flagAttributeBuilder.Derived())
        .Attribute("Aliases", "string", "0..*", static aliasesAttributeBuilder => aliasesAttributeBuilder.Apply(new Column())))
      .Class("PermissionGrant", static grantClassBuilder => grantClassBuilder
        .Attribute("PermissionId", "string", static idAttributeBuilder => idAttributeBuilder.Apply(new Column(MaxLength: 128))))
      .Class("Auditor", static auditorClassBuilder => auditorClassBuilder
        .Attribute("Name", "string"))
      .Class("Reviewer", static reviewerClassBuilder => reviewerClassBuilder
        .Attribute("Name", "string"))
      .Composition
      (
        "Role", "Permissions", "0..*",
        "PermissionGrant", "Role", "1",
        wholeEnd: static associationEndBuilder => associationEndBuilder.Apply(new OwnedEnd(Table: "role_permissions")),
        partEnd: static associationEndBuilder => associationEndBuilder.NonNavigable()
      )
      .Association("Auditor", "Watches", "0..*", "Role", "Auditors", "0..*", end2: static associationEndBuilder => associationEndBuilder.NonNavigable())
      .Association("Role", "Reviewers", "0..*", "Reviewer", "Reviews", "0..*", end1: static associationEndBuilder => associationEndBuilder.NonNavigable())
      .Build();
}

public partial record Role
{
  public partial bool IsProductRole => Name.StartsWith("product.", StringComparison.Ordinal);
}
