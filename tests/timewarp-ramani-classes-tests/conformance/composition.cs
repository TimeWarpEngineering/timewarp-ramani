#region Purpose
// Failing input for the one-composite-owner rule (CM002).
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
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => ClassModel.Named("bad")
        .Class("Entry").Done()
        .Class("Batch").Done()
        .Class("Line").Done()
        .Composition("Entry", "Lines", "1..*", "Line", "Entry", "1")
        .Composition("Batch", "Items", "0..*", "Line", "Batch", "1")
        .Build()
    );

    exception.Message.ShouldContain("CM002");
    exception.Message.ShouldContain("Line");
    await Task.CompletedTask;
  }
}
