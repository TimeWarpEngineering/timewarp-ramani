#region Purpose
// Failing input for a lifeline whose class is not in the bound class model (IN009).
#endregion

using TimeWarp.Ramani.Classes;

namespace TimeWarp.Ramani.Interactions.Tests;

[TestTag("Conformance")]
public class LifelineType_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<LifelineType_Given_>();

  public static async Task UnknownClass_Should_FailIn009()
  {
    ClassModelDefinition model = ClassModel.Named("ledger").Class("JournalEntry").Done().Build();

    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      () => Interaction.Named("typed").BoundTo(model).Lifeline("journal", "Missing").Build()
    );

    exception.Message.ShouldContain("IN009");
    exception.Message.ShouldContain("Missing");
    await Task.CompletedTask;
  }

  public static async Task TypedLifelineWithoutAModel_Should_FailIn009()
  {
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => Interaction.Named("typed").Lifeline("journal", "JournalEntry").Build()
    );

    exception.Message.ShouldContain("IN009");
    exception.Message.ShouldContain("no bound class model");
    await Task.CompletedTask;
  }
}
