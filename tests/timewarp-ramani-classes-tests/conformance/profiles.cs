#region Purpose
// Failing input for the profile rules: CM013, CM014 and CM016. Build throws each id.
#endregion
#region Design
// Each failing chain starts from a builder variable, so the generator does not read it as one chain and
// needs no severity override; the run-time throw is the test. The in-process driver asserts the generator
// side of the same ids. RequiredMet is well-formed and stays one chain. One chain per type, so the
// generator does not report CM011.
#endregion

using TimeWarp.Ramani.Classes;
using TimeWarp.Ramani.Classes.Examples.Profiles;
using static TimeWarp.Ramani.Classes.Examples.Profiles.DomainProfile;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Conformance")]
public class Profiles_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Profiles_Given_>();

  public static async Task WrongMetaclass_Should_FailCm013()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(static () => WrongMetaclass.Define());

    invalidOperationException.Message.ShouldContain("CM013");
    invalidOperationException.Message.ShouldContain("«Lookup» extends Enumeration");
    invalidOperationException.Message.ShouldContain("class 'Role'");
    await Task.CompletedTask;
  }

  public static async Task MissingRequiredStereotype_Should_FailCm014()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(static () => MissingRequired.Define());

    invalidOperationException.Message.ShouldContain("CM014");
    invalidOperationException.Message.ShouldContain("class 'Loose'");
    invalidOperationException.Message.ShouldContain("«Kind»");
    await Task.CompletedTask;
  }

  public static async Task SpecializationOfRequired_Should_Pass()
  {
    ClassModelDefinition classModelDefinition = RequiredMet.Define();

    classModelDefinition.Diagnostics.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task ProfileNotApplied_Should_FailCm016()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(static () => NotApplied.Define());

    invalidOperationException.Message.ShouldContain("CM016");
    invalidOperationException.Message.ShouldContain("ApplyProfile<DomainProfile>()");
    await Task.CompletedTask;
  }

  public static async Task StereotypeOutsideAProfile_Should_FailCm016()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(static () => Orphaned.Define());

    invalidOperationException.Message.ShouldContain("CM016");
    invalidOperationException.Message.ShouldContain("not owned by a profile");
    await Task.CompletedTask;
  }

  private static class WrongMetaclass
  {
    public static ClassModelDefinition Define()
    {
      ClassModelBuilder classModelBuilder = ClassModel.Named("wrong").ApplyProfile<DomainProfile>();
      return classModelBuilder
        .Class("Role", static roleClassBuilder => roleClassBuilder.Apply(new Lookup(3)))
        .Build();
    }
  }

  private static class MissingRequired
  {
    public static ClassModelDefinition Define()
    {
      ClassModelBuilder classModelBuilder = ClassModel.Named("missing").ApplyProfile<StrictProfile>();
      return classModelBuilder
        .Class("Box", static boxClassBuilder => boxClassBuilder.Apply(new StrictProfile.Thing()))
        .Class("Loose", static looseClassBuilder => looseClassBuilder.Attribute("Name", "string"))
        .Build();
    }
  }

  private static class RequiredMet
  {
    public static ClassModelDefinition Define() =>
      ClassModel.Named("met")
        .ApplyProfile<StrictProfile>()
        .Class("Box", static boxClassBuilder => boxClassBuilder.Apply(new StrictProfile.Thing()))
        .Build();
  }

  private static class NotApplied
  {
    public static ClassModelDefinition Define()
    {
      ClassModelBuilder classModelBuilder = ClassModel.Named("unapplied");
      return classModelBuilder
        .Class("Role", static roleClassBuilder => roleClassBuilder.Apply(new ValueObject()))
        .Build();
    }
  }

  private static class Orphaned
  {
    public static ClassModelDefinition Define()
    {
      ClassModelBuilder classModelBuilder = ClassModel.Named("orphaned");
      return classModelBuilder
        .Class("Role", static roleClassBuilder => roleClassBuilder.Apply(new Unowned()))
        .Build();
    }
  }
}

[Extends(Metaclass.Class)]
public sealed record Unowned : Stereotype;
