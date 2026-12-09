#region Purpose
// The 060-004 acceptance traces, Part B: every trace in example.md "Expected traces (Part B)" runs
// against the generated ClaimMachine (examples/claim-machine.cs), one test per trace, plus the
// remaining guard outcomes so every guard is exercised both true and false.
#endregion
#region Design
// Identities and process facts are the example's: A = (alice, m1, 100), B = (alice, m1, 200),
// C = (bob, m1, 300), D = (alice, m2, 100); pid 100 is dead and pid 200 alive on m1; the caller
// runs as process 999 on m1. The host passes those facts in every signal (HostFacts).
// "Claimed(X)" starts are Restore(Claimed) with X's record in the context.
// Internal versus external is checked with Claimed's entry and exit log: internal rows leave it
// empty, Steal (external self) writes "exit Claimed", "enter Claimed".
//
// Trace15_Should_ReleaseAnyClaim:
// Free + Release: internal, no write.
//
// RemainingRows_Should_MatchTheTable:
// AllocateAndClaim guard both ways, and Reserved + Release / Steal rows.
//
// Guards_Should_MatchGandaOnTheExampleIdentities:
// The guard functions themselves, both ways, on the example identities (pure functions of the
// record, the caller and the host facts).
#endregion

using RamaniExamples.Claims;

namespace RamaniMachineTests;

