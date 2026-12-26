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
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => Interaction.Named("Post").Lifeline("a").Use("step", "Missing", "a").Build()
    );

    invalidOperationException.Message.ShouldContain("IN008");
    invalidOperationException.Message.ShouldContain("Missing");
    await Task.CompletedTask;
  }

  public static async Task Cycle_Should_FailIn008()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => Interaction.Named("Post")
        .Lifeline("a")
        .Use("step", "Check", "a")
        .Also("Check", static checkInteractionBuilder => checkInteractionBuilder.Lifeline("a").Use("back", "Post", "a"))
        .Build()
    );

    invalidOperationException.Message.ShouldContain("IN008");
    invalidOperationException.Message.ShouldContain("cycle");
    await Task.CompletedTask;
  }

  public static async Task Collaborator_Should_InlineWhenPlayed()
  {
    InteractionDefinition interactionDefinition = Interaction.Named("Post")
      .Lifeline("a")
      .Lifeline("b")
      .Use("step", "Check", "a", "b")
      .Also("Check", static checkInteractionBuilder => checkInteractionBuilder.Lifeline("a").Lifeline("b").Call("look", "a", "b"))
      .Build();

    IReadOnlyList<string> trace = InteractionTrace.Play(interactionDefinition, new TraceScenario());

    DefinitionValidator.Validate(interactionDefinition).ShouldBeEmpty();
    trace.ShouldBe(["look"]);
    await Task.CompletedTask;
  }
}
