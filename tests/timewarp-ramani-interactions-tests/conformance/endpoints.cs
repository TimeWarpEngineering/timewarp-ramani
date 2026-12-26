#region Purpose
// Failing input for a message end that is not a lifeline of this interaction (IN001).
#endregion

namespace TimeWarp.Ramani.Interactions.Tests;

[TestTag("Conformance")]
public class Endpoints_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Endpoints_Given_>();

  public static async Task InvalidRootAndCollaborator_Should_ReportBothErrorsOnSeparateLines()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => TwoLifelines.Start()
        .Call("m", "a", "missingRoot")
        .Also("other", static interactionBuilder => interactionBuilder.Lifeline("a").Call("n", "a", "missingOther"))
        .Build()
    );

    string[] lines = invalidOperationException.Message.Split(Environment.NewLine);
    lines.Length.ShouldBe(2);
    lines[0].ShouldContain("'missingRoot'");
    lines[1].ShouldContain("'missingOther'");
    await Task.CompletedTask;
  }

  public static async Task UnknownReceiver_Should_FailIn001()
  {
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>
    (
      static () => TwoLifelines.Start().Call("m", "a", "missing").Build()
    );

    invalidOperationException.Message.ShouldContain("IN001");
    invalidOperationException.Message.ShouldContain("missing");
    await Task.CompletedTask;
  }

  public static async Task InvalidGate_Should_FailIn001()
  {
    Should.Throw<InvalidOperationException>(static () => TwoLifelines.Start().Gate("outside", "typo").Build())
      .Message.ShouldContain("IN001");
    Should.Throw<InvalidOperationException>(static () => TwoLifelines.Start().Gate("b").Build())
      .Message.ShouldContain("IN001");
    await Task.CompletedTask;
  }

  public static async Task UnknownScenarioNames_Should_FailBeforePlayback()
  {
    InteractionDefinition interactionDefinition = TwoLifelines.Start().Call("m", "a", "b").Build();
    Should.Throw<ArgumentException>(() => InteractionTrace.Play(interactionDefinition, new TraceScenario().Times("typo", 2))).Message.ShouldContain("typo");
    Should.Throw<ArgumentException>(() => InteractionTrace.Play(interactionDefinition, new TraceScenario().When("typo", true))).Message.ShouldContain("typo");
    await Task.CompletedTask;
  }
}
