#region Purpose
// The 060-006 acceptance traces: every trace in example.md ("Expected traces", T1-T5, and the
// unchanged-budget resume) runs against the generated ReviewLoopMachine
// (examples/review-loop-machine.cs), one test per trace.
#endregion
#region Design
// "The traces are the tests." Each step sends one signal and checks the active configuration
// (outermost first) and the actions logged in that step, in order. Every state logs its entry and
// exit, so a step's log is the full exit -> effect -> entry sequence (14.2.3.9.6); the example's
// table lists declared behaviors, and the "Action" column order is the same.
//
// Signal mapping (see the example file's Design): "Launch completes X" is ReviewReturned(X), a
// "guard N" step is Evaluate (Classify's completion event), "FixLaunch Done/Blocked" is
// FixReturned, "Land completes" is Landed. "Walk exits 2" and "new walk" are a snapshot of the
// machine's configuration taken, a new machine restored from it with a context the host rebuilt
// from its own stores (Round, Offset, Stop marker; the new Budget), and Resume sent.
//
// Step:
// Sends one signal; checks the configuration after it and the actions the step logged.
//
// ThroughSecondReviewLaunch:
// T1 steps 1-5 (shared by T2): round 1 asks for a fix, the fix lands, review-2 starts.
//
// ExhaustedAtRoundTwo:
// T2 steps 1-7: budget 1, review-2 still finds M1, guard 3 parks the loop.
// The transition from a deep substate out of the composite: exits innermost first up to the
// root (the LCA), history recorded on leaving Reviewing, then the effect, then the entry.
//
// NewWalk:
// The walk exits; a new walk restores the journaled configuration (history included) under a
// context rebuilt from the host's stores.
//
// Definition_Should_BuildTheExampleHierarchy:
// The same chain builds at run time into the hierarchy of example.md's Machine table.
//
// T2_Budget1_Should_ParkExhaustedThenResumeInClassifyWithoutRelaunchingTheReview:
// T2: exhaustion, then a new walk with --review-rounds 3. Deep history lands in Classify (not
// Launch: the review is not relaunched), and guard 2 now holds.
//
// T2_UnchangedBudget_Should_ReturnToParkedExhaustedWithoutAnOracle:
// T2, resume with the budget unchanged: Classify again, guard 3 again, back to ParkedExhausted.
// No oracle runs and the Stop marker is not rewritten.
//
// T3_TerminalPhrase_Should_ParkTerminalThenRelaunchTheReviewPastTheClosedDirectory:
// T3: round 2 is Blocked on a terminal phrase with no open id: guard 4 parks; Resume relaunches
// the review (explicit target, not history) in the next free directory, Round unchanged.
//
// T4_FixBlocked_Should_ParkThenRelaunchTheFixPass:
// T4: the fix pass returns Blocked: nothing journaled; Resume re-enters FixPass.FixLaunch.
//
// T5_Budget0_Should_ParkTerminalWithoutAStopMarker:
// T5: budget 0. Guard 2 (1-1 < 0) and guard 3 (Budget > 0) are false: ParkedTerminal, no Stop.
#endregion

using RamaniExamples;

namespace RamaniMachineTests;

