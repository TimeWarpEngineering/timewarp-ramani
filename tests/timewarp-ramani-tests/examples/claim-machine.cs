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

public sealed record ClaimRecord(ClaimIdentity Identity, string Worktree, string Branch, int AcquiredAt);

public sealed record Reserve(bool KitchenExists) : ISignal;

public sealed record AllocateAndClaim(ClaimIdentity Caller, string Worktree, string Branch, bool KitchenExists) : ISignal;

public sealed record Claim(ClaimIdentity Caller, string Worktree, string Branch, HostFacts Host) : ISignal;

public sealed record Steal(ClaimIdentity Caller, bool Force, string Worktree, string Branch, HostFacts Host) : ISignal;

public sealed record Release : ISignal;

public sealed record UpdateLocation(ClaimIdentity Caller, string Worktree, string Branch, HostFacts Host) : ISignal;

public sealed class ClaimContext
{
  public string TaskId { get; init; } = "060-004";

  public ClaimRecord? Record { get; set; }

  public bool StubPresent { get; set; }

  public bool AlreadyHeld { get; set; }

  public int Clock { get; set; }

  public int Writes { get; set; }

  public List<string> Log { get; } = [];

  public List<string> Refusals { get; } = [];

  public void Acquire(ClaimIdentity caller, string worktree, string branch)
  {
    Record = new ClaimRecord(caller, worktree, branch, ++Clock);
    StubPresent = false;
    AlreadyHeld = false;
    Writes++;
  }
}

public static class ClaimGuards
{
  public static bool IsHeldBy(ClaimRecord? record, ClaimIdentity caller) =>
    record is not null && record.Identity.Holder == caller.Holder && record.Identity.Machine == caller.Machine;

  public static bool IsHeldBySession(ClaimRecord? record, ClaimIdentity caller) =>
    IsHeldBy(record, caller) && record!.Identity.Session == caller.Session;

  public static bool IsPidOnThisMachine(ClaimRecord record, HostFacts host, out int pid)
  {
    pid = 0;
    return record.Identity.Machine == host.MachineName
      && int.TryParse(record.Identity.Session, NumberStyles.None, CultureInfo.InvariantCulture, out pid)
      && pid > 0;
  }

  public static bool IsDeadPidOnThisMachine(ClaimRecord record, HostFacts host) =>
    IsPidOnThisMachine(record, host, out int pid) && !host.LivePids.Contains(pid);

  public static bool MayResume(ClaimRecord? record, ClaimIdentity caller, HostFacts host) =>
    IsHeldBySession(record, caller) || (IsHeldBy(record, caller) && IsDeadPidOnThisMachine(record!, host));

  public static string? LiveStealRefusal(ClaimContext context, Steal steal)
  {
    ClaimRecord? existing = context.Record;
    if (steal.Force || existing is null || IsHeldBySession(existing, steal.Caller))
    {
      return null;
    }

    if (!IsPidOnThisMachine(existing, steal.Host, out int pid) || pid == steal.Host.ProcessId || !steal.Host.LivePids.Contains(pid))
    {
      return null;
    }

    return $"Task {context.TaskId} is held by session {pid}, and pid {pid} is alive on this machine. " +
      $"Override only with: ganda kanban steal {context.TaskId} --force";
  }