[TestTag("Machine")]
public class ClaimTrace_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ClaimTrace_Given_>();

  private static readonly ClaimIdentity AClaimIdentity = new("alice", "m1", "100");
  private static readonly ClaimIdentity BClaimIdentity = new("alice", "m1", "200");
  private static readonly ClaimIdentity CClaimIdentity = new("bob", "m1", "300");
  private static readonly ClaimIdentity DClaimIdentity = new("alice", "m2", "100");
  private static readonly HostFacts HostFacts = new("m1", ProcessId: 999, LivePids: [200, 300, 999]);

  private static (ClaimMachine Machine, ClaimContext Context) Free()
  {
    ClaimMachine claimMachine = new();
    ClaimContext claimContext = new();
    TraceCoverageScope.Track(claimMachine);
    claimMachine.Start(claimContext);
    claimMachine.State.ShouldBe(ClaimState.Free);
    return (claimMachine, claimContext);
  }

  private static (ClaimMachine Machine, ClaimContext Context) ClaimedBy(ClaimIdentity holderClaimIdentity)
  {
    ClaimMachine claimMachine = new();
    ClaimContext claimContext = new() { ClaimRecord = new ClaimRecord(holderClaimIdentity, "wt-original", "task/original", AcquiredAt: 1), Clock = 1 };
    claimMachine.Restore(ClaimState.Claimed, claimContext);
    TraceCoverageScope.Track(claimMachine);
    return (claimMachine, claimContext);
  }

  private static void Step(ClaimMachine claimMachine, ISignal signal, ClaimState expectedClaimState)
  {
    claimMachine.Send(signal);
    claimMachine.State.ShouldBe(expectedClaimState);
  }

  public static async Task Trace1_Should_ReserveAFreeIdWhenNoKitchenExists()
  {
    (ClaimMachine claimMachine, ClaimContext claimContext) = Free();

    Step(claimMachine, new Reserve(KitchenExists: false), ClaimState.Reserved);

    claimContext.StubPresent.ShouldBeTrue();
    claimContext.Refusals.ShouldBeEmpty();

    (ClaimMachine refusedClaimMachine, ClaimContext refusedClaimContext) = Free();
    Step(refusedClaimMachine, new Reserve(KitchenExists: true), ClaimState.Free);
    refusedClaimContext.Refusals.ShouldBe(["A kitchen already exists for task 060-004."]);
    await Task.CompletedTask;
  }

  public static async Task Trace2_Should_ClaimAReservedIdAndDropTheStub()
  {
    (ClaimMachine claimMachine, ClaimContext claimContext) = Free();
    Step(claimMachine, new Reserve(KitchenExists: false), ClaimState.Reserved);

    Step(claimMachine, new Claim(AClaimIdentity, "wt-a", "task/a", HostFacts), ClaimState.Claimed);

    claimContext.ClaimRecord.ShouldBe(new ClaimRecord(AClaimIdentity, "wt-a", "task/a", AcquiredAt: 1));
    claimContext.StubPresent.ShouldBeFalse();
    claimContext.Log.ShouldBe(["enter Claimed"]);
    await Task.CompletedTask;
  }

  public static async Task Trace3_Should_ReportAlreadyHeldForTheSameSessionWithoutAWrite()
  {
    (ClaimMachine claimMachine, ClaimContext claimContext) = ClaimedBy(AClaimIdentity);

    Step(claimMachine, new Claim(AClaimIdentity, "wt-other", "task/other", HostFacts), ClaimState.Claimed);

    claimContext.AlreadyHeld.ShouldBeTrue();
    claimContext.Writes.ShouldBe(0);
    claimContext.ClaimRecord!.Worktree.ShouldBe("wt-original");
    claimContext.Log.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace4_Should_ResumeAClaimWhoseSessionPidIsDead()
  {
    (ClaimMachine claimMachine, ClaimContext claimContext) = ClaimedBy(AClaimIdentity);

    Step(claimMachine, new Claim(BClaimIdentity, "wt-other", "task/other", HostFacts), ClaimState.Claimed);

    claimContext.ClaimRecord.ShouldBe(new ClaimRecord(BClaimIdentity, "wt-original", "task/original", AcquiredAt: 1));
    claimContext.AlreadyHeld.ShouldBeTrue();
    claimContext.Writes.ShouldBe(1);
    claimContext.Log.ShouldBeEmpty();
    claimContext.Refusals.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace5_Should_RefuseWhenTheHoldersPidIsAlive()
  {
    (ClaimMachine claimMachine, ClaimContext claimContext) = ClaimedBy(BClaimIdentity);

    Step(claimMachine, new Claim(AClaimIdentity, "wt-a", "task/a", HostFacts), ClaimState.Claimed);

    claimContext.Refusals.ShouldHaveSingleItem().ShouldContain("pid 200 is alive on this machine");
    claimContext.ClaimRecord!.ClaimIdentity.ShouldBe(BClaimIdentity);
    await Task.CompletedTask;
  }

  public static async Task Trace6_Should_RefuseAForeignHolderWithTheShortText()
  {
    (ClaimMachine claimMachine, ClaimContext claimContext) = ClaimedBy(CClaimIdentity);

    Step(claimMachine, new Claim(AClaimIdentity, "wt-a", "task/a", HostFacts), ClaimState.Claimed);

    claimContext.Refusals.ShouldBe(["Task 060-004 is claimed by bob on m1 (session 300)."]);
    await Task.CompletedTask;
  }

  public static async Task Trace7_Should_RefuseANamedSessionAndPointAtSteal()
  {
    (ClaimMachine claimMachine, ClaimContext claimContext) = ClaimedBy(new ClaimIdentity("alice", "m1", "x1"));

    Step(claimMachine, new Claim(AClaimIdentity, "wt-a", "task/a", HostFacts), ClaimState.Claimed);

    claimContext.Refusals.ShouldHaveSingleItem().ShouldContain("Override only with: ganda kanban steal");
    await Task.CompletedTask;
  }

  public static async Task Trace8_Should_RefuseStealingFromALivePidWithoutForce()
  {
    (ClaimMachine claimMachine, ClaimContext claimContext) = ClaimedBy(BClaimIdentity);

    Step(claimMachine, new Steal(AClaimIdentity, Force: false, "wt-a", "task/a", HostFacts), ClaimState.Claimed);

    claimContext.Refusals.ShouldHaveSingleItem().ShouldContain("pid 200 is alive on this machine");
    claimContext.ClaimRecord!.ClaimIdentity.ShouldBe(BClaimIdentity);
    claimContext.Log.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace9_Should_StealWithForceAsAnExternalSelfTransition()
  {
    (ClaimMachine claimMachine, ClaimContext claimContext) = ClaimedBy(BClaimIdentity);

    Step(claimMachine, new Steal(AClaimIdentity, Force: true, "wt-a", "task/a", HostFacts), ClaimState.Claimed);

    claimContext.ClaimRecord.ShouldBe(new ClaimRecord(AClaimIdentity, "wt-a", "task/a", AcquiredAt: 2));
    claimContext.Log.ShouldBe(["exit Claimed", "enter Claimed"]);
    await Task.CompletedTask;
  }

  public static async Task Trace10_Should_StealFromADeadPid()
  {
    (ClaimMachine claimMachine, ClaimContext claimContext) = ClaimedBy(AClaimIdentity);

    Step(claimMachine, new Steal(CClaimIdentity, Force: false, "wt-c", "task/c", HostFacts), ClaimState.Claimed);

    claimContext.ClaimRecord!.ClaimIdentity.ShouldBe(CClaimIdentity);
    await Task.CompletedTask;
  }

  public static async Task Trace11_Should_StealAClaimFromAnotherMachine()
  {
    (ClaimMachine claimMachine, ClaimContext claimContext) = ClaimedBy(DClaimIdentity);

    Step(claimMachine, new Steal(AClaimIdentity, Force: false, "wt-a", "task/a", HostFacts), ClaimState.Claimed);

    claimContext.ClaimRecord!.ClaimIdentity.ShouldBe(AClaimIdentity);
    await Task.CompletedTask;
  }

  public static async Task Trace12_Should_UpdateTheLocationForTheHolder()
  {
    (ClaimMachine claimMachine, ClaimContext claimContext) = ClaimedBy(AClaimIdentity);

    Step(claimMachine, new UpdateLocation(AClaimIdentity, "wt-new", "task/new", HostFacts), ClaimState.Claimed);

    claimContext.ClaimRecord.ShouldBe(new ClaimRecord(AClaimIdentity, "wt-new", "task/new", AcquiredAt: 1));
    claimContext.Log.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace13_Should_RefuseUpdateLocationForAForeignHolder()
  {
    (ClaimMachine claimMachine, ClaimContext claimContext) = ClaimedBy(CClaimIdentity);

    Step(claimMachine, new UpdateLocation(AClaimIdentity, "wt-new", "task/new", HostFacts), ClaimState.Claimed);

    claimContext.Refusals.ShouldBe(["Task 060-004 is claimed by bob on m1 (session 300)."]);
    claimContext.ClaimRecord!.Worktree.ShouldBe("wt-original");
    await Task.CompletedTask;
  }

  public static async Task Trace14_Should_RefuseUpdateLocationWhenNotClaimed()
  {
    (ClaimMachine claimMachine, ClaimContext claimContext) = Free();

    Step(claimMachine, new UpdateLocation(AClaimIdentity, "wt-new", "task/new", HostFacts), ClaimState.Free);

    claimContext.Refusals.ShouldBe(["Task 060-004 is not claimed."]);
    await Task.CompletedTask;
  }

  public static async Task Trace15_Should_ReleaseAnyClaim()
  {
    (ClaimMachine claimMachine, ClaimContext claimContext) = ClaimedBy(CClaimIdentity);

    Step(claimMachine, new Release(), ClaimState.Free);

    claimContext.ClaimRecord.ShouldBeNull();
    claimContext.Log.ShouldBe(["exit Claimed"]);

    int writes = claimContext.Writes;
    Step(claimMachine, new Release(), ClaimState.Free);
    claimContext.Writes.ShouldBe(writes);
    claimMachine.Discarded.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task RemainingRows_Should_MatchTheTable()
  {
    (ClaimMachine allocateClaimMachine, ClaimContext allocateClaimContext) = Free();
    Step(allocateClaimMachine, new AllocateAndClaim(AClaimIdentity, "wt-a", "task/a", KitchenExists: false), ClaimState.Claimed);
    allocateClaimContext.ClaimRecord!.ClaimIdentity.ShouldBe(AClaimIdentity);

    (ClaimMachine allocateRefusedClaimMachine, ClaimContext allocateRefusedClaimContext) = Free();
    Step(allocateRefusedClaimMachine, new AllocateAndClaim(AClaimIdentity, "wt-a", "task/a", KitchenExists: true), ClaimState.Free);
    allocateRefusedClaimContext.Refusals.ShouldHaveSingleItem();

    (ClaimMachine reservedClaimMachine, ClaimContext reservedClaimContext) = Free();
    Step(reservedClaimMachine, new Reserve(KitchenExists: false), ClaimState.Reserved);
    Step(reservedClaimMachine, new UpdateLocation(AClaimIdentity, "wt", "b", HostFacts), ClaimState.Reserved);
    Step(reservedClaimMachine, new Release(), ClaimState.Free);
    reservedClaimContext.StubPresent.ShouldBeFalse();
    reservedClaimContext.Refusals.ShouldBe(["Task 060-004 is not claimed."]);

    (ClaimMachine stealFreeClaimMachine, ClaimContext stealFreeClaimContext) = Free();
    Step(stealFreeClaimMachine, new Steal(CClaimIdentity, Force: false, "wt-c", "task/c", HostFacts), ClaimState.Claimed);
    stealFreeClaimContext.ClaimRecord!.ClaimIdentity.ShouldBe(CClaimIdentity);
    await Task.CompletedTask;
  }

  public static async Task Guards_Should_MatchGandaOnTheExampleIdentities()
  {
    ClaimRecord heldByAClaimRecord = new(AClaimIdentity, "wt", "b", 1);
    ClaimRecord heldByBClaimRecord = new(BClaimIdentity, "wt", "b", 1);

    ClaimGuards.IsHeldBy(heldByAClaimRecord, BClaimIdentity).ShouldBeTrue();
    ClaimGuards.IsHeldBy(heldByAClaimRecord, CClaimIdentity).ShouldBeFalse();
    ClaimGuards.IsHeldBy(heldByAClaimRecord, DClaimIdentity).ShouldBeFalse();
    ClaimGuards.IsHeldBySession(heldByAClaimRecord, AClaimIdentity).ShouldBeTrue();
    ClaimGuards.IsHeldBySession(heldByAClaimRecord, BClaimIdentity).ShouldBeFalse();
    ClaimGuards.IsDeadPidOnThisMachine(heldByAClaimRecord, HostFacts).ShouldBeTrue();
    ClaimGuards.IsDeadPidOnThisMachine(heldByBClaimRecord, HostFacts).ShouldBeFalse();
    ClaimGuards.IsDeadPidOnThisMachine(new ClaimRecord(DClaimIdentity, "wt", "b", 1), HostFacts).ShouldBeFalse();
    ClaimGuards.MayResume(heldByAClaimRecord, BClaimIdentity, HostFacts).ShouldBeTrue();
    ClaimGuards.MayResume(heldByBClaimRecord, AClaimIdentity, HostFacts).ShouldBeFalse();
    ClaimGuards.LiveStealRefusal(new ClaimContext { ClaimRecord = heldByBClaimRecord }, new Steal(BClaimIdentity, Force: false, "wt", "b", HostFacts)).ShouldBeNull();
    ClaimGuards.LiveStealRefusal(new ClaimContext { ClaimRecord = new ClaimRecord(new ClaimIdentity("alice", "m1", "999"), "wt", "b", 1) }, new Steal(CClaimIdentity, Force: false, "wt", "b", HostFacts))
      .ShouldBeNull();
    await Task.CompletedTask;
  }
}
