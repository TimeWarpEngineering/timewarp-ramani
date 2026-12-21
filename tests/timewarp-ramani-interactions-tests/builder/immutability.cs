#region Purpose
// A built definition does not share the builder's lists, and a finished operand rejects later messages.
#endregion

using TimeWarp.Ramani.Interactions;

namespace TimeWarp.Ramani.Interactions.Tests;

[TestTag("Builder")]
public class Immutability_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Immutability_Given_>();

  public static async Task MutationAfterBuild_Should_LeaveTheDefinitionUnchanged()
  {
    InteractionBuilder interactionBuilder = Interaction.Named("frozen").Lifeline("a");
    InteractionDefinition interactionDefinition = interactionBuilder.Build();

    interactionBuilder.Lifeline("b");

    interactionDefinition.Lifelines.Count.ShouldBe(1);
    interactionDefinition.Lifelines[0].Name.ShouldBe("a");
    await Task.CompletedTask;
  }

  public static async Task MessageAfterOperand_Should_LeaveTheDefinitionUnchanged()
  {
    OperandBuilder? capturedOperandBuilder = null;
    InteractionDefinition interactionDefinition = TwoLifelines.Start()
      .Opt("once", "ready", operandBuilder =>
      {
        capturedOperandBuilder = operandBuilder;
        operandBuilder.Call("kept", "a", "b");
      })
      .Build();

    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(() => capturedOperandBuilder!.Call("late", "a", "b"));

    invalidOperationException.Message.ShouldContain("already complete");
    interactionDefinition.Messages.ShouldHaveSingleItem().Name.ShouldBe("kept");
    await Task.CompletedTask;
  }
}
