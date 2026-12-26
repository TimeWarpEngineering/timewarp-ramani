#region Purpose
// Failing input for a missing alt guard (IN006).
#endregion

namespace TimeWarp.Ramani.Interactions.Tests;

[TestTag("Conformance")]
public class Operands_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Operands_Given_>();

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
