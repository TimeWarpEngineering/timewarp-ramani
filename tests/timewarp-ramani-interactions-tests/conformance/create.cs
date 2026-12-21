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
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => TwoLifelines.Start()
        .Call("early", "a", "b")
        .Create("birth", "a", "b")
        .Build()
    );

    invalidOperationException.Message.ShouldContain("IN004");
    invalidOperationException.Message.ShouldContain("birth");
    invalidOperationException.Message.ShouldContain("b");
    await Task.CompletedTask;
  }

  public static async Task CreateInEachAltOperand_Should_Build()
  {
    InteractionDefinition interactionDefinition = Interaction.Named("births")
      .Lifeline("a")
      .Lifeline("b")
      .Alt("choice", static altFragmentBuilder => altFragmentBuilder
        .Operand("left", "p", static leftOperandBuilder => leftOperandBuilder.Create("born", "a", "b"))
        .Operand("right", "q", static rightOperandBuilder => rightOperandBuilder.Create("made", "a", "b")))
      .Build();

    interactionDefinition.Diagnostics.ShouldBeEmpty();
    await Task.CompletedTask;
  }
}
