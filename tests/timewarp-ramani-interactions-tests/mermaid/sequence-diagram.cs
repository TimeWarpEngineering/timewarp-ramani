#region Purpose
// Mermaid sequenceDiagram fixtures and the activation rules for callbacks and fragment operands.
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
      .Call("c1", "user", "service")
      .Call("c2", "service", "child")
      .Call("c3", "child", "service")
      .Reply("r3", "service", "child", "c3")
      .Reply("r2", "child", "service", "c2")
      .Reply("r1", "service", "user", "c1")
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

  public static async Task Callback_Should_StackASecondActivation()
  {
    string text = SequenceDiagram.Emit(Callback());
    ActivationBalance.Require(text);
    text.ShouldContain("c->>b: c3\n    activate b\n    b-->>c: r3\n    deactivate b");
    text.ShouldContain("b-->>a: r1\n    deactivate b");
    CountOf(text, "    activate b\n").ShouldBe(2);
    CountOf(text, "    deactivate b\n").ShouldBe(2);
    await Task.CompletedTask;
  }

  public static async Task SequentialOperands_Should_KeepABarAcrossTheBoundary()
  {
    foreach (InteractionOperator @operator in new[] { InteractionOperator.Seq, InteractionOperator.Strict, InteractionOperator.Par })
    {
      string text = SequenceDiagram.Emit(Span(@operator));
      ActivationBalance.Require(text);
      int activate = text.IndexOf("activate b", StringComparison.Ordinal);
      int reply = text.IndexOf("b-->>a: r1", StringComparison.Ordinal);
      int deactivate = text.IndexOf("deactivate b", StringComparison.Ordinal);
      activate.ShouldBeGreaterThan(-1);
      reply.ShouldBeGreaterThan(activate);
      deactivate.ShouldBeGreaterThan(reply);
    }

    await Task.CompletedTask;
  }

  public static async Task AlternativeOperands_Should_RestoreTheEntryCounts()
  {
    foreach (InteractionOperator @operator in new[] { InteractionOperator.Alt, InteractionOperator.Critical })
    {
      string text = SequenceDiagram.Emit(Span(@operator));
      ActivationBalance.Require(text);
      int activate = text.IndexOf("activate b", StringComparison.Ordinal);
      int deactivate = text.IndexOf("deactivate b", StringComparison.Ordinal);
      int reply = text.IndexOf("b-->>a: r1", StringComparison.Ordinal);
      activate.ShouldBeGreaterThan(-1);
      deactivate.ShouldBeGreaterThan(activate);
      reply.ShouldBeGreaterThan(deactivate);
      CountOf(text, "deactivate b").ShouldBe(1);
    }

    await Task.CompletedTask;
  }

  private static int CountOf(string text, string value)
  {
    int count = 0;
    int index = 0;
    while (true)
    {
      index = text.IndexOf(value, index, StringComparison.Ordinal);
      if (index < 0)
      {
        return count;
      }

      count++;
      index += value.Length;
    }
  }

  private static InteractionDefinition Callback() =>
    Interaction.Named("nested")
      .Lifeline("a")
      .Lifeline("b")
      .Lifeline("c")
      .Call("c1", "a", "b")
      .Call("c2", "b", "c")
      .Call("c3", "c", "b")
      .Reply("r3", "b", "c", "c3")
      .Reply("r2", "c", "b", "c2")
      .Reply("r1", "b", "a", "c1")
      .Build();

  private static InteractionDefinition Span(InteractionOperator @operator)
  {
    string? firstGuard = Guard(@operator, first: true);
    string? secondGuard = Guard(@operator, first: false);
    return Interaction.Named("span")
      .Lifeline("a")
      .Lifeline("b")
      .Fragment(@operator, "boundary", boundary => boundary
        .Operand("first", firstGuard, static first => first.Call("c1", "a", "b"))
        .Operand("second", secondGuard, static second => second.Reply("r1", "b", "a", "c1")))
      .Build();
  }

  private static string? Guard(InteractionOperator @operator, bool first) =>
    @operator is InteractionOperator.Alt or InteractionOperator.Opt or InteractionOperator.Break
      ? first ? "yes" : "no"
      : null;
}
