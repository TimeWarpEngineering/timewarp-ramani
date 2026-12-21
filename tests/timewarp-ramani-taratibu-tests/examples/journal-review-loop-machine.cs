#region Purpose
// The 060-006 journal example: the resume-after-Stop shape of the review loop (example.md T2), as a
// compact hierarchical machine with deep history, journaled through MachineJournal.
#endregion
#region Design
// Reviewing (deep history, default Classify) holds ReviewRound (Launch, Classify) and FixPass.
// Launch's entry logs the review oracle launch, so a test sees that the resume does not relaunch
// it. ReviewEvaluate carries the guard fact (a fix pass is left) in its payload, as 060-004 decided.
// The full example, with every trace, is tests/timewarp-ramani-tests/examples/review-loop-machine.cs;
// this one only needs the history slot to go through a journal row and back.
#endregion

namespace RamaniJournalExamples;

public enum JournalReview
{
  Reviewing,
  ReviewRound,
  Launch,
  Classify,
  FixPass,
  ParkedExhausted,
}

public sealed record ReviewReturned : ISignal;

public sealed record ReviewEvaluate(bool FixPassLeft) : ISignal;

public sealed record ReviewResume : ISignal;

public sealed class JournalReviewContext
{
  public List<string> Log { get; } = [];
}

public sealed partial class JournalReviewLoopMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<JournalReview, JournalReviewContext>("review-loop")
      .Initial(JournalReview.Reviewing)
      .State(JournalReview.Reviewing, stateBuilder => stateBuilder
        .Initial(JournalReview.ReviewRound)
        .History(HistoryKind.Deep, @default: JournalReview.Classify)
        .Entry(static journalReviewContext => journalReviewContext.Log.Add("entry Reviewing"))
        .State(JournalReview.ReviewRound, reviewRoundStateBuilder => reviewRoundStateBuilder
          .Initial(JournalReview.Launch)
          .Entry(static journalReviewContext => journalReviewContext.Log.Add("entry ReviewRound"))
          .State(JournalReview.Launch, launchStateBuilder => launchStateBuilder
            .Entry(static journalReviewContext => journalReviewContext.Log.Add("oracle review"))
            .On<ReviewReturned>().GoTo(JournalReview.Classify).Done())
          .State(JournalReview.Classify, classifyStateBuilder => classifyStateBuilder
            .Entry(static journalReviewContext => journalReviewContext.Log.Add("entry Classify"))
            .On<ReviewEvaluate>().When(static (_, reviewEvaluate) => reviewEvaluate.FixPassLeft).GoTo(JournalReview.FixPass).Done()
            .On<ReviewEvaluate>().Else().GoTo(JournalReview.ParkedExhausted).Done()))
        .State(JournalReview.FixPass, fixPassStateBuilder => fixPassStateBuilder
          .Entry(static journalReviewContext => journalReviewContext.Log.Add("oracle implement-fix"))
          .On<ReviewReturned>().GoTo(JournalReview.ReviewRound).Done()))
      .State(JournalReview.ParkedExhausted, stateBuilder => stateBuilder
        .Entry(static journalReviewContext => journalReviewContext.Log.Add("entry ParkedExhausted"))
        .On<ReviewResume>().GoToHistory(JournalReview.Reviewing).Done())
      .Build();
}
