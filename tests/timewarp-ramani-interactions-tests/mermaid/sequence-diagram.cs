#region Purpose
// Mermaid sequenceDiagram fixtures for the posting flow and the operator arrows.
#endregion

using TimeWarp.Ramani.Interactions.Examples;
using TimeWarp.Ramani.Interactions.Uml;

namespace TimeWarp.Ramani.Interactions.Tests;

[TestTag("Mermaid")]
public class SequenceDiagram_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<SequenceDiagram_Given_>();

  public static async Task Posting_Should_MatchTheFixture()
  {
    await TextFixture.Match(SequenceDiagram.Emit(PostingFlow.Definition()), "posting");
  }

  public static async Task Operators_Should_MatchTheFixture()
  {
    InteractionDefinition definition = Interaction.Named("Coverage")
      .Actor("user")
      .Participant("service")
      .Participant("child")
      .Create("birth", "service", "child")
      .Call("start", "user", "service")
      .Reply("started", "service", "user", "start")
      .Opt("extra", "needsWork", static extra => extra.Signal("go", "service", "child"))
      .Loop("retry", 0, 2, "failed", static retry => retry.Call("again", "user", "service"))
      .Par("sides", static sides => sides
        .Operand("left", "one", static left => left.Signal("left", "service", "user"))
        .Operand("right", "two", static right => right.Signal("right", "service", "child")))
      .Alt("route", static route => route
        .Operand("yes", "ok", static yes => yes.Signal("goYes", "user", "service"))
        .Else("other", static other => other.Signal("goNo", "user", "child")))
      .Break("stop", "halted", static stop => stop.Signal("halt", "service", "user"))
      .Critical("region", static region => region
        .Operand("hold", "locked", static hold => hold.Call("update", "service", "child"))
        .Operand("timeout", "expired", static timeout => timeout.Signal("giveUp", "service", "user")))
      .Fragment(InteractionOperator.Neg, "forbidden", static forbidden => forbidden
        .Operand("no", "never", static no => no
          .Signal("bad", "user", "service")
          .Signal("worse", "service", "child")))
      .Lost("vanish", "user")
      .Found("appear", "service")
      .Gate("outside", "vanish")
      .Delete("drop", "service", "child")
      .Use("step", "Check", "child", "user", "service")
      .Also("Check", static check => check.Lifeline("user").Lifeline("service").Signal("ping", "user", "service"))
      .Build();

    await TextFixture.Match(SequenceDiagram.Emit(definition), "coverage");
  }

  public static async Task FoundAndLostNames_Should_StayOffADeclaredLifeline()
  {
    InteractionDefinition definition = Interaction.Named("ends")
      .Lifeline("Found")
      .Lifeline("Lost")
      .Lifeline("b")
      .Found("f", "b")
      .Lost("g", "b")
      .Build();

    string text = SequenceDiagram.Emit(definition);
    ActivationBalance.Require(text);
    text.ShouldContain("participant Found");
    text.ShouldContain("participant Lost");
    text.ShouldContain("participant [found] as found");
    text.ShouldContain("participant [lost] as lost");
    text.ShouldContain("[found]-)b: f");
    text.ShouldContain("b-x[lost]: g");
    text.ShouldNotContain("Found-)b");
    text.ShouldNotContain("b-xLost:");
    await Task.CompletedTask;
  }
}
