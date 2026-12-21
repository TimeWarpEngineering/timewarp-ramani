#region Purpose
// The 060-004 validation example, Part B: ganda's claim lifecycle on refs/ganda/claims
// (KanbanClaimService, ClaimSessionPid, ClaimRecord) as a Ramani machine, modelled locally (no
// ganda or zana reference). Source: kanban/.../060-004-.../example.md, Part B.
#endregion
#region Design
// States are the record states of one task id: Free, Reserved (stub only), Claimed. Claimed-live,
// claimed-dead-pid and claimed-foreign are not states: they depend on who asks, so they are guards
// over (claim record, caller), as the example recommends.
//
// Context ownership (060-004 decision): ClaimContext is the machine-owned data, the claim record and
// the reserved stub, changed only by transition effects (claim, resume, steal, release, update
// location). Guards only read it.
// Impure facts (060-004 decision): `IsDeadPidOnThisMachine` reads Environment.MachineName,
// Environment.ProcessId and the process table. Here the host observes them before it sends the
// signal and passes them as HostFacts in the payload, so every guard is a pure function of
// (context, signal) and a journaled step replays the same way. The guards keep ganda's names and
// logic (ClaimGuards), with the live reads replaced by HostFacts.
//
// Guard overlap (060-004 decision): ganda's ClaimAsync relies on order (IsHeldBySession is checked
// before MayResume, and MayResume includes IsHeldBySession). Ramani requires sibling guards to be
// mutually exclusive, so the resume row is written `!IsHeldBySession && MayResume`, and the refusal
// is the Else row. Same outcome, no hidden order (difference recorded in the task Results).
//
// Internal versus external self (example.md question 8): AlreadyHeld, resume and UpdateLocation are
// internal transitions (no exit or entry); Steal on Claimed is an external self-transition, so
// Claimed's exit and entry run and the record is replaced with a new AcquiredAt.
// Release keeps ganda's semantics (question 9): unguarded, any caller may release any claim. The
// parent records that as a possible ganda defect; the machine copies it as specified.
// AllocateAndClaim and Reserve allocate a new id in ganda (they create the instance); here they are
// transitions out of Free on that new instance, guarded by "no kitchen exists for the id".
//
// IsHeldBy:
// Claim-record.cs IsHeldBy: holder and machine equal.
//
// IsHeldBySession:
// Claim-record.cs IsHeldBySession: IsHeldBy and session equal.
//
// IsPidOnThisMachine:
// Claim-session-pid.cs: the session is a positive pid on this machine. A named session is neither.
//
// IsDeadPidOnThisMachine:
// Claim-session-pid.cs IsDeadPidOnThisMachine, with the process table read by the host.
//
// MayResume:
// Claim-session-pid.cs MayResume.
//
// LiveStealRefusal:
// Claim-session-pid.cs LiveStealRefusal: null when the steal may go ahead.
//
// ClaimRefusal:
// Claim-session-pid.cs ClaimRefusal.
#endregion

using System.Globalization;

namespace RamaniExamples.Claims;

public enum ClaimState
{
  Free,
  Reserved,
  Claimed,
}

public sealed record ClaimIdentity(string Holder, string Machine, string Session);

public sealed record HostFacts(string MachineName, int ProcessId, IReadOnlyCollection<int> LivePids);

public sealed record ClaimRecord(ClaimIdentity ClaimIdentity, string Worktree, string Branch, int AcquiredAt);

public sealed record Reserve(bool KitchenExists) : ISignal;

public sealed record AllocateAndClaim(ClaimIdentity CallerClaimIdentity, string Worktree, string Branch, bool KitchenExists) : ISignal;

public sealed record Claim(ClaimIdentity CallerClaimIdentity, string Worktree, string Branch, HostFacts HostFacts) : ISignal;

public sealed record Steal(ClaimIdentity CallerClaimIdentity, bool Force, string Worktree, string Branch, HostFacts HostFacts) : ISignal;

public sealed record Release : ISignal;

public sealed record UpdateLocation(ClaimIdentity CallerClaimIdentity, string Worktree, string Branch, HostFacts HostFacts) : ISignal;

public sealed class ClaimContext
{
  public string TaskId { get; init; } = "060-004";

  public ClaimRecord? ClaimRecord { get; set; }

  public bool StubPresent { get; set; }

  public bool AlreadyHeld { get; set; }

  public int Clock { get; set; }

  public int Writes { get; set; }

  public List<string> Log { get; } = [];

  public List<string> Refusals { get; } = [];

