#region Purpose
// Failing input for acyclic generalization (CM003).
#endregion

#region Design
// TwoGenerals:
// One chain per type, so the generator does not report CM011 for the second fixture.
#endregion

using TimeWarp.Ramani.Classes;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Conformance")]
public class Generalization_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Generalization_Given_>();

  public static async Task Cycle_Should_FailCm003()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => ClassModel.Named("bad")
        .Class("Alpha").Done()
        .Class("Beta").Done()
        .Generalization("Alpha", "Beta")
        .Generalization("Beta", "Alpha")
        .Build()
    );

    invalidOperationException.Message.ShouldContain("CM003");
    await Task.CompletedTask;
  }

  public static async Task TwoGenerals_Should_FailCm006()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(static () => TwoGenerals.Define());

    invalidOperationException.Message.ShouldContain("CM006");
    invalidOperationException.Message.ShouldNotContain("CM003");
    await Task.CompletedTask;
  }

  private static class TwoGenerals
  {
    public static ClassModelDefinition Define() =>
      ClassModel.Named("bad")
        .Class("Child").Done()
        .Class("Left").Done()
        .Class("Right").Done()
        .Generalization("Child", "Left")
        .Generalization("Child", "Right")
        .Build();
  }
}
