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
    InteractionDefinition posting = PostingFlow.Definition();

    posting.Name.ShouldBe("PostJournalEntry");
    posting.Diagnostics.ShouldBeEmpty();
    posting.ClassModel.ShouldNotBeNull();
    posting.ClassModel.Name.ShouldBe("ledger");
    posting.Lifelines.Count.ShouldBe(4);
    posting.Lifelines[0].IsActor.ShouldBeTrue();
    posting.Lifelines[2].ClassName.ShouldBe("ChartOfAccounts");
    posting.Lifelines[3].ClassName.ShouldBe("JournalEntry");
    posting.Fragments.ShouldHaveSingleItem().Operator.ShouldBe(InteractionOperator.Alt);
    posting.Messages.Count.ShouldBe(7);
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
    InteractionDefinition posting = PostingFlow.Definition();

    IReadOnlyList<string> trace = InteractionTrace.Play
    (
      posting,
      new TraceScenario().When("balanced", false).When("unbalanced", true)
    );

    trace.ShouldBe(["Post", "ResolveAccounts", "Accounts", "Rejected"]);
    trace.ShouldNotContain("Record");
    posting.Invariants.ShouldHaveSingleItem().Constraint.ShouldBe("entry stays draft");
    posting.Executions.ShouldContain(static execution => execution.Name == "Post/Posted" && execution.LifelineName == "ledger");
    posting.Executions.ShouldContain(static execution => execution.Name == "ResolveAccounts/Accounts" && execution.LifelineName == "chart");
    posting.Executions.ShouldContain(static execution => execution.Name == "Record/Recorded" && execution.LifelineName == "journal");
    await Task.CompletedTask;
  }
}
