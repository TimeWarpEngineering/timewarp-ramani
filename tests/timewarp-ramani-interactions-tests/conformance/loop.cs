#region Purpose
// Failing input for loop bounds whose maximum is below the minimum (IN007).
#endregion

namespace TimeWarp.Ramani.Interactions.Tests;

[TestTag("Conformance")]
public class Loop_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Loop_Given_>();

  public static async Task MaximumBelowMinimum_Should_FailIn007()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => TwoLifelines.Start()
        .Loop("spin", 3, 1, "again", static bodyOperandBuilder => bodyOperandBuilder.Call("m", "a", "b"))
        .Build()
    );

    invalidOperationException.Message.ShouldContain("IN007");
    invalidOperationException.Message.ShouldContain("spin");
    await Task.CompletedTask;
  }

  public static async Task CountInsideBounds_Should_RepeatTheBody()
  {
    InteractionDefinition interactionDefinition = TwoLifelines.Start()
      .Loop("spin", 0, 2, "again", static bodyOperandBuilder => bodyOperandBuilder.Call("m", "a", "b"))
      .Build();

    IReadOnlyList<string> trace = InteractionTrace.Play(interactionDefinition, new TraceScenario().Times("spin", 2));

    trace.ShouldBe(["m", "m"]);
    await Task.CompletedTask;
  }
}