  public void Acquire(ClaimIdentity callerClaimIdentity, string worktree, string branch)
  {
    ClaimRecord = new ClaimRecord(callerClaimIdentity, worktree, branch, ++Clock);
    StubPresent = false;
    AlreadyHeld = false;
    Writes++;
  }
}

public static class ClaimGuards
{
  public static bool IsHeldBy(ClaimRecord? claimRecord, ClaimIdentity callerClaimIdentity) =>
    claimRecord is not null && claimRecord.ClaimIdentity.Holder == callerClaimIdentity.Holder && claimRecord.ClaimIdentity.Machine == callerClaimIdentity.Machine;

  public static bool IsHeldBySession(ClaimRecord? claimRecord, ClaimIdentity callerClaimIdentity) =>
    IsHeldBy(claimRecord, callerClaimIdentity) && claimRecord!.ClaimIdentity.Session == callerClaimIdentity.Session;

  public static bool IsPidOnThisMachine(ClaimRecord claimRecord, HostFacts hostFacts, out int pid)
  {
    pid = 0;
    return claimRecord.ClaimIdentity.Machine == hostFacts.MachineName
      && int.TryParse(claimRecord.ClaimIdentity.Session, NumberStyles.None, CultureInfo.InvariantCulture, out pid)
      && pid > 0;
  }

  public static bool IsDeadPidOnThisMachine(ClaimRecord claimRecord, HostFacts hostFacts) =>
    IsPidOnThisMachine(claimRecord, hostFacts, out int pid) && !hostFacts.LivePids.Contains(pid);

  public static bool MayResume(ClaimRecord? claimRecord, ClaimIdentity callerClaimIdentity, HostFacts hostFacts) =>
    IsHeldBySession(claimRecord, callerClaimIdentity) || (IsHeldBy(claimRecord, callerClaimIdentity) && IsDeadPidOnThisMachine(claimRecord!, hostFacts));

  public static string? LiveStealRefusal(ClaimContext claimContext, Steal steal)
  {
    ClaimRecord? existingClaimRecord = claimContext.ClaimRecord;
    if (steal.Force || existingClaimRecord is null || IsHeldBySession(existingClaimRecord, steal.CallerClaimIdentity))
    {
      return null;
    }

    if (!IsPidOnThisMachine(existingClaimRecord, steal.HostFacts, out int pid) || pid == steal.HostFacts.ProcessId || !steal.HostFacts.LivePids.Contains(pid))
    {
      return null;
    }

    return $"Task {claimContext.TaskId} is held by session {pid}, and pid {pid} is alive on this machine. " +
      $"Override only with: ganda kanban steal {claimContext.TaskId} --force";
  }

  public static string ClaimRefusal(ClaimContext claimContext, ClaimIdentity callerClaimIdentity, HostFacts hostFacts)
  {
    ClaimIdentity holderClaimIdentity = claimContext.ClaimRecord!.ClaimIdentity;
    string text = $"Task {claimContext.TaskId} is claimed by {holderClaimIdentity.Holder} on {holderClaimIdentity.Machine} (session {holderClaimIdentity.Session}).";
    if (!IsHeldBy(claimContext.ClaimRecord, callerClaimIdentity))
    {
      return text;
    }

    if (IsPidOnThisMachine(claimContext.ClaimRecord, hostFacts, out int pid))
    {
      return hostFacts.LivePids.Contains(pid)
        ? $"{text} pid {pid} is alive on this machine."
        : $"{text} pid {pid} is dead on this machine; claim again to resume.";
    }

    return $"{text} Override only with: ganda kanban steal {claimContext.TaskId}";
  }
}

public sealed partial class ClaimMachine
{
  public List<string> Discarded { get; } = [];