[TestTag("Machine")]
public class ReviewLoopTrace_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ReviewLoopTrace_Given_>();

  private static (ReviewLoopMachine Machine, ReviewCtx Context) Started(int budget)
  {
    ReviewLoopMachine reviewLoopMachine = new();
    ReviewCtx contextReviewCtx = new() { Budget = budget };
    TraceCoverageScope.Track(reviewLoopMachine);
    reviewLoopMachine.Start(contextReviewCtx);
    return (reviewLoopMachine, contextReviewCtx);
  }

  private static void Step(ReviewLoopMachine reviewLoopMachine, ReviewCtx contextReviewCtx, ISignal signal, string[] configuration, string[] actions)
  {
    contextReviewCtx.Log.Clear();
    reviewLoopMachine.Send(signal);
    reviewLoopMachine.MachineConfiguration.ActiveStates.ShouldBe(configuration);
    contextReviewCtx.Log.ShouldBe(actions);
  }

  private static (ReviewLoopMachine Machine, ReviewCtx Context) ThroughSecondReviewLaunch(int budget)
  {
    (ReviewLoopMachine reviewLoopMachine, ReviewCtx contextReviewCtx) = Started(budget);
    contextReviewCtx.Log.ShouldBe(["entry Reviewing", "entry ReviewRound", "entry Launch", "oracle review"]);
    reviewLoopMachine.MachineConfiguration.ActiveStates.ShouldBe(["Reviewing", "ReviewRound", "Launch"]);

    Step(reviewLoopMachine, contextReviewCtx, new ReviewReturned(Done: false, "M1 open"), ["Reviewing", "ReviewRound", "Classify"], ["exit Launch", "entry Classify"]);
    Step
    (
      reviewLoopMachine,
      contextReviewCtx,
      new Evaluate(),
      ["Reviewing", "FixPass", "FixLaunch"],
      [
        "exit Classify", "exit ReviewRound",
        "JournalFix", "CaptureBaseSha", "WriteRound", "MarkClosed(d1)",
        "entry FixPass", "entry FixLaunch", "oracle implement-fix-2",
      ]
    );
    Step(reviewLoopMachine, contextReviewCtx, new FixReturned(Blocked: false), ["Reviewing", "FixPass", "Land"], ["exit FixLaunch", "JournalFixDone", "entry Land"]);
    Step
    (
      reviewLoopMachine,
      contextReviewCtx,
      new Landed(),
      ["Reviewing", "ReviewRound", "Launch"],
      ["exit Land", "exit FixPass", "entry ReviewRound", "entry Launch", "oracle review-2"]
    );
    contextReviewCtx.Round.ShouldBe(2);
    return (reviewLoopMachine, contextReviewCtx);
  }

  private static (ReviewLoopMachine Machine, ReviewCtx Context) ExhaustedAtRoundTwo()
  {
    (ReviewLoopMachine reviewLoopMachine, ReviewCtx contextReviewCtx) = ThroughSecondReviewLaunch(budget: 1);
    Step(reviewLoopMachine, contextReviewCtx, new ReviewReturned(Done: false, "M1 open"), ["Reviewing", "ReviewRound", "Classify"], ["exit Launch", "entry Classify"]);

    Step
    (
      reviewLoopMachine,
      contextReviewCtx,
      new Evaluate(),
      ["ParkedExhausted"],
      [
        "exit Classify", "exit ReviewRound", "exit Reviewing",
        "JournalStop(Stop|2 rounds, M1 still open (raise --review-rounds))", "CaptureBaseSha", "WriteRound", "MarkClosed(d2)",
        "entry ParkedExhausted: RecordBlocked",
      ]
    );
    reviewLoopMachine.MachineConfiguration.History.ShouldBe([new MachineHistorySlot("Reviewing", ["ReviewRound", "Classify"])]);
    return (reviewLoopMachine, contextReviewCtx);
  }

  private static (ReviewLoopMachine Machine, ReviewCtx Context) NewWalk(ReviewLoopMachine previousReviewLoopMachine, ReviewCtx storedReviewCtx, int budget)
  {
    MachineSnapshot machineSnapshot = new(ReviewLoopMachine.DefinitionHash, previousReviewLoopMachine.MachineConfiguration);
    ReviewCtx contextReviewCtx = new()
    {
      Round = storedReviewCtx.Round,
      Offset = storedReviewCtx.Offset,
      Budget = budget,
      ReviewDone = storedReviewCtx.ReviewDone,
      Reason = storedReviewCtx.Reason,
      MergedExists = storedReviewCtx.MergedExists,
      StopMarker = storedReviewCtx.StopMarker,
    };
    contextReviewCtx.Closed.UnionWith(storedReviewCtx.Closed);

    ReviewLoopMachine reviewLoopMachine = new();
    reviewLoopMachine.Restore(machineSnapshot, contextReviewCtx);
    TraceCoverageScope.Track(reviewLoopMachine);
    reviewLoopMachine.MachineConfiguration.ShouldBe(machineSnapshot.MachineConfiguration);
    contextReviewCtx.Log.ShouldBeEmpty();
    return (reviewLoopMachine, contextReviewCtx);
  }

  public static async Task Definition_Should_BuildTheExampleHierarchy()
  {
    StateMachineDefinition stateMachineDefinition = ReviewLoopMachine.Definition();
    State reviewingState = stateMachineDefinition.Regions[0].Subvertices.OfType<State>().First();
    Region region = reviewingState.Regions.ShouldHaveSingleItem();

    reviewingState.Name.ShouldBe("Reviewing");
    region.HistoryPseudostate.ShouldNotBeNull().PseudostateKind.ShouldBe(PseudostateKind.DeepHistory);
    region.Outgoing(region.HistoryPseudostate).ShouldHaveSingleItem().TargetVertex.Name.ShouldBe("Classify");
    region.Subvertices.OfType<State>().Select(static state => state.Name).ShouldBe(["ReviewRound", "FixPass"]);
    region.Subvertices.OfType<State>().First().Regions[0].Subvertices.OfType<State>().Select(static state => state.Name).ShouldBe(["Launch", "Classify"]);
    stateMachineDefinition.Regions[0].Subvertices.OfType<State>().Select(static state => state.Name)
      .ShouldBe(["Reviewing", "ParkedExhausted", "ParkedTerminal", "ParkedFixBlocked", "Continuing"]);
    await Task.CompletedTask;
  }

  public static async Task T1_Budget2_Should_FixOnceAndContinueAfterTheSecondReview()
  {
    (ReviewLoopMachine reviewLoopMachine, ReviewCtx contextReviewCtx) = ThroughSecondReviewLaunch(budget: 2);

    Step(reviewLoopMachine, contextReviewCtx, new ReviewReturned(Done: true), ["Reviewing", "ReviewRound", "Classify"], ["exit Launch", "entry Classify"]);
    Step
    (
      reviewLoopMachine,
      contextReviewCtx,
      new Evaluate(),
      ["Continuing"],
      ["exit Classify", "exit ReviewRound", "exit Reviewing", "JournalDone", "WriteRound", "MarkClosed(d2)"]
    );

    reviewLoopMachine.IsCompleted.ShouldBeTrue();
    contextReviewCtx.Closed.ShouldBe([1, 2]);
    await Task.CompletedTask;
  }

  public static async Task T2_Budget1_Should_ParkExhaustedThenResumeInClassifyWithoutRelaunchingTheReview()
  {
    (ReviewLoopMachine parkedReviewLoopMachine, ReviewCtx storedReviewCtx) = ExhaustedAtRoundTwo();
    (ReviewLoopMachine reviewLoopMachine, ReviewCtx contextReviewCtx) = NewWalk(parkedReviewLoopMachine, storedReviewCtx, budget: 3);

    Step(reviewLoopMachine, contextReviewCtx, new Resume(), ["Reviewing", "ReviewRound", "Classify"], ["exit ParkedExhausted", "entry Reviewing", "entry ReviewRound", "entry Classify"]);
    contextReviewCtx.Log.ShouldNotContain(line => line.StartsWith("oracle", StringComparison.Ordinal));

    Step
    (
      reviewLoopMachine,
      contextReviewCtx,
      new Evaluate(),
      ["Reviewing", "FixPass", "FixLaunch"],
      [
        "exit Classify", "exit ReviewRound",
        "JournalFix", "CaptureBaseSha", "WriteRound", "MarkClosed(d2)",
        "entry FixPass", "entry FixLaunch", "oracle implement-fix-3",
      ]
    );
    await Task.CompletedTask;
  }

  public static async Task T2_UnchangedBudget_Should_ReturnToParkedExhaustedWithoutAnOracle()
  {
    (ReviewLoopMachine parkedReviewLoopMachine, ReviewCtx storedReviewCtx) = ExhaustedAtRoundTwo();
    string marker = storedReviewCtx.StopMarker.ShouldNotBeNull();
    (ReviewLoopMachine reviewLoopMachine, ReviewCtx contextReviewCtx) = NewWalk(parkedReviewLoopMachine, storedReviewCtx, budget: 1);

    Step(reviewLoopMachine, contextReviewCtx, new Resume(), ["Reviewing", "ReviewRound", "Classify"], ["exit ParkedExhausted", "entry Reviewing", "entry ReviewRound", "entry Classify"]);
    Step
    (
      reviewLoopMachine,
      contextReviewCtx,
      new Evaluate(),
      ["ParkedExhausted"],
      ["exit Classify", "exit ReviewRound", "exit Reviewing", "Stop marker kept", "entry ParkedExhausted: RecordBlocked"]
    );

    contextReviewCtx.StopMarker.ShouldBe(marker);
    await Task.CompletedTask;
  }

  public static async Task T3_TerminalPhrase_Should_ParkTerminalThenRelaunchTheReviewPastTheClosedDirectory()
  {
    (ReviewLoopMachine reviewLoopMachine, ReviewCtx contextReviewCtx) = ThroughSecondReviewLaunch(budget: 2);

    Step(reviewLoopMachine, contextReviewCtx, new ReviewReturned(Done: false, "credentials expired"), ["Reviewing", "ReviewRound", "Classify"], ["exit Launch", "entry Classify"]);
    Step
    (
      reviewLoopMachine,
      contextReviewCtx,
      new Evaluate(),
      ["ParkedTerminal"],
      [
        "exit Classify", "exit ReviewRound", "exit Reviewing",
        "CaptureBaseSha", "MarkClosed(d2)", "review parked; matched terminal phrase 'credentials expired'",
        "entry ParkedTerminal: RecordBlocked",
      ]
    );

    Step
    (
      reviewLoopMachine,
      contextReviewCtx,
      new Resume(),
      ["Reviewing", "ReviewRound", "Launch"],
      ["exit ParkedTerminal", "entry Reviewing", "entry ReviewRound", "entry Launch", "oracle review-2"]
    );
    contextReviewCtx.Round.ShouldBe(2);
    contextReviewCtx.Directory.ShouldBe(3);
    await Task.CompletedTask;
  }

  public static async Task T4_FixBlocked_Should_ParkThenRelaunchTheFixPass()
  {
    (ReviewLoopMachine reviewLoopMachine, ReviewCtx contextReviewCtx) = Started(budget: 2);
    reviewLoopMachine.Send(new ReviewReturned(Done: false, "M1 open"));
    reviewLoopMachine.Send(new Evaluate());
    reviewLoopMachine.MachineConfiguration.ActiveStates.ShouldBe(["Reviewing", "FixPass", "FixLaunch"]);

    Step
    (
      reviewLoopMachine,
      contextReviewCtx,
      new FixReturned(Blocked: true),
      ["ParkedFixBlocked"],
      ["exit FixLaunch", "exit FixPass", "exit Reviewing", "entry ParkedFixBlocked: RecordBlocked"]
    );
    Step
    (
      reviewLoopMachine,
      contextReviewCtx,
      new Resume(),
      ["Reviewing", "FixPass", "FixLaunch"],
      ["exit ParkedFixBlocked", "entry Reviewing", "entry FixPass", "entry FixLaunch", "oracle implement-fix-2"]
    );
    await Task.CompletedTask;
  }

  public static async Task T5_Budget0_Should_ParkTerminalWithoutAStopMarker()
  {
    (ReviewLoopMachine reviewLoopMachine, ReviewCtx contextReviewCtx) = Started(budget: 0);
    reviewLoopMachine.Send(new ReviewReturned(Done: false, "M1 open"));

    Step
    (
      reviewLoopMachine,
      contextReviewCtx,
      new Evaluate(),
      ["ParkedTerminal"],
      [
        "exit Classify", "exit ReviewRound", "exit Reviewing",
        "CaptureBaseSha", "MarkClosed(d1)", "review parked; matched terminal phrase 'M1 open'",
        "entry ParkedTerminal: RecordBlocked",
      ]
    );
    contextReviewCtx.StopMarker.ShouldBeNull();
    await Task.CompletedTask;
  }
}
