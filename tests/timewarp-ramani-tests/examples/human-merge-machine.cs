#region Purpose
// The 060-007 validation example, part B: ganda's human-merge gate as a Ramani machine, modelled
// locally (no ganda reference). Source: kanban/.../060-007-.../example.md, "Part B: human-merge gate".
#endregion
#region Design
// States follow example.md's table and DSL sketch: Working (defers MergeVerb) -> AwaitingHumanMerge
// (the gate parks; journal "human-merge") -> Merging -> KanbanDone -> LandDone -> Gc -> Finished
// (journal "gc"), each tail hop a completion transition; Refused when branch-pushed fails.
// Journal is the walk's root journal as node ids, so RootAwaitsHumanMerge (human-merge-resume.cs
// 501-518) is checked on it after each step.
//
// Differences from the sketch, each because Ramani or UML 2.5.1 decides it:
// - Working's second WalkReachedGate row is `.Else()`, not unguarded (SM003).
// - B4's invariant: ClaimWorktreeExists on AwaitingHumanMerge with guarded violation transitions,
//   "-> MergedElsewhereTail when the PR is merged, else -> Refused" (the sketch's data-dependent
//   handler). Ramani checks invariants at the start of each step, so the worktree removed while the
//   gate was parked is found before MergeVerb is dispatched and before Merging's entry behavior runs.
// - MergedElsewhereTail (B4, merged PR): notes that it does not re-claim, then completes into the
//   Merging tail (merge, kanban-done, land, gc), as human-merge-resume.cs 17-20 does.
// - Refused waits for the walk to reach the gate again (`WalkReachedGate`, guarded like Working),
//   so a refusal is not a dead end (SM010) and a pushed branch can still park.
// - Gc is an entry behavior here; as a submachine (Part A) it is 060-009.
// - B2 differs from current ganda on purpose: ganda runs a mechanical merge when MergeVerb arrives
//   before the walk journals human-merge; the sketch defers it until the gate parks, which closes the
//   gap example.md names.
//
// WalkReachedGate:
// The walk reached the human-merge node.
//
// MergeVerb:
// `ganda pr merge`: the human's merge signal, a later process.
//
// RootAwaitsHumanMerge:
// Human-merge-resume.cs 501-518: a root `human-merge` entry and no root `gc` entry.
#endregion

namespace RamaniExamples;

public enum MergeState
{
  Working,
  AwaitingHumanMerge,
  Merging,
  KanbanDone,
  LandDone,
  Gc,
  Finished,
  Refused,
  MergedElsewhereTail,
}

public sealed record WalkReachedGate : ISignal;

public sealed record MergeVerb : ISignal;

public sealed class MergeCtx
{
  public bool BranchPushed { get; set; } = true;

  public bool ClaimWorktreeExists { get; set; } = true;

  public bool PrMerged { get; set; }

  public List<string> Journal { get; } = [];

  public List<string> Log { get; } = [];

  public bool RootAwaitsHumanMerge => Journal.Contains("human-merge") && !Journal.Contains("gc");
}

public static class MergeActions
{
  public static void RecordPark(MergeCtx mergeCtx)
  {
    mergeCtx.Journal.Add("human-merge");
    mergeCtx.Log.Add("RecordPark");
  }

  public static void Merge(MergeCtx mergeCtx)
  {
    mergeCtx.PrMerged = true;
    mergeCtx.Log.Add("Merge");
  }

  public static void Collect(MergeCtx mergeCtx)
  {
    mergeCtx.Journal.Add("gc");
    mergeCtx.Log.Add("Collect");
  }
}

public sealed partial class HumanMergeMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<MergeState, MergeCtx>("human-merge")
      .Initial(MergeState.Working)
      .State(MergeState.Working, stateBuilder => stateBuilder
        .Defer<MergeVerb>()
        .On<WalkReachedGate>().When(static (mergeCtx, _) => mergeCtx.BranchPushed).GoTo(MergeState.AwaitingHumanMerge).Done()
        .On<WalkReachedGate>().Else().GoTo(MergeState.Refused).Done())
      .State(MergeState.AwaitingHumanMerge, stateBuilder => stateBuilder
        .Entry(MergeActions.RecordPark)
        .Invariant(static mergeCtx => mergeCtx.ClaimWorktreeExists, "ClaimWorktreeExists")
        .OnViolation().When(static (mergeCtx, _) => mergeCtx.PrMerged).GoTo(MergeState.MergedElsewhereTail).Done()
        .OnViolation().Else().GoTo(MergeState.Refused).Done()
        .On<MergeVerb>().GoTo(MergeState.Merging).Done())
      .State(MergeState.Merging, stateBuilder => stateBuilder.Entry(MergeActions.Merge).OnCompletion().GoTo(MergeState.KanbanDone).Done())
      .State(MergeState.KanbanDone, stateBuilder => stateBuilder.Entry(static mergeCtx => mergeCtx.Log.Add("MoveDone")).OnCompletion().GoTo(MergeState.LandDone).Done())
      .State(MergeState.LandDone, stateBuilder => stateBuilder.Entry(static mergeCtx => mergeCtx.Log.Add("LandKitchen")).OnCompletion().GoTo(MergeState.Gc).Done())
      .State(MergeState.Gc, stateBuilder => stateBuilder.Entry(MergeActions.Collect).OnCompletion().GoTo(MergeState.Finished).Done())
      .State(MergeState.Refused, stateBuilder => stateBuilder
        .Entry(static mergeCtx => mergeCtx.Log.Add("ReportRefusal"))
        .On<WalkReachedGate>().When(static (mergeCtx, _) => mergeCtx.BranchPushed).GoTo(MergeState.AwaitingHumanMerge).Done())
      .State(MergeState.MergedElsewhereTail, stateBuilder => stateBuilder
        .Entry(static mergeCtx => mergeCtx.Log.Add("merged elsewhere: no re-claim"))
        .OnCompletion().GoTo(MergeState.Merging).Done())
      .Final(MergeState.Finished)
      .Build();

  partial void OnUnhandled(ISignal signal, MergeState mergeState) => MachineContext.Log.Add($"unhandled {signal.GetType().Name} in {mergeState}");
}
