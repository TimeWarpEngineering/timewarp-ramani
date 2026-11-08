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
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => TwoLifelines.Start()
        .Delete("drop", "a", "b")
        .Call("late", "a", "b")
        .Build()
    );

    exception.Message.ShouldContain("IN003");
    exception.Message.ShouldContain("b");
    exception.Message.ShouldContain("late");
    await Task.CompletedTask;
  }

  public static async Task DeleteInOneAltOperand_Should_AllowAMessageInTheOther()
  {
    InteractionDefinition definition = TwoLifelines.Start()
      .Alt("choice", static alt => alt
        .Operand("left", "p", static left => left.Delete("drop", "a", "b"))
        .Operand("right", "q", static right => right.Signal("ping", "a", "b")))
      .Build();

    definition.Diagnostics.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task DeleteThenMessageInOneOperand_Should_FailIn003()
  {
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => TwoLifelines.Start()
        .Alt("choice", static alt => alt
          .Operand("left", "p", static left => left
            .Delete("drop", "a", "b")
            .Signal("late", "a", "b"))
          .Operand("right", "q", static right => right.Signal("other", "a", "b")))
        .Build()
    );

    exception.Message.ShouldContain("IN003");
    exception.Message.ShouldContain("late");
    await Task.CompletedTask;
  }

  public static async Task DeleteInOneOperand_Should_RejectALaterTopLevelMessage()
  {
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => TwoLifelines.Start()
        .Alt("choice", static alt => alt
          .Operand("left", "p", static left => left.Delete("drop", "a", "b"))
          .Operand("right", "q", static right => right.Signal("ping", "a", "b")))
        .Signal("after", "a", "b")
        .Build()
    );

    exception.Message.ShouldContain("IN003");
    exception.Message.ShouldContain("after");
    await Task.CompletedTask;
  }
}
