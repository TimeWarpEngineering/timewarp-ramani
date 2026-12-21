#region Purpose
// The 060-006 validation example: ganda's task-work review -> fix -> re-review loop as a Ramani
// machine with composite states and deep history, modelled locally (no ganda reference). Source:
// kanban/.../060-006-.../example.md, sections "Machine", "DSL sketch" and "Expected traces".
#endregion
#region Design
// States, parents and transitions follow example.md's Machine table and DSL sketch:
//   Reviewing (composite, deep history, default Classify)
//     ReviewRound (composite, exit NoteRoundLeft): Launch, Classify
//     FixPass (composite): FixLaunch, Land
//   ParkedExhausted, ParkedTerminal, ParkedFixBlocked (wait for Resume), Continuing (final).
//
// Differences from the sketch, each because a feature belongs to a later child or to UML:
// - `.Do(oracle)` (doActivity) is an entry behavior that logs the oracle launch; the host
//   sends the oracle's answer as a signal (ReviewReturned, FixReturned).
// - `.OnCompletion()` (completion transitions) is a signal the host sends where the
//   completion event would fire: Evaluate for Classify, Landed for Land. The trace step numbering of
//   example.md is kept: "Launch completes" is ReviewReturned, "guard N" is Evaluate.
// - Classify's guards are evaluated in order in the sketch. Ramani requires mutually
//   exclusive guards with an explicit Else, as UML gives guards of one state no order (14.2.3.9.4),
//   so guard 2 and guard 3 each restate "not done", and guard 3 restates "no pass left"; guard 4 is
//   the Else.
// - `.GoTo(S.Reviewing, history: true)` is `.GoToHistory(ReviewState.Reviewing)`.
// - Effects take (context, signal); each effect is one method running the sketch's action list in
//   order (JournalStop, CaptureBaseSha, WriteRound, MarkClosed).
//
// Every state logs its entry and exit, so a trace asserts the full exit -> effect -> entry order of
// a step, not only the declared behaviors. ReviewRound's exit is the sketch's NoteRoundLeft.
// Extended state (Round, Budget, Offset, the Stop marker, closed directories) lives in the context:
// UML history stores the state configuration only (example.md "Limits of UML history"), so a host
// that resumes rebuilds the context from its own stores and restores the configuration, history
// slots included, from the snapshot.
//
// The emitted code for this file is pinned by generator/snapshots/review-loop-machine.verified.txt.
//
// ReviewReturned:
// The review oracle's answer: Done, or Blocked with a reason. Merged is true when merged.md
// exists.
//
// Evaluate:
// Stand-in for Classify's completion event (completion transitions are 060-007).
//
// FixReturned:
// The implement-fix oracle's answer.
//
// Landed:
// Stand-in for Land's completion event.
//
// Resume:
// A new walk resumes a parked review loop.
//
// RequestsFixPass:
// The reason names an open finding id (M1): a fix pass is requested (example.md, "What the code does").
//
// CloseDone:
// Guard 1: journal Done, write the kitchen round line, close the round.
//
// CloseForFix:
// Guard 2: journal Fix, capture base.sha, write the round line, close the round.
//
// CloseExhausted:
// Guard 3: journal Stop, capture base.sha, write the round line, close the round. The Stop marker
// is not rewritten when it exists (an unchanged exhausted round stays parked, example.md T2).
//
// CloseIfMerged:
// Guard 4 (Else): close the round only when merged.md exists; report the matched phrase.
//
// MovePastClosed:
// ParkedTerminal -> Launch: Round unchanged, the directory moves past the closed one.
#endregion

namespace RamaniExamples;

public enum ReviewState
{
  Reviewing,
  ReviewRound,
  Launch,
  Classify,
  FixPass,
  FixLaunch,
  Land,
  ParkedExhausted,
  ParkedTerminal,
  ParkedFixBlocked,
  Continuing,
}

public sealed record ReviewReturned(bool Done, string Reason = "", bool Merged = true) : ISignal;

public sealed record Evaluate : ISignal;

public sealed record FixReturned(bool Blocked) : ISignal;

public sealed record Landed : ISignal;

public sealed record Resume : ISignal;

public sealed class ReviewCtx
{
  public int Round { get; set; } = 1;

  public int Budget { get; set; }

  public int Offset { get; set; }

  public int Directory => Round + Offset;

  public bool ReviewDone { get; set; }

  public string Reason { get; set; } = string.Empty;

  public bool MergedExists { get; set; }

  public string? StopMarker { get; set; }

  public HashSet<int> Closed { get; } = [];

