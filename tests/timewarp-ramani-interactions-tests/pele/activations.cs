#region Purpose
// Check message ends and activation signals on Pele's timeline for callbacks and fragment operands.
#endregion

using TimeWarp.Pele.Diagrams.Sequence;
using TimeWarp.Ramani.Interactions.Pele;
using TimeWarp.Ramani.Interactions.Uml;

namespace TimeWarp.Ramani.Interactions.Tests;

[TestTag("Pele")]
public class Activations_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Activations_Given_>();

  public static async Task FoundAndLostNames_Should_StayOffADeclaredLifeline()
  {
    InteractionDefinition interactionDefinition = Interaction.Named("ends")
      .Lifeline("Found")
      .Lifeline("Lost")
      .Lifeline("b")
      .Found("f", "b")
      .Lost("g", "b")
      .Build();

    SequenceDb sequenceDb = RamaniSequenceDiagram.ToSequenceDb(interactionDefinition);
    sequenceDb.ActorsOrderedDictionary.Keys.ShouldBe(["Found", "Lost", "b", "[found]", "[lost]"], ignoreOrder: true);
    SequenceMessage foundSequenceMessage = sequenceDb.Messages.Single(sequenceMessage => sequenceMessage.Message == "f");
    foundSequenceMessage.From.ShouldBe("[found]");
    foundSequenceMessage.To.ShouldBe("b");
    SequenceMessage lostSequenceMessage = sequenceDb.Messages.Single(sequenceMessage => sequenceMessage.Message == "g");
    lostSequenceMessage.From.ShouldBe("b");
    lostSequenceMessage.To.ShouldBe("[lost]");
    await Task.CompletedTask;
  }

  public static async Task Callback_Should_StackASecondActivation()
  {
    Timeline(Callback()).ShouldBe(["c1", "+b", "c2", "+c", "c3", "+b", "r3", "-b", "r2", "-c", "r1", "-b"]);
    await Task.CompletedTask;
  }

  public static async Task SequentialOperands_Should_KeepABarAcrossTheBoundary()
  {
    foreach (InteractionOperator interactionOperator in new[] { InteractionOperator.Seq, InteractionOperator.Strict, InteractionOperator.Par })
    {
      Timeline(Span(interactionOperator)).ShouldBe(["c1", "+b", "r1", "-b"]);
    }

    await Task.CompletedTask;
  }

  public static async Task AlternativeOperands_Should_RestoreTheEntryCounts()
  {
    foreach (InteractionOperator interactionOperator in new[] { InteractionOperator.Alt, InteractionOperator.Critical })
    {
      Timeline(Span(interactionOperator)).ShouldBe(["c1", "+b", "-b", "r1"]);
    }

    await Task.CompletedTask;
  }

  private static IReadOnlyList<string> Timeline(InteractionDefinition interactionDefinition)
  {
    List<string> events = [];
    foreach (SequenceMessage sequenceMessage in RamaniSequenceDiagram.ToSequenceDb(interactionDefinition).Messages)
    {
      switch (sequenceMessage.SequenceMessageKind)
      {
        case SequenceMessageKind.ActiveStart:
          events.Add("+" + sequenceMessage.From);
          break;
        case SequenceMessageKind.ActiveEnd:
          events.Add("-" + sequenceMessage.From);
          break;
        case SequenceMessageKind.Arrow when sequenceMessage.SequenceArrow is SequenceArrow.Solid or SequenceArrow.Dotted:
          events.Add(sequenceMessage.Message ?? string.Empty);
          break;
      }
    }

    return events;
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
