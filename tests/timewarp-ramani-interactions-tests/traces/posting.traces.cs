#region Purpose
// Trace tests for the posting interaction: balanced records the entry, unbalanced rejects it.
#endregion
#region Design
// The traces are the tests. Each trace plays PostingFlow with one alt guard and checks the message
// names on that path. The unbalanced path does not reach the journal. Executions are the activation
// bars derived from each reply.
#endregion

using TimeWarp.Ramani.Interactions.Examples;
using TimeWarp.Ramani.Interactions.Uml;

namespace TimeWarp.Ramani.Interactions.Tests;

[TestTag("Traces")]
public class PostingTrace_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<PostingTrace_Given_>();

  public static async Task Definition_Should_DescribeThePostingParticipants()
  {
    InteractionDefinition postingInteractionDefinition = PostingFlow.Definition();

    postingInteractionDefinition.Name.ShouldBe("PostJournalEntry");
    postingInteractionDefinition.Diagnostics.ShouldBeEmpty();
    postingInteractionDefinition.ClassModelDefinition.ShouldNotBeNull();
    postingInteractionDefinition.ClassModelDefinition.Name.ShouldBe("ledger");
    postingInteractionDefinition.Lifelines.Count.ShouldBe(4);
    postingInteractionDefinition.Lifelines[0].IsActor.ShouldBeTrue();
    postingInteractionDefinition.Lifelines[2].ClassName.ShouldBe("ChartOfAccounts");
    postingInteractionDefinition.Lifelines[3].ClassName.ShouldBe("JournalEntry");
    postingInteractionDefinition.Fragments.ShouldHaveSingleItem().InteractionOperator.ShouldBe(InteractionOperator.Alt);
    postingInteractionDefinition.Messages.Count.ShouldBe(7);
    await Task.CompletedTask;
  }

  public static async Task Balanced_Should_RecordTheEntryAndReplyPosted()
  {
    IReadOnlyList<string> trace = InteractionTrace.Play
    (
      PostingFlow.Definition(),
      new TraceScenario().When("balanced", true).When("unbalanced", false)
    );

    trace.ShouldBe(["Post", "ResolveAccounts", "Accounts", "Record", "Recorded", "Posted"]);
    await Task.CompletedTask;
  }

  public static async Task Unbalanced_Should_RejectWithoutRecording()
  {
    InteractionDefinition postingInteractionDefinition = PostingFlow.Definition();

    IReadOnlyList<string> trace = InteractionTrace.Play
    (
      postingInteractionDefinition,
      new TraceScenario().When("balanced", false).When("unbalanced", true)
    );

    trace.ShouldBe(["Post", "ResolveAccounts", "Accounts", "Rejected"]);
    trace.ShouldNotContain("Record");
    postingInteractionDefinition.Invariants.ShouldHaveSingleItem().Constraint.ShouldBe("entry stays draft");
    postingInteractionDefinition.Executions.ShouldContain(static executionSpecification => executionSpecification.Name == "Post/Posted" && executionSpecification.LifelineName == "ledger");
    postingInteractionDefinition.Executions.ShouldContain(static executionSpecification => executionSpecification.Name == "ResolveAccounts/Accounts" && executionSpecification.LifelineName == "chart");
    postingInteractionDefinition.Executions.ShouldContain(static executionSpecification => executionSpecification.Name == "Record/Recorded" && executionSpecification.LifelineName == "journal");
    await Task.CompletedTask;
  }
}
