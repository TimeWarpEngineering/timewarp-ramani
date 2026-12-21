#region Purpose
// A break stops the operand that encloses it, and an alt or opt does not stop the interaction.
#endregion

using TimeWarp.Ramani.Interactions;

namespace TimeWarp.Ramani.Interactions.Tests;

[TestTag("Traces")]
public class BreakTrace_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<BreakTrace_Given_>();

  public static async Task BreakInsideAlt_Should_StopTheOperandAndContinueAfter()
  {
    InteractionDefinition interactionDefinition = TwoLifelines.Start("break")
      .Alt("choice", static altFragmentBuilder => altFragmentBuilder
        .Operand("yes", "taken", static yesOperandBuilder => yesOperandBuilder
          .Break("stop", "halt", static stopOperandBuilder => stopOperandBuilder.Signal("halted", "a", "b"))
          .Signal("skipped", "a", "b"))
        .Else("no", static noOperandBuilder => noOperandBuilder.Signal("other", "a", "b")))
      .Signal("after", "a", "b")
      .Build();

    IReadOnlyList<string> trace = InteractionTrace.Play
    (
      interactionDefinition,
      new TraceScenario().When("yes", true).When("stop", true)
    );

    trace.ShouldBe(["halted", "after"]);
    await Task.CompletedTask;
  }

  public static async Task BreakInsideOpt_Should_StopTheOperandAndContinueAfter()
  {
    InteractionDefinition interactionDefinition = TwoLifelines.Start("break")
      .Opt("maybe", "on", static maybeOperandBuilder => maybeOperandBuilder
        .Break("stop", "halt", static stopOperandBuilder => stopOperandBuilder.Signal("halted", "a", "b"))
        .Signal("skipped", "a", "b"))
      .Signal("after", "a", "b")
      .Build();

    IReadOnlyList<string> trace = InteractionTrace.Play
    (
      interactionDefinition,
      new TraceScenario().When("maybe", true).When("stop", true)
    );

    trace.ShouldBe(["halted", "after"]);
    await Task.CompletedTask;
  }

  public static async Task BreakAtTheTop_Should_StopTheRestOfTheInteraction()
  {
    InteractionDefinition interactionDefinition = TwoLifelines.Start("break")
      .Break("stop", "halt", static stopOperandBuilder => stopOperandBuilder.Signal("halted", "a", "b"))
      .Signal("after", "a", "b")
      .Build();

    IReadOnlyList<string> trace = InteractionTrace.Play(interactionDefinition, new TraceScenario().When("stop", true));

    trace.ShouldBe(["halted"]);
    await Task.CompletedTask;
  }
}
