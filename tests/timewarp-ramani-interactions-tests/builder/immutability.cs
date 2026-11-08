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
    InteractionBuilder builder = Interaction.Named("frozen").Lifeline("a");
    InteractionDefinition definition = builder.Build();

    builder.Lifeline("b");

    definition.Lifelines.Count.ShouldBe(1);
    definition.Lifelines[0].Name.ShouldBe("a");
    await Task.CompletedTask;
  }

  public static async Task MessageAfterOperand_Should_LeaveTheDefinitionUnchanged()
  {
    OperandBuilder? captured = null;
    InteractionDefinition definition = TwoLifelines.Start()
      .Opt("once", "ready", operand =>
      {
        captured = operand;
        operand.Call("kept", "a", "b");
      })
      .Build();

    InvalidOperationException exception = Should.Throw<InvalidOperationException>(() => captured!.Call("late", "a", "b"));

    exception.Message.ShouldContain("already complete");
    definition.Messages.ShouldHaveSingleItem().Name.ShouldBe("kept");
    await Task.CompletedTask;
  }
}
