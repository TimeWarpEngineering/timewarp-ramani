#region Purpose
// Failing inputs for overlapping operands (IN005) and a missing alt guard (IN006).
#endregion

namespace TimeWarp.Ramani.Interactions.Tests;

[TestTag("Conformance")]
public class Operands_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Operands_Given_>();

  public static async Task SharedMessage_Should_FailIn005()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => TwoLifelines.Start()
        .Call("m", "a", "b")
        .Alt("choice", static altFragmentBuilder => altFragmentBuilder
          .Operand("left", "p", static leftOperandBuilder => leftOperandBuilder.Cover("m"))
          .Operand("right", "q", static rightOperandBuilder => rightOperandBuilder.Cover("m")))
        .Build()
    );

    invalidOperationException.Message.ShouldContain("IN005");
    invalidOperationException.Message.ShouldContain("m");
    await Task.CompletedTask;
  }

  public static async Task AltWithoutGuard_Should_FailIn006()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => TwoLifelines.Start()
        .Alt("choice", static altFragmentBuilder => altFragmentBuilder
          .Operand("left", null, static leftOperandBuilder => leftOperandBuilder.Call("m", "a", "b")))
        .Build()
    );

    invalidOperationException.Message.ShouldContain("IN006");
    invalidOperationException.Message.ShouldContain("left");
    await Task.CompletedTask;
  }
}