  public List<string> Log { get; } = [];

  public bool RequestsFixPass => !ReviewDone && NamesOpenFinding(Reason);

  public string ReviewNode => Round == 1 ? "review" : $"review-{Round}";

  public string FixNode => $"implement-fix-{Round + 1}";

  private static bool NamesOpenFinding(string reason)
  {
    for (int i = 0; i + 1 < reason.Length; i++)
    {
      if (reason[i] == 'M' && char.IsDigit(reason[i + 1]) && (i == 0 || !char.IsLetterOrDigit(reason[i - 1])))
      {
        return true;
      }
    }

    return false;
  }
}

public static class ReviewGuards
{
  public static bool ReviewDone(ReviewCtx reviewCtx, Evaluate signalEvaluate) => reviewCtx.ReviewDone;

  public static bool FixPassLeft(ReviewCtx reviewCtx, Evaluate signalEvaluate) => reviewCtx.RequestsFixPass && reviewCtx.Round - 1 < reviewCtx.Budget;

  public static bool Exhausted(ReviewCtx reviewCtx, Evaluate signalEvaluate) => reviewCtx.RequestsFixPass && reviewCtx.Round - 1 >= reviewCtx.Budget && reviewCtx.Budget > 0;

  public static bool FixBlocked(ReviewCtx reviewCtx, FixReturned signalFixReturned) => signalFixReturned.Blocked;
}

public static class ReviewActions
{
  public static void LaunchReview(ReviewCtx reviewCtx)
  {
    reviewCtx.Log.Add("entry Launch");
    reviewCtx.Log.Add($"oracle {reviewCtx.ReviewNode}");
  }

  public static void LaunchFix(ReviewCtx reviewCtx)
  {
    reviewCtx.Log.Add("entry FixLaunch");
    reviewCtx.Log.Add($"oracle {reviewCtx.FixNode}");
  }

  public static void NoteRoundLeft(ReviewCtx reviewCtx) => reviewCtx.Log.Add("exit ReviewRound");

  public static void RecordReview(ReviewCtx reviewCtx, ReviewReturned signalReviewReturned)
  {
    reviewCtx.ReviewDone = signalReviewReturned.Done;
    reviewCtx.Reason = signalReviewReturned.Reason;
    reviewCtx.MergedExists = signalReviewReturned.Merged;
  }

  public static void CloseDone(ReviewCtx reviewCtx, Evaluate signalEvaluate)
  {
    reviewCtx.Log.Add("JournalDone");
    reviewCtx.Log.Add("WriteRound");
    MarkClosed(reviewCtx);
  }

  public static void CloseForFix(ReviewCtx reviewCtx, Evaluate signalEvaluate)
  {
    reviewCtx.Log.Add("JournalFix");
    reviewCtx.Log.Add("CaptureBaseSha");
    reviewCtx.Log.Add("WriteRound");
    MarkClosed(reviewCtx);
  }

  public static void CloseExhausted(ReviewCtx reviewCtx, Evaluate signalEvaluate)
  {
    if (reviewCtx.StopMarker is not null)
    {
      reviewCtx.Log.Add("Stop marker kept");
      return;
    }

    reviewCtx.StopMarker = $"Stop|{reviewCtx.Round} rounds, M1 still open (raise --review-rounds)";
    reviewCtx.Log.Add($"JournalStop({reviewCtx.StopMarker})");
    reviewCtx.Log.Add("CaptureBaseSha");
    reviewCtx.Log.Add("WriteRound");
    MarkClosed(reviewCtx);
  }

  public static void CloseIfMerged(ReviewCtx reviewCtx, Evaluate signalEvaluate)
  {
    if (reviewCtx.MergedExists)
    {
      reviewCtx.Log.Add("CaptureBaseSha");
      MarkClosed(reviewCtx);
    }

    reviewCtx.Log.Add($"review parked; matched terminal phrase '{reviewCtx.Reason}'");
  }

  public static void JournalFixDone(ReviewCtx reviewCtx, FixReturned signalFixReturned) => reviewCtx.Log.Add("JournalFixDone");

  public static void MovePastClosed(ReviewCtx reviewCtx, Resume signalResume)
  {
    if (reviewCtx.Closed.Contains(reviewCtx.Directory))
    {
      reviewCtx.Offset++;
    }
  }

  private static void MarkClosed(ReviewCtx reviewCtx)
  {
    reviewCtx.Closed.Add(reviewCtx.Directory);
    reviewCtx.Log.Add($"MarkClosed(d{reviewCtx.Directory})");
  }
}

