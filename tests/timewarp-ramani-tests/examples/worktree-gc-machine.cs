#region Purpose
// The 060-007 validation example, part A: ganda's worktree gc lifecycle as a Ramani machine with
// deferral, state invariants and completion transitions, modelled locally (no ganda reference).
// Source: kanban/.../060-007-.../example.md, "Part A: worktree gc" (states, invariants, DSL sketch).
#endregion
#region Design
// States and signals follow example.md's tables and DSL sketch:
//   InProgress, PrOpen (defer GcRequest) -> Merged -> Collecting (composite: Releasing, Removing,
//   DeletingBranch, each left by completion) -> Collected; GcRefused (completes back to Merged);
//   Abandonable (defers GcRequest) -> Archived (final).
// Context facts are what ganda reads from git, gh and the claim store before a step (060-004:
// impure facts belong to the host). Proof is three-valued (Proven, Failed, Unknown); Unknown never
// passes (example.md, MergedOrAbandoned).
//
// Differences from the sketch, each because Ramani or UML 2.5.1 decides it:
// - InProgress's `.On<GcRequest>().Defer()` is `.Defer<GcRequest>()`, the one deferral form.
// - Merged's two GcRequest rows: the second one is `.Else()`, not unguarded. An unguarded row beside
//   a guarded one is SM003 (060-004: guards of one trigger are mutually exclusive).
// - Releasing's two completion rows: the second is `.Else()` for the same reason.
// - The sketch's `.Invariant(...).OnViolation().GoTo(S.GcRefused)` after each invariant is one
//   `.OnViolation()` on Collecting: a state's violation handlers apply to all its invariants, and the
//   effect builds the refusal message from which invariant failed (InvariantViolated.Invariant).
// - Abandonable defers GcRequest. The example says a request queued before PrClosedUnmerged "stays
//   queued"; in UML a deferred event is released when the configuration no longer defers it
//   (14.2.3.4.4), so the state that keeps it must say so. Archived does not defer it: the request is
//   discarded there (reported to OnUnhandled).
// - The example's Abandon signal is AbandonRequest here (Abandon is taken by the 060-004 example).
// - A7 (a progress write after Collected) is the "raise a signal" option: the host sends
//   ProgressWrite and Collected drops it with an internal transition that reports it. It is not an
//   invariant: nothing this machine does causes the write.
// - The deferral of gc is a proposal (example.md); ganda's gc is a one-shot function that refuses an
//   open PR. These tests check the proposal's semantics, not current ganda behavior.
// Entry behaviors log their action, so a trace asserts the order of irreversible steps.
//
// GcRequest:
// A request to collect the task's worktree (ganda worktree gc).
//
// ProgressWrite:
// A progress writer tried to append under the worktree path (example A7).
//
// NoReleaseWithoutProof:
// Unknown is not Proven, so it never passes (example.md: "Unknown must not count as holding").
//
// Refuse:
// The refusal texts of task-finish-service.cs and worktree-gc-service.cs, by failed invariant.
//
// OnUnhandled:
// Abandon in any other state is refused by state (task-finish-service.cs:1720); a GcRequest
// released into Archived is discarded. Both are reported here.
#endregion

namespace RamaniExamples;

public enum GcState
{
  InProgress,
  PrOpen,
  Merged,
  Collecting,
  Releasing,
  Removing,
  DeletingBranch,
  Collected,
  GcRefused,
  Abandonable,
  Archived,
}

public enum ProofRead
{
  Unknown,
  Proven,
  Failed,
}

public sealed record GcRequest : ISignal;

public sealed record PrOpened : ISignal;

public sealed record PrMerged : ISignal;

public sealed record PrClosedUnmerged : ISignal;

public sealed record AbandonRequest : ISignal;

public sealed record ProgressWrite(string Path) : ISignal;

public sealed class GcCtx
{
  public string Branch { get; set; } = "task/123-x";

  public bool Foreign { get; set; }

  public ProofRead ProofRead { get; set; } = ProofRead.Proven;

  public bool SkipProof { get; set; }

  public bool PathPresent { get; set; } = true;

  public bool Dirty { get; set; }

  public bool ClaimHeld { get; set; } = true;

  public bool BranchExists { get; set; } = true;

  public string? Refusal { get; set; }

  public List<string> Log { get; } = [];
}

public static class GcInvariants
{
  public static bool NoReleaseWithoutProof(GcCtx gcCtx) => gcCtx.ProofRead == ProofRead.Proven || gcCtx.SkipProof;

  public static bool ProofIsNotUnknown(GcCtx gcCtx) => gcCtx.ProofRead != ProofRead.Unknown;

  public static bool CleanTree(GcCtx gcCtx) => !gcCtx.PathPresent || !gcCtx.Dirty;

  public static bool OwnClaim(GcCtx gcCtx) => !gcCtx.Foreign;

