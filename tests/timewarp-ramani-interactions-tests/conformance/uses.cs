#region Purpose
// Failing inputs for an InteractionUse that names a missing interaction or a cycle (IN008).
#endregion

namespace TimeWarp.Ramani.Interactions.Tests;

[TestTag("Conformance")]
public class Uses_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Uses_Given_>();

  public static async Task MissingTarget_Should_FailIn008()
  {
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => Interaction.Named("Post").Lifeline("a").Use("step", "Missing", "a").Build()
    );

    exception.Message.ShouldContain("IN008");
    exception.Message.ShouldContain("Missing");
    await Task.CompletedTask;
  }

  public static async Task Cycle_Should_FailIn008()
  {
    InvalidOperationException exception = Should.Throw<InvalidOperationException>
    (
      static () => Interaction.Named("Post")
        .Lifeline("a")
        .Use("step", "Check", "a")
        .Also("Check", static check => check.Lifeline("a").Use("back", "Post", "a"))
        .Build()
    );

    exception.Message.ShouldContain("IN008");
    exception.Message.ShouldContain("cycle");
    await Task.CompletedTask;
  }

  public static async Task Collaborator_Should_InlineWhenPlayed()
  {
    InteractionDefinition definition = Interaction.Named("Post")
      .Lifeline("a")
      .Lifeline("b")
      .Use("step", "Check", "a", "b")
      .Also("Check", static check => check.Lifeline("a").Lifeline("b").Call("look", "a", "b"))
      .Build();

    IReadOnlyList<string> trace = InteractionTrace.Play(definition, new TraceScenario());

    trace.ShouldBe(["look"]);
    await Task.CompletedTask;
  }
}
