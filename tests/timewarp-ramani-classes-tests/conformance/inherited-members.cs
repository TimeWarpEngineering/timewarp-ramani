#region Purpose
// Failing input for inherited member names (CM007): a specific class may not reuse an attribute or
// role name that a general declares.
#endregion

#region Design
// RedeclaredAttribute:
// One chain per type, so the generator does not report CM011 for the second fixture.
#endregion

using TimeWarp.Ramani.Classes;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Conformance")]
public class InheritedMembers_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<InheritedMembers_Given_>();

  public static async Task RedeclaredAttribute_Should_FailCm007()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(static () => RedeclaredAttribute.Define());

    invalidOperationException.Message.ShouldContain("CM007");
    invalidOperationException.Message.ShouldContain("'Child' redeclares 'Name', which it inherits from 'Base'");
    await Task.CompletedTask;
  }

  public static async Task RedeclaredRole_Should_FailCm007()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(static () => RedeclaredRole.Define());

    invalidOperationException.Message.ShouldContain("CM007");
    invalidOperationException.Message.ShouldContain("'Child' redeclares 'Owner', which it inherits from 'Base'");
    await Task.CompletedTask;
  }

  public static async Task AttributeOverInheritedRole_Should_FailCm007()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(static () => AttributeOverRole.Define());

    invalidOperationException.Message.ShouldContain("'Child' redeclares 'Owner', which it inherits from 'Base'");
    await Task.CompletedTask;
  }

  public static async Task RedeclaredFromGrandparent_Should_FailCm007()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(static () => RedeclaredFromGrandparent.Define());

    invalidOperationException.Message.ShouldContain("'Leaf' redeclares 'Code', which it inherits from 'Root'");
    await Task.CompletedTask;
  }

  private static class RedeclaredAttribute
  {
    public static ClassModelDefinition Define() =>
      ClassModel.Named("bad")
        .Class("Base", static generalClassBuilder => generalClassBuilder.Attribute("Name", "string", "0..1"))
        .Class("Child", static specificClassBuilder => specificClassBuilder.Attribute("Name", "string", "0..1"))
        .Generalization("Child", "Base")
        .Build();
  }

  private static class RedeclaredRole
  {
    public static ClassModelDefinition Define() =>
      ClassModel.Named("bad")
        .Class("Holder").Done()
        .Class("Base").Done()
        .Class("Child").Done()
        .Generalization("Child", "Base")
        .Association("Base", "Owner", "0..1", "Holder", "Bases", "0..*")
        .Association("Child", "Owner", "0..1", "Holder", "Children", "0..*")
        .Build();
  }

  private static class AttributeOverRole
  {
    public static ClassModelDefinition Define() =>
      ClassModel.Named("bad")
        .Class("Holder").Done()
        .Class("Base").Done()
        .Class("Child", static specificClassBuilder => specificClassBuilder.Attribute("Owner", "string", "0..1"))
        .Generalization("Child", "Base")
        .Association("Base", "Owner", "0..1", "Holder", "Bases", "0..*")
        .Build();
  }

  private static class RedeclaredFromGrandparent
  {
    public static ClassModelDefinition Define() =>
      ClassModel.Named("bad")
        .Class("Root", static rootClassBuilder => rootClassBuilder.Attribute("Code", "string"))
        .Class("Middle").Done()
        .Class("Leaf", static leafClassBuilder => leafClassBuilder.Attribute("Code", "string"))
        .Generalization("Middle", "Root")
        .Generalization("Leaf", "Middle")
        .Build();
  }
}
