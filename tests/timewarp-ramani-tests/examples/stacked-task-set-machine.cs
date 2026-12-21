#region Purpose
// The 060-009 validation example: ganda's stacked-task-set walk (the parent) driving one task-work walk
// per child id (the submachine), modelled locally (no ganda reference). Source: kanban/.../060-009-.../
// example.md, sections "DSL sketch: child", "DSL sketch: parent" and the two traces.
#endregion
#region Design
// Child, TaskWorkMachine ("task-work"): entry points claim (fresh) and resume (journal exists), exit
// points done, parked, blocked and failed. Parent, StackedTaskSetMachine ("stacked-task-set"): Walking
// is a submachine state holding TaskWorkMachine; each re-entry of Walking walks the next child.
//
// Differences from the sketches, each recorded in the task's Results:
// - Both machines share one context type, StackCtx: a submachine shares its containing machine's
//   context object (060-009 decision, StateBuilder Design). The sketch has TaskWorkContext and SetContext.
// - `failed` is reached from a composite Running that holds every child state: `.On<NodeFailed>()`
//   on Running, so an exception in any node leaves through it. The sketch names the exit point but no
//   transition to it.
// - Every transition ends with `.Done()`, as Ramani's builders require; `S.` is spelled out.
// - parked and blocked have two bindings each, `When(HasNext) -> Walking` and `Else -> Summarizing`.
//   The sketch always went back to Walking, which after the last child has no child to walk.
// - failed has three bindings: FailFast -> Stopped; not FailFast with a next child -> Walking; Else ->
//   Summarizing. The sketch's `.GoTo(a).When(g).Else(b)` puts two targets on one transition.
// - Summarizing's second completion row is `.Else()` (060-004: guards of one source are exclusive).
// - The sketch's SetState.Merging is unused there and is dropped (it would be SM001 unreachable).
// - Walking's entry behavior selects the child: the next id the ledger says to walk (ShouldRewalk:
//   not landed). The exit point bindings run their effect after Walking is exited, so the effect still
//   sees the child that just ran; the next entry moves on.
// - ChildContinueGate (stacked runs auto-merge) is the host sending MergeApproved; MergeWithheld is the
//   non-stacked park. The oracle answers are the Answer signal. Review-skip is omitted, as in the sketch.
//
// Answer:
// An oracle's answer (implement or review node).
//
// MergeApproved:
// The child's human-merge gate continues (ChildContinueGate under a stack).
//
// MergeWithheld:
// The child's human-merge gate parks (a non-stacked run).
//
// NodeFailed:
// A node of the child walk threw: oracle or merge failure, stale branch, no CI.
//
// MasterMerged:
// The feature branch's master PR merged.
//
// Journaled:
// Child ids whose task-work journal has a completed node (claim): they resume.
//
// Landed:
// The resume ledger (park.cs): children merged onto the feature branch, and parked ones.
//
// NextChild:
// Walking's entry: the next child the ledger says to walk (ShouldRewalk, park.cs:177).
#endregion

namespace RamaniExamples;

public enum TaskWorkState
{
  Running,
  Claiming,
  Implementing,
  Reviewing,
  OpeningPr,
  AwaitingMerge,
  Merging,
  MarkingDone,
  Collecting,
}

public enum SetState
{
  Walking,
  Summarizing,
  OpeningMasterPr,
  AwaitingMasterMerge,
  Cascading,
  Stopped,
  Done,
}

public enum Continue
{
  Done,
  Blocked,
}

public sealed record Answer(Continue ValueContinue) : ISignal;

public sealed record MergeApproved : ISignal;

public sealed record MergeWithheld : ISignal;

public sealed record NodeFailed(string Reason) : ISignal;

public sealed record MasterMerged : ISignal;

public sealed class StackCtx
{
  public List<int> Ids { get; init; } = [];

  public string Into { get; init; } = "feature/x";

  public int Index { get; set; } = -1;

  public int Current => Ids[Index];

  public bool FailFast { get; init; }

  public HashSet<int> Journaled { get; } = [];

  public List<int> Landed { get; } = [];

  public List<(int Id, bool Blocked)> Parked { get; } = [];

  public string? Failure { get; set; }

  public List<string> Log { get; } = [];

  public bool ShouldRewalk(int id) => !Landed.Contains(id);

  public int NextIndex(int after)
  {
    for (int i = after + 1; i < Ids.Count; i++)
    {
      if (ShouldRewalk(Ids[i]))
      {
        return i;
      }
    }

    return -1;
  }
}

public static class TaskWorkActions
{
  public static void Claim(StackCtx stackCtx) => stackCtx.Log.Add($"claim {stackCtx.Current}");

  public static void LandClaim(StackCtx stackCtx)
  {
    stackCtx.Journaled.Add(stackCtx.Current);
    stackCtx.Log.Add($"land-claim {stackCtx.Current}");
  }

