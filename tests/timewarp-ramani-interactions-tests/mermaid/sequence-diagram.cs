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
    await TextFixture.Match(SequenceDiagram.Emit(OperatorCoverage.Definition()), "coverage");
  }

  public static async Task FoundAndLostNames_Should_StayOffADeclaredLifeline()
  {
    InteractionDefinition interactionDefinition = Interaction.Named("ends")
      .Lifeline("Found")
      .Lifeline("Lost")
      .Lifeline("b")
      .Found("f", "b")
      .Lost("g", "b")
      .Build();

    string text = SequenceDiagram.Emit(interactionDefinition);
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
    foreach (InteractionOperator interactionOperator in new[] { InteractionOperator.Seq, InteractionOperator.Strict, InteractionOperator.Par })
    {
      string text = SequenceDiagram.Emit(Span(interactionOperator));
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
    foreach (InteractionOperator interactionOperator in new[] { InteractionOperator.Alt, InteractionOperator.Critical })
    {
      string text = SequenceDiagram.Emit(Span(interactionOperator));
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

  private static InteractionDefinition Span(InteractionOperator interactionOperator)
  {
    string? firstGuard = Guard(interactionOperator, first: true);
    string? secondGuard = Guard(interactionOperator, first: false);
    return Interaction.Named("span")
      .Lifeline("a")
      .Lifeline("b")
      .Fragment(interactionOperator, "boundary", boundaryFragmentBuilder => boundaryFragmentBuilder
        .Operand("first", firstGuard, static firstOperandBuilder => firstOperandBuilder.Call("c1", "a", "b"))
        .Operand("second", secondGuard, static secondOperandBuilder => secondOperandBuilder.Reply("r1", "b", "a", "c1")))
      .Build();
  }

  private static string? Guard(InteractionOperator interactionOperator, bool first) =>
    interactionOperator is InteractionOperator.Alt or InteractionOperator.Opt or InteractionOperator.Break
      ? first ? "yes" : "no"
      : null;
}
