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
    ClassModelDefinition classModelDefinition = ClassModel.Named("ledger").Class("JournalEntry").Done().Build();

    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      () => Interaction.Named("typed").BoundTo(classModelDefinition).Lifeline("journal", "Missing").Build()
    );

    invalidOperationException.Message.ShouldContain("IN009");
    invalidOperationException.Message.ShouldContain("Missing");
    await Task.CompletedTask;
  }

  public static async Task TypedLifelineWithoutAModel_Should_FailIn009()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => Interaction.Named("typed").Lifeline("journal", "JournalEntry").Build()
    );

    invalidOperationException.Message.ShouldContain("IN009");
    invalidOperationException.Message.ShouldContain("no bound class model");
    await Task.CompletedTask;
  }
}
