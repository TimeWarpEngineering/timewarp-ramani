#region Purpose
// The 060-004 validation example, Part A: ganda's full task transition table (TaskTransition.Build)
// as a Ramani machine with guards, internal transitions, refusal rows and a choice, modelled
// locally (no ganda reference). Source: kanban/.../060-004-.../example.md, Part A.
#endregion
#region Design
// States and the phase-1 signals are the 060-002 example's (task-phase-machine.cs); this machine adds
// the rest of the table. Every row of the example's Part A table is one transition here:
// - guarded external rows: `.When(...)` with the fact in the signal payload. MoveDone carries the
//   merge-proof result (MergedToDefault), Abandon the pull request state, StackCascade whether the
//   feature chain reached the default branch. The host reads git and GitHub before it sends the
//   signal (060-004 decision: impure facts go in the payload, see StateMachineBuilder Design).
// - re-runs and parks ("do not change the phase by themselves"): internal transitions, so no exit or
//   entry behavior runs (UML 2.5.1 14.2.3.8.1).
// - refusals: an internal transition whose effect records a Refusal (reason, legal command) on the
//   context. `Refuse` in the example sketch is not UML; an internal transition with an effect is,
//   and it keeps the refusal in the transition table where the diagram shows it. A refusal for a
//   guard that does not hold is the Else row beside it (InProgress + MoveDone without proof).
//   Pairs with no row at all are discarded (14.2.3.9.1) and reach OnUnhandled, which records the
//   signals legal in that state, as in 060-002.
// - compound rewrite (trace 10): `move:in-progress` from Backlog or ToDo is one external transition
//   whose effect writes the claim, not two transitions for one signal. UML runs one compound
//   transition per event (14.2.3.9.1); the claim write is that transition's effect.
// - phase derivation choice: `ObservePr` reports the pull request state the host read. When it is
//   Open or MergedToDefault, the transition records it on the context (effect) and a choice picks
//   PrOpen or Merged by reading the context after the effect, the dynamic evaluation of 14.2.3.7.
//   Any other state is an internal no-op (the Else row), so InProgress is not exited and re-entered.
//   The example's Unknown sentinel is not a state: the host refuses before sending ObservePr when it
//   cannot read the pull request ("retry when gh can read the pull request").
//
// Differences from example.md, spec first:
// - Archived is a plain State here, not the FinalState of 060-002: the table gives it an idempotent
//   internal `Archive` row and a `Claim` refusal row, and a FinalState has no outgoing transitions
//   (14.5.2.5 no_outgoing_transitions).
// - The InProgress `Archive` and PrOpen `MoveInProgress` rows come from the 060-002 (phase-1) table.
#endregion

namespace RamaniExamples;

public enum PrState
{
  Absent,
  Open,
  ClosedUnmerged,
  MergedToDefault,
}

public sealed record MoveDone(bool MergedToDefault) : ISignal;

public sealed record Abandon(PrState PrState) : ISignal;

public sealed record OpenPr : ISignal;

public sealed record HumanMerge : ISignal;

public sealed record Merge : ISignal;

public sealed record StackCascade(bool FeatureChainMerged) : ISignal;

public sealed record ObservePr(PrState PrState) : ISignal;

public sealed record Refusal(string Reason, string Legal);

public static class TaskRefusals
{
  public const string FinishNeedsMergeProof = "Finish needs merge proof: the pull request has not merged to the default branch.";
  public const string OpenPrNotDone = "Move to done waits until the pull request has merged to the default branch.";
  public const string OpenPrNotParked = "An open pull request is not parked with kanban archive.";
  public const string MergedGoesToDone = "Merged work goes to done.";
  public const string DoneIsNotClaimed = "A done task is not claimed.";
  public const string ClosedIsNotClaimed = "A collected or archived task is not claimed.";
  public const string CascadeWaitsForFeature = "A stacked child merges only after its feature branch has merged.";
  public const string AbandonWaitsForClose = "Abandon waits until the pull request is closed without merging.";

  public const string MergeThenDone = "ganda pr merge --task-id {id}, then ganda kanban done {id}";
  public const string CloseThenAbandon = "gh pr close, then ganda worktree gc --task-id {id} --abandon";
  public const string KanbanDone = "ganda kanban done {id}";
  public const string MoveInProgress = "ganda kanban move {id} in-progress";
  public const string None = "none";
}

