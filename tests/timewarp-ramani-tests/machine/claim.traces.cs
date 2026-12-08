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

  private static readonly ClaimIdentity A = new("alice", "m1", "100");
  private static readonly ClaimIdentity B = new("alice", "m1", "200");
  private static readonly ClaimIdentity C = new("bob", "m1", "300");
  private static readonly ClaimIdentity D = new("alice", "m2", "100");
  private static readonly HostFacts Host = new("m1", ProcessId: 999, LivePids: [200, 300, 999]);

  private static (ClaimMachine Machine, ClaimContext Context) Free()
  {
    ClaimMachine machine = new();
    ClaimContext context = new();
    TraceCoverageScope.Track(machine);
    machine.Start(context);
    machine.State.ShouldBe(ClaimState.Free);
    return (machine, context);
  }

  private static (ClaimMachine Machine, ClaimContext Context) ClaimedBy(ClaimIdentity holder)
  {
    ClaimMachine machine = new();
    ClaimContext context = new() { Record = new ClaimRecord(holder, "wt-original", "task/original", AcquiredAt: 1), Clock = 1 };
    machine.Restore(ClaimState.Claimed, context);
    TraceCoverageScope.Track(machine);
    return (machine, context);
  }

  private static void Step(ClaimMachine machine, ISignal signal, ClaimState expected)
  {
    machine.Send(signal);
    machine.State.ShouldBe(expected);
  }

  public static async Task Trace1_Should_ReserveAFreeIdWhenNoKitchenExists()
  {
    (ClaimMachine machine, ClaimContext context) = Free();

    Step(machine, new Reserve(KitchenExists: false), ClaimState.Reserved);

    context.StubPresent.ShouldBeTrue();
    context.Refusals.ShouldBeEmpty();

    (ClaimMachine refused, ClaimContext refusedContext) = Free();
    Step(refused, new Reserve(KitchenExists: true), ClaimState.Free);
    refusedContext.Refusals.ShouldBe(["A kitchen already exists for task 060-004."]);
    await Task.CompletedTask;
  }

  public static async Task Trace2_Should_ClaimAReservedIdAndDropTheStub()
  {
    (ClaimMachine machine, ClaimContext context) = Free();
    Step(machine, new Reserve(KitchenExists: false), ClaimState.Reserved);

    Step(machine, new Claim(A, "wt-a", "task/a", Host), ClaimState.Claimed);

    context.Record.ShouldBe(new ClaimRecord(A, "wt-a", "task/a", AcquiredAt: 1));
    context.StubPresent.ShouldBeFalse();
    context.Log.ShouldBe(["enter Claimed"]);
    await Task.CompletedTask;
  }

  public static async Task Trace3_Should_ReportAlreadyHeldForTheSameSessionWithoutAWrite()
  {
    (ClaimMachine machine, ClaimContext context) = ClaimedBy(A);

    Step(machine, new Claim(A, "wt-other", "task/other", Host), ClaimState.Claimed);

    context.AlreadyHeld.ShouldBeTrue();
    context.Writes.ShouldBe(0);
    context.Record!.Worktree.ShouldBe("wt-original");
    context.Log.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace4_Should_ResumeAClaimWhoseSessionPidIsDead()
  {
    (ClaimMachine machine, ClaimContext context) = ClaimedBy(A);

    Step(machine, new Claim(B, "wt-other", "task/other", Host), ClaimState.Claimed);

    context.Record.ShouldBe(new ClaimRecord(B, "wt-original", "task/original", AcquiredAt: 1));
    context.AlreadyHeld.ShouldBeTrue();
    context.Writes.ShouldBe(1);
    context.Log.ShouldBeEmpty();
    context.Refusals.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace5_Should_RefuseWhenTheHoldersPidIsAlive()
  {
    (ClaimMachine machine, ClaimContext context) = ClaimedBy(B);

    Step(machine, new Claim(A, "wt-a", "task/a", Host), ClaimState.Claimed);

    context.Refusals.ShouldHaveSingleItem().ShouldContain("pid 200 is alive on this machine");
    context.Record!.Identity.ShouldBe(B);
    await Task.CompletedTask;
  }

  public static async Task Trace6_Should_RefuseAForeignHolderWithTheShortText()
  {
    (ClaimMachine machine, ClaimContext context) = ClaimedBy(C);

    Step(machine, new Claim(A, "wt-a", "task/a", Host), ClaimState.Claimed);

    context.Refusals.ShouldBe(["Task 060-004 is claimed by bob on m1 (session 300)."]);
    await Task.CompletedTask;
  }

  public static async Task Trace7_Should_RefuseANamedSessionAndPointAtSteal()
  {
    (ClaimMachine machine, ClaimContext context) = ClaimedBy(new ClaimIdentity("alice", "m1", "x1"));

    Step(machine, new Claim(A, "wt-a", "task/a", Host), ClaimState.Claimed);

    context.Refusals.ShouldHaveSingleItem().ShouldContain("Override only with: ganda kanban steal");
    await Task.CompletedTask;
  }

  public static async Task Trace8_Should_RefuseStealingFromALivePidWithoutForce()
  {
    (ClaimMachine machine, ClaimContext context) = ClaimedBy(B);

    Step(machine, new Steal(A, Force: false, "wt-a", "task/a", Host), ClaimState.Claimed);

    context.Refusals.ShouldHaveSingleItem().ShouldContain("pid 200 is alive on this machine");
    context.Record!.Identity.ShouldBe(B);
    context.Log.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace9_Should_StealWithForceAsAnExternalSelfTransition()
  {
    (ClaimMachine machine, ClaimContext context) = ClaimedBy(B);

    Step(machine, new Steal(A, Force: true, "wt-a", "task/a", Host), ClaimState.Claimed);

    context.Record.ShouldBe(new ClaimRecord(A, "wt-a", "task/a", AcquiredAt: 2));
    context.Log.ShouldBe(["exit Claimed", "enter Claimed"]);
    await Task.CompletedTask;
  }

  public static async Task Trace10_Should_StealFromADeadPid()
  {
    (ClaimMachine machine, ClaimContext context) = ClaimedBy(A);

    Step(machine, new Steal(C, Force: false, "wt-c", "task/c", Host), ClaimState.Claimed);

    context.Record!.Identity.ShouldBe(C);
    await Task.CompletedTask;
  }

  public static async Task Trace11_Should_StealAClaimFromAnotherMachine()
  {
    (ClaimMachine machine, ClaimContext context) = ClaimedBy(D);

    Step(machine, new Steal(A, Force: false, "wt-a", "task/a", Host), ClaimState.Claimed);

    context.Record!.Identity.ShouldBe(A);
    await Task.CompletedTask;
  }

  public static async Task Trace12_Should_UpdateTheLocationForTheHolder()
  {
    (ClaimMachine machine, ClaimContext context) = ClaimedBy(A);

    Step(machine, new UpdateLocation(A, "wt-new", "task/new", Host), ClaimState.Claimed);

    context.Record.ShouldBe(new ClaimRecord(A, "wt-new", "task/new", AcquiredAt: 1));
    context.Log.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Trace13_Should_RefuseUpdateLocationForAForeignHolder()
  {
    (ClaimMachine machine, ClaimContext context) = ClaimedBy(C);

    Step(machine, new UpdateLocation(A, "wt-new", "task/new", Host), ClaimState.Claimed);

    context.Refusals.ShouldBe(["Task 060-004 is claimed by bob on m1 (session 300)."]);
    context.Record!.Worktree.ShouldBe("wt-original");
    await Task.CompletedTask;
  }

  public static async Task Trace14_Should_RefuseUpdateLocationWhenNotClaimed()
  {
    (ClaimMachine machine, ClaimContext context) = Free();

    Step(machine, new UpdateLocation(A, "wt-new", "task/new", Host), ClaimState.Free);

    context.Refusals.ShouldBe(["Task 060-004 is not claimed."]);
    await Task.CompletedTask;
  }

  public static async Task Trace15_Should_ReleaseAnyClaim()
  {
    (ClaimMachine machine, ClaimContext context) = ClaimedBy(C);

    Step(machine, new Release(), ClaimState.Free);

    context.Record.ShouldBeNull();
    context.Log.ShouldBe(["exit Claimed"]);

    int writes = context.Writes;
    Step(machine, new Release(), ClaimState.Free);
    context.Writes.ShouldBe(writes);
    machine.Discarded.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task RemainingRows_Should_MatchTheTable()
  {
    (ClaimMachine allocate, ClaimContext allocateContext) = Free();
    Step(allocate, new AllocateAndClaim(A, "wt-a", "task/a", KitchenExists: false), ClaimState.Claimed);
    allocateContext.Record!.Identity.ShouldBe(A);

    (ClaimMachine allocateRefused, ClaimContext allocateRefusedContext) = Free();
    Step(allocateRefused, new AllocateAndClaim(A, "wt-a", "task/a", KitchenExists: true), ClaimState.Free);
    allocateRefusedContext.Refusals.ShouldHaveSingleItem();

    (ClaimMachine reserved, ClaimContext reservedContext) = Free();
    Step(reserved, new Reserve(KitchenExists: false), ClaimState.Reserved);
    Step(reserved, new UpdateLocation(A, "wt", "b", Host), ClaimState.Reserved);
    Step(reserved, new Release(), ClaimState.Free);
    reservedContext.StubPresent.ShouldBeFalse();
    reservedContext.Refusals.ShouldBe(["Task 060-004 is not claimed."]);

    (ClaimMachine stealFree, ClaimContext stealFreeContext) = Free();
    Step(stealFree, new Steal(C, Force: false, "wt-c", "task/c", Host), ClaimState.Claimed);
    stealFreeContext.Record!.Identity.ShouldBe(C);
    await Task.CompletedTask;
  }

  public static async Task Guards_Should_MatchGandaOnTheExampleIdentities()
  {
    ClaimRecord heldByA = new(A, "wt", "b", 1);
    ClaimRecord heldByB = new(B, "wt", "b", 1);

    ClaimGuards.IsHeldBy(heldByA, B).ShouldBeTrue();
    ClaimGuards.IsHeldBy(heldByA, C).ShouldBeFalse();
    ClaimGuards.IsHeldBy(heldByA, D).ShouldBeFalse();
    ClaimGuards.IsHeldBySession(heldByA, A).ShouldBeTrue();
    ClaimGuards.IsHeldBySession(heldByA, B).ShouldBeFalse();
    ClaimGuards.IsDeadPidOnThisMachine(heldByA, Host).ShouldBeTrue();
    ClaimGuards.IsDeadPidOnThisMachine(heldByB, Host).ShouldBeFalse();
    ClaimGuards.IsDeadPidOnThisMachine(new ClaimRecord(D, "wt", "b", 1), Host).ShouldBeFalse();
    ClaimGuards.MayResume(heldByA, B, Host).ShouldBeTrue();
    ClaimGuards.MayResume(heldByB, A, Host).ShouldBeFalse();
    ClaimGuards.LiveStealRefusal(new ClaimContext { Record = heldByB }, new Steal(B, Force: false, "wt", "b", Host)).ShouldBeNull();
    ClaimGuards.LiveStealRefusal(new ClaimContext { Record = new ClaimRecord(new ClaimIdentity("alice", "m1", "999"), "wt", "b", 1) }, new Steal(C, Force: false, "wt", "b", Host))
      .ShouldBeNull();
    await Task.CompletedTask;
  }
}