  public static void Implement(StackCtx stackCtx) => stackCtx.Log.Add($"implement {stackCtx.Current}");

  public static void Review(StackCtx stackCtx) => stackCtx.Log.Add($"review {stackCtx.Current}");

  public static void OpenPr(StackCtx stackCtx) => stackCtx.Log.Add($"open-pr {stackCtx.Current}");

  public static void HumanMergeGate(StackCtx stackCtx) => stackCtx.Log.Add($"human-merge {stackCtx.Current}");

  public static void Merge(StackCtx stackCtx) => stackCtx.Log.Add($"merge {stackCtx.Current} onto {stackCtx.Into}");

  public static void MarkDone(StackCtx stackCtx) => stackCtx.Log.Add($"kanban-done {stackCtx.Current}");

  public static void Collect(StackCtx stackCtx) => stackCtx.Log.Add($"gc {stackCtx.Current}");

  public static void RecordFailure(StackCtx stackCtx, NodeFailed signalNodeFailed)
  {
    stackCtx.Failure = signalNodeFailed.Reason;
    stackCtx.Log.Add($"failed {stackCtx.Current}: {signalNodeFailed.Reason}");
  }
}

public static class TaskWorkGuards
{
  public static bool IsDone(StackCtx stackCtx, Answer answer) => answer.ValueContinue == Continue.Done;

  public static bool IsBlocked(StackCtx stackCtx, Answer answer) => answer.ValueContinue == Continue.Blocked;
}

public static class SetActions
{
  public static void NextChild(StackCtx stackCtx)
  {
    stackCtx.Index = stackCtx.NextIndex(stackCtx.Index);
    stackCtx.Log.Add($"walk {stackCtx.Current}");
  }

  public static void MergeIntoFeature(StackCtx stackCtx)
  {
    stackCtx.Landed.Add(stackCtx.Current);
    stackCtx.Parked.RemoveAll(parked => parked.Id == stackCtx.Current);
    stackCtx.Log.Add($"landed {stackCtx.Current} on {stackCtx.Into}");
  }

  public static void ParkChild(StackCtx stackCtx, bool blocked)
  {
    stackCtx.Parked.RemoveAll(parked => parked.Id == stackCtx.Current);
    stackCtx.Parked.Add((stackCtx.Current, blocked));
    stackCtx.Log.Add($"task-work {stackCtx.Current}: walk-set parked{(blocked ? " (blocked)" : string.Empty)}. The set continues.");
  }

  public static void Summarize(StackCtx stackCtx) =>
    stackCtx.Log.Add($"summary landed [{string.Join(", ", stackCtx.Landed.Order())}] parked [{string.Join(", ", stackCtx.Parked.Select(static parked => parked.Id).Order())}]");

  public static void OpenMasterPr(StackCtx stackCtx) => stackCtx.Log.Add($"master PR [{string.Join(", ", stackCtx.Landed.Order())}]");

  public static void StackCascadeDone(StackCtx stackCtx) => stackCtx.Log.Add($"cascade done [{string.Join(", ", stackCtx.Landed.Order())}]");
}

public static class SetGuards
{
  public static bool HasNext(StackCtx stackCtx) => stackCtx.NextIndex(stackCtx.Index) >= 0;

  public static bool ChildIsJournaled(StackCtx stackCtx) => stackCtx.Journaled.Contains(stackCtx.Current);

  public static bool NothingLanded(StackCtx stackCtx) => stackCtx.Parked.Count > 0 && stackCtx.Landed.Count == 0;

  public static bool ContinuesAfterFailure(StackCtx stackCtx) => !stackCtx.FailFast && HasNext(stackCtx);
}

