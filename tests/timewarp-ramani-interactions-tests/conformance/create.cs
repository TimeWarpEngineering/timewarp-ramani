#region Purpose
// Failing input for a create message that is not the first event on its lifeline (IN004).
#endregion

namespace TimeWarp.Ramani.Interactions.Tests;

[TestTag("Conformance")]
public class Create_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Create_Given_>();

  public static async Task CreateAfterAnotherEvent_Should_FailIn004()
  {
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => TwoLifelines.Start()
        .Call("early", "a", "b")
        .Create("birth", "a", "b")
        .Build()
    );

    exception.Message.ShouldContain("IN004");
    exception.Message.ShouldContain("birth");
    exception.Message.ShouldContain("b");
    await Task.CompletedTask;
  }

  public static async Task CreateInEachAltOperand_Should_Build()
  {
    InteractionDefinition definition = Interaction.Named("births")
      .Lifeline("a")
      .Lifeline("b")
      .Alt("choice", static alt => alt
        .Operand("left", "p", static left => left.Create("born", "a", "b"))
        .Operand("right", "q", static right => right.Create("made", "a", "b")))
      .Build();

    definition.Diagnostics.ShouldBeEmpty();
    await Task.CompletedTask;
  }
}
