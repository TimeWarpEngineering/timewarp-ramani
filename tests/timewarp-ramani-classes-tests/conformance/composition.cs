#region Purpose
// Failing input for the one-composite-owner rule (CM002).
#endregion

#region Design
// ManyOwners:
// One chain per type, so the generator does not report CM011 for the second fixture.
#endregion

using TimeWarp.Ramani.Classes;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Conformance")]
public class Composition_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Composition_Given_>();

  public static async Task PartOfTwoComposites_Should_FailCm002()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => ClassModel.Named("bad")
        .Class("Entry").Done()
        .Class("Batch").Done()
        .Class("Line").Done()
        .Composition("Entry", "Lines", "1..*", "Line", "Entry", "1")
        .Composition("Batch", "Items", "0..*", "Line", "Batch", "1")
        .Build()
    );

    invalidOperationException.Message.ShouldContain("CM002");
    invalidOperationException.Message.ShouldContain("Line");
    invalidOperationException.Message.ShouldContain("stricter than UML");
    await Task.CompletedTask;
  }

  public static async Task ManyOwners_Should_FailCm002()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(static () => ManyOwners.Define());

    invalidOperationException.Message.ShouldContain("CM002");
    invalidOperationException.Message.ShouldContain("Owners");
    await Task.CompletedTask;
  }

  private static class ManyOwners
  {
    public static ClassModelDefinition Define() =>
      ClassModel.Named("bad")
        .Class("Whole").Done()
        .Class("Part").Done()
        .Composition("Whole", "Parts", "*", "Part", "Owners", "*")
        .Build();
  }
}