public sealed class TaskTransitionContext
{
  public string TaskId { get; init; } = "060-004";

  public PrState PullRequestPrState { get; set; }

  public List<string> Log { get; } = [];

  public List<Refusal> Refusals { get; } = [];

  public void Write(string what) => Log.Add(what);

  public void Refuse(string reason, string legal) => Refusals.Add(new Refusal(reason, legal.Replace("{id}", TaskId, StringComparison.Ordinal)));
}

public sealed partial class TaskTransitionMachine
{
  public List<string> Discarded { get; } = [];

  public static StateMachineDefinition Definition() =>
    Machine.Named<TaskPhase, TaskTransitionContext>("task-transition")
      .Initial(TaskPhase.Backlog)
      .State(TaskPhase.Backlog)
        .On<MoveToDo>().GoTo(TaskPhase.ToDo).Done()
        .On<Claim>().GoTo(TaskPhase.Claimed).Done()
        .On<MoveInProgress>().GoTo(TaskPhase.InProgress).Effect(static (taskTransitionContext, _) => taskTransitionContext.Write("write claim")).Done()
        .On<Archive>().GoTo(TaskPhase.Archived).Done()
        .Done()
      .State(TaskPhase.ToDo)
        .On<MoveBacklog>().GoTo(TaskPhase.Backlog).Done()
        .On<Claim>().GoTo(TaskPhase.Claimed).Done()
        .On<MoveInProgress>().GoTo(TaskPhase.InProgress).Effect(static (taskTransitionContext, _) => taskTransitionContext.Write("write claim")).Done()
        .On<Archive>().GoTo(TaskPhase.Archived).Done()
        .Done()
      .State(TaskPhase.Claimed)
        .On<MoveBacklog>().GoTo(TaskPhase.Backlog).Done()
        .On<MoveToDo>().GoTo(TaskPhase.ToDo).Done()
        .On<MoveInProgress>().GoTo(TaskPhase.InProgress).Done()
        .On<Archive>().GoTo(TaskPhase.Archived).Done()
        .On<Claim>().Internal().Effect(static (taskTransitionContext, _) => taskTransitionContext.Write("write claim")).Done()
        .Done()
      .State(TaskPhase.InProgress)
        .Entry(static taskTransitionContext => taskTransitionContext.Write("write in-progress column"))
        .On<MoveDone>().When(static (_, moveDone) => moveDone.MergedToDefault).GoTo(TaskPhase.Done).Done()
        .On<MoveDone>().Else().Internal()
          .Effect(static (taskTransitionContext, _) => taskTransitionContext.Refuse(TaskRefusals.FinishNeedsMergeProof, TaskRefusals.MergeThenDone)).Done()
        .On<Abandon>().When(static (_, abandon) => abandon.PrState == PrState.ClosedUnmerged).GoTo(TaskPhase.Archived).Done()
        .On<OpenPr>().GoTo(TaskPhase.PrOpen).Done()
        .On<HumanMerge>().Internal().Effect(static (taskTransitionContext, _) => taskTransitionContext.Write("park for human merge")).Done()
        .On<Merge>().Internal().Effect(static (taskTransitionContext, _) => taskTransitionContext.Write("stacked child merged into feature branch")).Done()
        .On<Claim>().Internal().Effect(static (taskTransitionContext, _) => taskTransitionContext.Write("write claim")).Done()
        .On<StackCascade>().Internal()
          .Effect(static (taskTransitionContext, _) => taskTransitionContext.Refuse(TaskRefusals.CascadeWaitsForFeature, TaskRefusals.None)).Done()
        .On<ObservePr>().When(static (_, observePr) => observePr.PrState is PrState.Open or PrState.MergedToDefault).GoToChoice("pr-phase")
          .Effect(static (taskTransitionContext, observePr) => taskTransitionContext.PullRequestPrState = observePr.PrState).Done()
        .On<ObservePr>().Else().Internal().Done()
        .On<Archive>().GoTo(TaskPhase.Archived).Done()
        .Done()
      .State(TaskPhase.PrOpen)
        .On<Merge>().GoTo(TaskPhase.Merged).Done()
        .On<OpenPr>().Internal().Done()
        .On<HumanMerge>().Internal().Effect(static (taskTransitionContext, _) => taskTransitionContext.Write("park for human merge")).Done()
        .On<Claim>().Internal().Effect(static (taskTransitionContext, _) => taskTransitionContext.Write("write claim")).Done()
        .On<MoveDone>().Internal().Effect(static (taskTransitionContext, _) => taskTransitionContext.Refuse(TaskRefusals.OpenPrNotDone, TaskRefusals.MergeThenDone)).Done()
        .On<Archive>().Internal().Effect(static (taskTransitionContext, _) => taskTransitionContext.Refuse(TaskRefusals.OpenPrNotParked, TaskRefusals.CloseThenAbandon)).Done()
        .On<StackCascade>().Internal()
          .Effect(static (taskTransitionContext, _) => taskTransitionContext.Refuse(TaskRefusals.CascadeWaitsForFeature, TaskRefusals.None)).Done()
        .On<Abandon>().Internal().Effect(static (taskTransitionContext, _) => taskTransitionContext.Refuse(TaskRefusals.AbandonWaitsForClose, TaskRefusals.CloseThenAbandon)).Done()
        .On<MoveInProgress>().GoTo(TaskPhase.InProgress).Done()
        .Done()
      .State(TaskPhase.Merged)
        .On<MoveDone>().When(static (_, moveDone) => moveDone.MergedToDefault).GoTo(TaskPhase.Done).Done()
        .On<StackCascade>().When(static (_, stackCascade) => stackCascade.FeatureChainMerged).GoTo(TaskPhase.Done).Done()
        .On<Merge>().Internal().Done()
        .On<Claim>().Internal().Effect(static (taskTransitionContext, _) => taskTransitionContext.Write("write claim")).Done()
        .On<Archive>().Internal().Effect(static (taskTransitionContext, _) => taskTransitionContext.Refuse(TaskRefusals.MergedGoesToDone, TaskRefusals.KanbanDone)).Done()
        .On<Abandon>().Internal().Effect(static (taskTransitionContext, _) => taskTransitionContext.Refuse(TaskRefusals.MergedGoesToDone, TaskRefusals.KanbanDone)).Done()
        .Done()
      .State(TaskPhase.Done)
        .Entry(static taskTransitionContext => taskTransitionContext.Write("write done column"))
        .On<MoveDone>().When(static (_, moveDone) => moveDone.MergedToDefault).Internal().Done()
        .On<MoveInProgress>().GoTo(TaskPhase.InProgress).Done()
        .On<Collect>().GoTo(TaskPhase.Collected).Done()
        .On<Archive>().GoTo(TaskPhase.Archived).Done()
        .On<Claim>().Internal().Effect(static (taskTransitionContext, _) => taskTransitionContext.Refuse(TaskRefusals.DoneIsNotClaimed, TaskRefusals.MoveInProgress)).Done()
        .Done()
      .State(TaskPhase.Collected)
        .Entry(static taskTransitionContext => taskTransitionContext.Write("release claim and remove worktree"))
        .On<Archive>().GoTo(TaskPhase.Archived).Done()
        .On<Claim>().Internal().Effect(static (taskTransitionContext, _) => taskTransitionContext.Refuse(TaskRefusals.ClosedIsNotClaimed, TaskRefusals.None)).Done()
        .Done()
      .State(TaskPhase.Archived)
        .On<Archive>().Internal().Done()
        .On<Claim>().Internal().Effect(static (taskTransitionContext, _) => taskTransitionContext.Refuse(TaskRefusals.ClosedIsNotClaimed, TaskRefusals.None)).Done()
        .Done()
      .Choice("pr-phase")
        .When(static (taskTransitionContext, _) => taskTransitionContext.PullRequestPrState == PrState.Open, TaskPhase.PrOpen)
        .Else(TaskPhase.Merged)
        .Done()
      .Build();

  partial void OnUnhandled(ISignal signal, TaskPhase taskPhase)
  {
    string legal = string.Join(", ", SignalsHandledIn(taskPhase).Select(static type => type.Name));
    Discarded.Add($"{taskPhase} + {signal.GetType().Name} (legal: {legal})");
  }
}
