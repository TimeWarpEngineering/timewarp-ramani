#region Purpose
// Failing input for acyclic generalization (CM003).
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
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => ClassModel.Named("bad")
        .Class("Alpha").Done()
        .Class("Beta").Done()
        .Generalization("Alpha", "Beta")
        .Generalization("Beta", "Alpha")
        .Build()
    );

    exception.Message.ShouldContain("CM003");
    await Task.CompletedTask;
  }
}