public sealed partial class TaskWorkMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<TaskWorkState, StackCtx>("task-work")
      .EntryPoint("claim", to: TaskWorkState.Claiming)
      .EntryPoint("resume", to: TaskWorkState.Implementing)
      .ExitPoint("done")
      .ExitPoint("parked")
      .ExitPoint("blocked")
      .ExitPoint("failed")
      .Initial(TaskWorkState.Running)
      .State(TaskWorkState.Running, stateBuilder => stateBuilder
        .Initial(TaskWorkState.Claiming)
        .On<NodeFailed>().ExitVia("failed").Effect(TaskWorkActions.RecordFailure).Done()
        .State(TaskWorkState.Claiming, claimingStateBuilder => claimingStateBuilder
          .Entry(TaskWorkActions.Claim)
          .OnCompletion().GoTo(TaskWorkState.Implementing).Effect(TaskWorkActions.LandClaim).Done())
        .State(TaskWorkState.Implementing, implementingStateBuilder => implementingStateBuilder
          .Entry(TaskWorkActions.Implement)
          .On<Answer>().When(TaskWorkGuards.IsDone).GoTo(TaskWorkState.Reviewing).Done()
          .On<Answer>().When(TaskWorkGuards.IsBlocked).ExitVia("blocked").Done())
        .State(TaskWorkState.Reviewing, reviewingStateBuilder => reviewingStateBuilder
          .Entry(TaskWorkActions.Review)
          .On<Answer>().When(TaskWorkGuards.IsDone).GoTo(TaskWorkState.OpeningPr).Done()
          .On<Answer>().When(TaskWorkGuards.IsBlocked).ExitVia("blocked").Done())
        .State(TaskWorkState.OpeningPr, openingPrStateBuilder => openingPrStateBuilder
          .Entry(TaskWorkActions.OpenPr)
          .OnCompletion().GoTo(TaskWorkState.AwaitingMerge).Done())
        .State(TaskWorkState.AwaitingMerge, awaitingMergeStateBuilder => awaitingMergeStateBuilder
          .Entry(TaskWorkActions.HumanMergeGate)
          .On<MergeApproved>().GoTo(TaskWorkState.Merging).Done()
          .On<MergeWithheld>().ExitVia("parked").Done())
        .State(TaskWorkState.Merging, mergingStateBuilder => mergingStateBuilder
          .Entry(TaskWorkActions.Merge)
          .OnCompletion().GoTo(TaskWorkState.MarkingDone).Done())
        .State(TaskWorkState.MarkingDone, markingDoneStateBuilder => markingDoneStateBuilder
          .Entry(TaskWorkActions.MarkDone)
          .OnCompletion().GoTo(TaskWorkState.Collecting).Done())
        .State(TaskWorkState.Collecting, collectingStateBuilder => collectingStateBuilder
          .Entry(TaskWorkActions.Collect)
          .OnCompletion().ExitVia("done").Done()))
      .Build();
}

public sealed partial class StackedTaskSetMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<SetState, StackCtx>("stacked-task-set")
      .Initial(SetState.Walking)
      .Submachine<TaskWorkMachine>(SetState.Walking, stateBuilder => stateBuilder
        .Entry(SetActions.NextChild)
        .ViaEntry("claim")
        .ViaEntry("resume", when: SetGuards.ChildIsJournaled)
        .ViaExit("done", exitTransitionBuilder => exitTransitionBuilder.When(SetGuards.HasNext).GoTo(SetState.Walking).Effect(SetActions.MergeIntoFeature))
        .ViaExit("done", exitTransitionBuilder => exitTransitionBuilder.Else().GoTo(SetState.Summarizing).Effect(SetActions.MergeIntoFeature))
        .ViaExit("parked", exitTransitionBuilder => exitTransitionBuilder.When(SetGuards.HasNext).GoTo(SetState.Walking).Effect(static stackCtx => SetActions.ParkChild(stackCtx, blocked: false)))
        .ViaExit("parked", exitTransitionBuilder => exitTransitionBuilder.Else().GoTo(SetState.Summarizing).Effect(static stackCtx => SetActions.ParkChild(stackCtx, blocked: false)))
        .ViaExit("blocked", exitTransitionBuilder => exitTransitionBuilder.When(SetGuards.HasNext).GoTo(SetState.Walking).Effect(static stackCtx => SetActions.ParkChild(stackCtx, blocked: true)))
        .ViaExit("blocked", exitTransitionBuilder => exitTransitionBuilder.Else().GoTo(SetState.Summarizing).Effect(static stackCtx => SetActions.ParkChild(stackCtx, blocked: true)))
        .ViaExit("failed", exitTransitionBuilder => exitTransitionBuilder.When(static stackCtx => stackCtx.FailFast).GoTo(SetState.Stopped))
        .ViaExit("failed", exitTransitionBuilder => exitTransitionBuilder.When(SetGuards.ContinuesAfterFailure).GoTo(SetState.Walking).Effect(static stackCtx => SetActions.ParkChild(stackCtx, blocked: false)))
        .ViaExit("failed", exitTransitionBuilder => exitTransitionBuilder.Else().GoTo(SetState.Summarizing).Effect(static stackCtx => SetActions.ParkChild(stackCtx, blocked: false))))
      .State(SetState.Summarizing, stateBuilder => stateBuilder
        .Entry(SetActions.Summarize)
        .OnCompletion().When(SetGuards.NothingLanded).GoTo(SetState.Stopped).Done()
        .OnCompletion().Else().GoTo(SetState.OpeningMasterPr).Done())
      .State(SetState.OpeningMasterPr, stateBuilder => stateBuilder
        .Entry(SetActions.OpenMasterPr)
        .OnCompletion().GoTo(SetState.AwaitingMasterMerge).Done())
      .State(SetState.AwaitingMasterMerge, stateBuilder => stateBuilder
        .On<MasterMerged>().GoTo(SetState.Cascading).Done())
      .State(SetState.Cascading, stateBuilder => stateBuilder
        .OnCompletion().GoTo(SetState.Done).Effect(SetActions.StackCascadeDone).Done())
      .Final(SetState.Stopped)
      .Final(SetState.Done)
      .Build();
}