  public static string ClaimRefusal(ClaimContext context, ClaimIdentity caller, HostFacts host)
  {
    ClaimIdentity holder = context.Record!.Identity;
    string text = $"Task {context.TaskId} is claimed by {holder.Holder} on {holder.Machine} (session {holder.Session}).";
    if (!IsHeldBy(context.Record, caller))
    {
      return text;
    }

    if (IsPidOnThisMachine(context.Record, host, out int pid))
    {
      return host.LivePids.Contains(pid)
        ? $"{text} pid {pid} is alive on this machine."
        : $"{text} pid {pid} is dead on this machine; claim again to resume.";
    }

    return $"{text} Override only with: ganda kanban steal {context.TaskId}";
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
          .Effect(static (ctx, _) => { ctx.StubPresent = true; ctx.Writes++; }).Done()
        .On<Reserve>().Else().Internal().Effect(static (ctx, _) => ctx.Refusals.Add($"A kitchen already exists for task {ctx.TaskId}.")).Done()
        .On<AllocateAndClaim>().When(static (_, allocate) => !allocate.KitchenExists).GoTo(ClaimState.Claimed)
          .Effect(static (ctx, allocate) => ctx.Acquire(allocate.Caller, allocate.Worktree, allocate.Branch)).Done()
        .On<AllocateAndClaim>().Else().Internal().Effect(static (ctx, _) => ctx.Refusals.Add($"A kitchen already exists for task {ctx.TaskId}.")).Done()
        .On<Claim>().GoTo(ClaimState.Claimed).Effect(static (ctx, claim) => ctx.Acquire(claim.Caller, claim.Worktree, claim.Branch)).Done()
        .On<Steal>().GoTo(ClaimState.Claimed).Effect(static (ctx, steal) => ctx.Acquire(steal.Caller, steal.Worktree, steal.Branch)).Done()
        .On<Release>().Internal().Done()
        .On<UpdateLocation>().Internal().Effect(static (ctx, _) => ctx.Refusals.Add($"Task {ctx.TaskId} is not claimed.")).Done()
        .Done()
      .State(ClaimState.Reserved)
        .On<Claim>().GoTo(ClaimState.Claimed).Effect(static (ctx, claim) => ctx.Acquire(claim.Caller, claim.Worktree, claim.Branch)).Done()
        .On<Steal>().GoTo(ClaimState.Claimed).Effect(static (ctx, steal) => ctx.Acquire(steal.Caller, steal.Worktree, steal.Branch)).Done()
        .On<Release>().GoTo(ClaimState.Free).Effect(static (ctx, _) => { ctx.StubPresent = false; ctx.Writes++; }).Done()
        .On<UpdateLocation>().Internal().Effect(static (ctx, _) => ctx.Refusals.Add($"Task {ctx.TaskId} is not claimed.")).Done()
        .Done()
      .State(ClaimState.Claimed)
        .Entry(static ctx => ctx.Log.Add("enter Claimed"))
        .Exit(static ctx => ctx.Log.Add("exit Claimed"))
        .On<Claim>().When(static (ctx, claim) => ClaimGuards.IsHeldBySession(ctx.Record, claim.Caller)).Internal()
          .Effect(static (ctx, _) => ctx.AlreadyHeld = true).Done()
        .On<Claim>()
          .When(static (ctx, claim) => !ClaimGuards.IsHeldBySession(ctx.Record, claim.Caller) && ClaimGuards.MayResume(ctx.Record, claim.Caller, claim.Host))
          .Internal()
          .Effect(static (ctx, claim) =>
          {
            ctx.Record = ctx.Record! with { Identity = claim.Caller };
            ctx.AlreadyHeld = true;
            ctx.Writes++;
          })
          .Done()
        .On<Claim>().Else().Internal().Effect(static (ctx, claim) => ctx.Refusals.Add(ClaimGuards.ClaimRefusal(ctx, claim.Caller, claim.Host))).Done()
        .On<Steal>().When(static (ctx, steal) => ClaimGuards.LiveStealRefusal(ctx, steal) is null).GoTo(ClaimState.Claimed)
          .Effect(static (ctx, steal) => ctx.Acquire(steal.Caller, steal.Worktree, steal.Branch)).Done()
        .On<Steal>().Else().Internal().Effect(static (ctx, steal) => ctx.Refusals.Add(ClaimGuards.LiveStealRefusal(ctx, steal)!)).Done()
        .On<UpdateLocation>().When(static (ctx, update) => ClaimGuards.MayResume(ctx.Record, update.Caller, update.Host)).Internal()
          .Effect(static (ctx, update) =>
          {
            ctx.Record = new ClaimRecord(update.Caller, update.Worktree, update.Branch, ctx.Record!.AcquiredAt);
            ctx.Writes++;
          })
          .Done()
        .On<UpdateLocation>().Else().Internal()
          .Effect(static (ctx, update) => ctx.Refusals.Add(ClaimGuards.ClaimRefusal(ctx, update.Caller, update.Host))).Done()
        .On<Release>().GoTo(ClaimState.Free).Effect(static (ctx, _) => { ctx.Record = null; ctx.Writes++; }).Done()
        .Done()
      .Build();

  partial void OnUnhandled(ISignal signal, ClaimState state) => Discarded.Add($"{state} + {signal.GetType().Name}");
}