  public static bool IsCollected(GcCtx gcCtx) => !gcCtx.PathPresent && !gcCtx.ClaimHeld;
}

public static class GcActions
{
  public static void ReleaseClaim(GcCtx gcCtx)
  {
    gcCtx.ClaimHeld = false;
    gcCtx.Log.Add("ReleaseClaim");
  }

  public static void RemoveWorktree(GcCtx gcCtx)
  {
    gcCtx.PathPresent = false;
    gcCtx.Log.Add("RemoveWorktree");
  }

  public static void DeleteLocalBranch(GcCtx gcCtx)
  {
    gcCtx.BranchExists = false;
    gcCtx.Log.Add("DeleteLocalBranch");
  }

  public static void Refuse(GcCtx gcCtx, InvariantViolated violationInvariantViolated)
  {
    gcCtx.Refusal = violationInvariantViolated.Invariant switch
    {
      "NoReleaseWithoutProof" when !gcCtx.PathPresent => $"worktree missing and branch '{gcCtx.Branch}' is not proven merged into origin/master",
      "NoReleaseWithoutProof" => $"branch '{gcCtx.Branch}' is not proven merged into origin/master",
      "ProofIsNotUnknown" => "merge proof is unknown; refusing",
      "CleanTree" => "worktree has uncommitted changes",
      _ => violationInvariantViolated.Invariant,
    };
    gcCtx.Log.Add($"violation {violationInvariantViolated.State}.{violationInvariantViolated.Invariant}");
  }
}

public sealed partial class WorktreeGcMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<GcState, GcCtx>("task-gc")
      .Initial(GcState.InProgress)
      .State(GcState.InProgress, stateBuilder => stateBuilder
        .Defer<GcRequest>()
        .On<PrOpened>().GoTo(GcState.PrOpen).Done())
      .State(GcState.PrOpen, stateBuilder => stateBuilder
        .Defer<GcRequest>()
        .On<PrMerged>().GoTo(GcState.Merged).Done()
        .On<PrClosedUnmerged>().GoTo(GcState.Abandonable).Done())
      .State(GcState.Merged, stateBuilder => stateBuilder
        .On<GcRequest>().When(static (gcCtx, _) => gcCtx.Foreign).Internal().Effect(static (gcCtx, _) => gcCtx.Log.Add("Skip foreign claim")).Done()
        .On<GcRequest>().Else().GoTo(GcState.Collecting).Done())
      .State(GcState.Collecting, stateBuilder => stateBuilder
        .Invariant(GcInvariants.NoReleaseWithoutProof, "NoReleaseWithoutProof")
        .Invariant(GcInvariants.ProofIsNotUnknown, "ProofIsNotUnknown")
        .Invariant(GcInvariants.CleanTree, "CleanTree")
        .OnViolation().GoTo(GcState.GcRefused).Effect(GcActions.Refuse).Done()
        .Initial(GcState.Releasing)
        .State(GcState.Releasing, releasingStateBuilder => releasingStateBuilder
          .Invariant(GcInvariants.OwnClaim, "OwnClaim")
          .Entry(GcActions.ReleaseClaim)
          .OnCompletion().When(static gcCtx => gcCtx.PathPresent).GoTo(GcState.Removing).Done()
          .OnCompletion().Else().GoTo(GcState.DeletingBranch).Done())
        .State(GcState.Removing, removingStateBuilder => removingStateBuilder
          .Entry(GcActions.RemoveWorktree)
          .OnCompletion().GoTo(GcState.DeletingBranch).Done())
        .State(GcState.DeletingBranch, deletingBranchStateBuilder => deletingBranchStateBuilder
          .Entry(GcActions.DeleteLocalBranch)
          .OnCompletion().GoTo(GcState.Collected).Done()))
      .State(GcState.Collected, stateBuilder => stateBuilder
        .Invariant(GcInvariants.IsCollected, "Collected")
        .Entry(static gcCtx => gcCtx.Log.Add("entry Collected"))
        .On<GcRequest>().Internal().Effect(static (gcCtx, _) => gcCtx.Log.Add("already gone")).Done()
        .On<ProgressWrite>().Internal().Effect(static (gcCtx, progressWrite) => gcCtx.Log.Add($"dropped write under removed worktree: {progressWrite.Path}")).Done())
      .State(GcState.GcRefused, stateBuilder => stateBuilder
        .Entry(static gcCtx => gcCtx.Log.Add($"refused: {gcCtx.Refusal}"))
        .OnCompletion().GoTo(GcState.Merged).Done())
      .State(GcState.Abandonable, stateBuilder => stateBuilder
        .Defer<GcRequest>()
        .On<AbandonRequest>().GoTo(GcState.Archived).Done())
      .Final(GcState.Archived)
      .Build();

  partial void OnUnhandled(ISignal signal, GcState gcState) => MachineContext.Log.Add($"unhandled {signal.GetType().Name} in {gcState}");
}
