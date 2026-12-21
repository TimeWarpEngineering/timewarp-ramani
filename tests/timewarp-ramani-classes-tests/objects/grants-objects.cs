#region Purpose
// Object models over GrantsModel: a non-navigable part end needs no back-reference shell, a non-navigable
// End1 makes End2's navigation the full direction, and a derived attribute takes no slot.
#endregion
#region Design
// The link is declared from the whole (Permissions). The part end is still an association end: OM008 still
// asks each grant for one composite owner, but Materialize never reads the part's Role, because the
// generated PermissionGrant has no such property.
#endregion

using TimeWarp.Ramani.Classes.Examples.Grants;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Objects")]
public class GrantsObjects_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<GrantsObjects_Given_>();

  public static async Task NonNavigablePartEnd_Should_MaterializeWithoutABackReference()
  {
    ObjectModelDefinition objectModelDefinition = ObjectModel.Of(GrantsModel.Definition())
      .Instance<Role>("admin", static roleInstanceBuilder => roleInstanceBuilder
        .Slot("Name", "product.admin")
        .Link("Permissions", "read", "write"))
      .Instance<PermissionGrant>("read", static grantInstanceBuilder => grantInstanceBuilder.Slot("PermissionId", "roles.read"))
      .Instance<PermissionGrant>("write", static grantInstanceBuilder => grantInstanceBuilder.Slot("PermissionId", "roles.write"))
      .Build();

    objectModelDefinition.Diagnostics.ShouldBeEmpty();
    Role role = objectModelDefinition.Materialize<Role>("admin");
    role.Permissions.Select(static permissionGrant => permissionGrant.PermissionId).ShouldBe(["roles.read", "roles.write"]);
    role.IsProductRole.ShouldBeTrue();
    role.Aliases.ShouldBeEmpty();
    objectModelDefinition.Materialize<PermissionGrant>("read").PermissionId.ShouldBe("roles.read");
    await Task.CompletedTask;
  }

  public static async Task NonNavigableEnd1_Should_GiveTheEnd2NavigationFullRecords()
  {
    ObjectModelDefinition objectModelDefinition = ObjectModel.Of(GrantsModel.Definition())
      .Instance<Role>("admin", static roleInstanceBuilder => roleInstanceBuilder
        .Slot("Name", "product.admin")
        .Link("Permissions", "read", "write"))
      .Instance<PermissionGrant>("read", static grantInstanceBuilder => grantInstanceBuilder.Slot("PermissionId", "roles.read"))
      .Instance<PermissionGrant>("write", static grantInstanceBuilder => grantInstanceBuilder.Slot("PermissionId", "roles.write"))
      .Instance<Reviewer>("ana", static reviewerInstanceBuilder => reviewerInstanceBuilder
        .Slot("Name", "Ana")
        .Link("Reviews", "admin"))
      .Build();

    objectModelDefinition.Diagnostics.ShouldBeEmpty();
    Reviewer reviewer = objectModelDefinition.Materialize<Reviewer>("ana");
    reviewer.Reviews.Single().Permissions.Select(static permissionGrant => permissionGrant.PermissionId).ShouldBe(["roles.read", "roles.write"]);
    objectModelDefinition.Materialize<Role>("admin").Permissions.Count.ShouldBe(2);
    await Task.CompletedTask;
  }

  public static async Task OrphanPart_Should_StillFailOm008()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => ObjectModel.Of(GrantsModel.Definition())
        .Instance<PermissionGrant>("loose", static grantInstanceBuilder => grantInstanceBuilder.Slot("PermissionId", "roles.read"))
        .Build()
    );

    invalidOperationException.Message.ShouldContain("OM008");
    await Task.CompletedTask;
  }

  public static async Task SlotOnADerivedAttribute_Should_FailOm003()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => ObjectModel.Of(GrantsModel.Definition())
        .Instance<Role>("admin", static roleInstanceBuilder => roleInstanceBuilder.Slot("Name", "admin").Slot("IsProductRole", true))
        .Build()
    );

    invalidOperationException.Message.ShouldContain("OM003");
    invalidOperationException.Message.ShouldContain("'Role.IsProductRole' is derived");
    await Task.CompletedTask;
  }
}