  public static StateMachineDefinition Definition() =>
    Machine.Named<ClaimState, ClaimContext>("claim")
      .Initial(ClaimState.Free)
      .State(ClaimState.Free)
        .On<Reserve>().When(static (_, reserve) => !reserve.KitchenExists).GoTo(ClaimState.Reserved)
          .Effect(static (claimContext, _) => { claimContext.StubPresent = true; claimContext.Writes++; }).Done()
        .On<Reserve>().Else().Internal().Effect(static (claimContext, _) => claimContext.Refusals.Add($"A kitchen already exists for task {claimContext.TaskId}.")).Done()
        .On<AllocateAndClaim>().When(static (_, allocateAndClaim) => !allocateAndClaim.KitchenExists).GoTo(ClaimState.Claimed)
          .Effect(static (claimContext, allocateAndClaim) => claimContext.Acquire(allocateAndClaim.CallerClaimIdentity, allocateAndClaim.Worktree, allocateAndClaim.Branch)).Done()
        .On<AllocateAndClaim>().Else().Internal().Effect(static (claimContext, _) => claimContext.Refusals.Add($"A kitchen already exists for task {claimContext.TaskId}.")).Done()
        .On<Claim>().GoTo(ClaimState.Claimed).Effect(static (claimContext, claim) => claimContext.Acquire(claim.CallerClaimIdentity, claim.Worktree, claim.Branch)).Done()
        .On<Steal>().GoTo(ClaimState.Claimed).Effect(static (claimContext, steal) => claimContext.Acquire(steal.CallerClaimIdentity, steal.Worktree, steal.Branch)).Done()
        .On<Release>().Internal().Done()
        .On<UpdateLocation>().Internal().Effect(static (claimContext, _) => claimContext.Refusals.Add($"Task {claimContext.TaskId} is not claimed.")).Done()
        .Done()
      .State(ClaimState.Reserved)
        .On<Claim>().GoTo(ClaimState.Claimed).Effect(static (claimContext, claim) => claimContext.Acquire(claim.CallerClaimIdentity, claim.Worktree, claim.Branch)).Done()
        .On<Steal>().GoTo(ClaimState.Claimed).Effect(static (claimContext, steal) => claimContext.Acquire(steal.CallerClaimIdentity, steal.Worktree, steal.Branch)).Done()
        .On<Release>().GoTo(ClaimState.Free).Effect(static (claimContext, _) => { claimContext.StubPresent = false; claimContext.Writes++; }).Done()
        .On<UpdateLocation>().Internal().Effect(static (claimContext, _) => claimContext.Refusals.Add($"Task {claimContext.TaskId} is not claimed.")).Done()
        .Done()
      .State(ClaimState.Claimed)
        .Entry(static claimContext => claimContext.Log.Add("enter Claimed"))
        .Exit(static claimContext => claimContext.Log.Add("exit Claimed"))
        .On<Claim>().When(static (claimContext, claim) => ClaimGuards.IsHeldBySession(claimContext.ClaimRecord, claim.CallerClaimIdentity)).Internal()
          .Effect(static (claimContext, _) => claimContext.AlreadyHeld = true).Done()
        .On<Claim>()
          .When(static (claimContext, claim) => !ClaimGuards.IsHeldBySession(claimContext.ClaimRecord, claim.CallerClaimIdentity) && ClaimGuards.MayResume(claimContext.ClaimRecord, claim.CallerClaimIdentity, claim.HostFacts))
          .Internal()
          .Effect(static (claimContext, claim) =>
          {
            claimContext.ClaimRecord = claimContext.ClaimRecord! with { ClaimIdentity = claim.CallerClaimIdentity };
            claimContext.AlreadyHeld = true;
            claimContext.Writes++;
          })
          .Done()
        .On<Claim>().Else().Internal().Effect(static (claimContext, claim) => claimContext.Refusals.Add(ClaimGuards.ClaimRefusal(claimContext, claim.CallerClaimIdentity, claim.HostFacts))).Done()
        .On<Steal>().When(static (claimContext, steal) => ClaimGuards.LiveStealRefusal(claimContext, steal) is null).GoTo(ClaimState.Claimed)
          .Effect(static (claimContext, steal) => claimContext.Acquire(steal.CallerClaimIdentity, steal.Worktree, steal.Branch)).Done()
        .On<Steal>().Else().Internal().Effect(static (claimContext, steal) => claimContext.Refusals.Add(ClaimGuards.LiveStealRefusal(claimContext, steal)!)).Done()
        .On<UpdateLocation>().When(static (claimContext, updateLocation) => ClaimGuards.MayResume(claimContext.ClaimRecord, updateLocation.CallerClaimIdentity, updateLocation.HostFacts)).Internal()
          .Effect(static (claimContext, updateLocation) =>
          {
            claimContext.ClaimRecord = new ClaimRecord(updateLocation.CallerClaimIdentity, updateLocation.Worktree, updateLocation.Branch, claimContext.ClaimRecord!.AcquiredAt);
            claimContext.Writes++;
          })
          .Done()
        .On<UpdateLocation>().Else().Internal()
          .Effect(static (claimContext, updateLocation) => claimContext.Refusals.Add(ClaimGuards.ClaimRefusal(claimContext, updateLocation.CallerClaimIdentity, updateLocation.HostFacts))).Done()
        .On<Release>().GoTo(ClaimState.Free).Effect(static (claimContext, _) => { claimContext.ClaimRecord = null; claimContext.Writes++; }).Done()
        .Done()
      .Build();

  partial void OnUnhandled(ISignal signal, ClaimState claimState) => Discarded.Add($"{claimState} + {signal.GetType().Name}");
}