public sealed partial class ReviewLoopMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<ReviewState, ReviewCtx>("task-work-review")
      .Initial(ReviewState.Reviewing)
      .State(ReviewState.Reviewing, stateBuilder => stateBuilder
        .Initial(ReviewState.ReviewRound)
        .History(HistoryKind.Deep, @default: ReviewState.Classify)
        .Entry(static reviewCtx => reviewCtx.Log.Add("entry Reviewing"))
        .Exit(static reviewCtx => reviewCtx.Log.Add("exit Reviewing"))
        .State(ReviewState.ReviewRound, reviewRoundStateBuilder => reviewRoundStateBuilder
          .Initial(ReviewState.Launch)
          .Entry(static reviewCtx => reviewCtx.Log.Add("entry ReviewRound"))
          .Exit(ReviewActions.NoteRoundLeft)
          .State(ReviewState.Launch, launchStateBuilder => launchStateBuilder
            .Entry(ReviewActions.LaunchReview)
            .Exit(static reviewCtx => reviewCtx.Log.Add("exit Launch"))
            .On<ReviewReturned>().GoTo(ReviewState.Classify).Effect(ReviewActions.RecordReview).Done())
          .State(ReviewState.Classify, classifyStateBuilder => classifyStateBuilder
            .Entry(static reviewCtx => reviewCtx.Log.Add("entry Classify"))
            .Exit(static reviewCtx => reviewCtx.Log.Add("exit Classify"))
            .On<Evaluate>().When(ReviewGuards.ReviewDone).GoTo(ReviewState.Continuing).Effect(ReviewActions.CloseDone).Done()
            .On<Evaluate>().When(ReviewGuards.FixPassLeft).GoTo(ReviewState.FixPass).Effect(ReviewActions.CloseForFix).Done()
            .On<Evaluate>().When(ReviewGuards.Exhausted).GoTo(ReviewState.ParkedExhausted).Effect(ReviewActions.CloseExhausted).Done()
            .On<Evaluate>().Else().GoTo(ReviewState.ParkedTerminal).Effect(ReviewActions.CloseIfMerged).Done()))
        .State(ReviewState.FixPass, fixPassStateBuilder => fixPassStateBuilder
          .Initial(ReviewState.FixLaunch)
          .Entry(static reviewCtx => reviewCtx.Log.Add("entry FixPass"))
          .Exit(static reviewCtx => reviewCtx.Log.Add("exit FixPass"))
          .State(ReviewState.FixLaunch, fixLaunchStateBuilder => fixLaunchStateBuilder
            .Entry(ReviewActions.LaunchFix)
            .Exit(static reviewCtx => reviewCtx.Log.Add("exit FixLaunch"))
            .On<FixReturned>().When(ReviewGuards.FixBlocked).GoTo(ReviewState.ParkedFixBlocked).Done()
            .On<FixReturned>().Else().GoTo(ReviewState.Land).Effect(ReviewActions.JournalFixDone).Done())
          .State(ReviewState.Land, landStateBuilder => landStateBuilder
            .Entry(static reviewCtx => reviewCtx.Log.Add("entry Land"))
            .Exit(static reviewCtx => reviewCtx.Log.Add("exit Land"))
            .On<Landed>().GoTo(ReviewState.ReviewRound).Effect(static (reviewCtx, _) => reviewCtx.Round++).Done())))
      .State(ReviewState.ParkedExhausted, stateBuilder => stateBuilder
        .Entry(static reviewCtx => reviewCtx.Log.Add("entry ParkedExhausted: RecordBlocked"))
        .Exit(static reviewCtx => reviewCtx.Log.Add("exit ParkedExhausted"))
        .On<Resume>().GoToHistory(ReviewState.Reviewing).Done())
      .State(ReviewState.ParkedTerminal, stateBuilder => stateBuilder
        .Entry(static reviewCtx => reviewCtx.Log.Add("entry ParkedTerminal: RecordBlocked"))
        .Exit(static reviewCtx => reviewCtx.Log.Add("exit ParkedTerminal"))
        .On<Resume>().GoTo(ReviewState.Launch).Effect(ReviewActions.MovePastClosed).Done())
      .State(ReviewState.ParkedFixBlocked, stateBuilder => stateBuilder
        .Entry(static reviewCtx => reviewCtx.Log.Add("entry ParkedFixBlocked: RecordBlocked"))
        .Exit(static reviewCtx => reviewCtx.Log.Add("exit ParkedFixBlocked"))
        .On<Resume>().GoTo(ReviewState.FixLaunch).Done())
      .Final(ReviewState.Continuing)
      .Build();
}
