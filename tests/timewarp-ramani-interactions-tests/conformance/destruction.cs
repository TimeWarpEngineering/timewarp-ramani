#region Purpose
// Failing input for a message to a lifeline after its destruction (IN003).
#endregion

namespace TimeWarp.Ramani.Interactions.Tests;

[TestTag("Conformance")]
public class Destruction_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Destruction_Given_>();

  public static async Task MessageAfterDelete_Should_FailIn003()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => TwoLifelines.Start()
        .Delete("drop", "a", "b")
        .Call("late", "a", "b")
        .Build()
    );

    invalidOperationException.Message.ShouldContain("IN003");
    invalidOperationException.Message.ShouldContain("b");
    invalidOperationException.Message.ShouldContain("late");
    await Task.CompletedTask;
  }

  public static async Task DeleteInOneAltOperand_Should_AllowAMessageInTheOther()
  {
    InteractionDefinition interactionDefinition = TwoLifelines.Start()
      .Alt("choice", static altFragmentBuilder => altFragmentBuilder
        .Operand("left", "p", static leftOperandBuilder => leftOperandBuilder.Delete("drop", "a", "b"))
        .Operand("right", "q", static rightOperandBuilder => rightOperandBuilder.Signal("ping", "a", "b")))
      .Build();

    interactionDefinition.Diagnostics.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task DeleteThenMessageInOneOperand_Should_FailIn003()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => TwoLifelines.Start()
        .Alt("choice", static altFragmentBuilder => altFragmentBuilder
          .Operand("left", "p", static leftOperandBuilder => leftOperandBuilder
            .Delete("drop", "a", "b")
            .Signal("late", "a", "b"))
          .Operand("right", "q", static rightOperandBuilder => rightOperandBuilder.Signal("other", "a", "b")))
        .Build()
    );

    invalidOperationException.Message.ShouldContain("IN003");
    invalidOperationException.Message.ShouldContain("late");
    await Task.CompletedTask;
  }

  public static async Task DeleteInOneOperand_Should_RejectALaterTopLevelMessage()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => TwoLifelines.Start()
        .Alt("choice", static altFragmentBuilder => altFragmentBuilder
          .Operand("left", "p", static leftOperandBuilder => leftOperandBuilder.Delete("drop", "a", "b"))
          .Operand("right", "q", static rightOperandBuilder => rightOperandBuilder.Signal("ping", "a", "b")))
        .Signal("after", "a", "b")
        .Build()
    );

    invalidOperationException.Message.ShouldContain("IN003");
    invalidOperationException.Message.ShouldContain("after");
    await Task.CompletedTask;
  }
}
