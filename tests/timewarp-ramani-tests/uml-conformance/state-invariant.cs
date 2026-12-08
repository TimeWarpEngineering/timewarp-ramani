#region Purpose
// UML 2.5.1 conformance: state invariants (14.2.3.4, 14.5.9 stateInvariant) and Ramani's
// invariant-violation policy (060-007, StateBuilder Design), on InvariantLogMachine, plus the review
// round-1 fixes: a refused initial state leaves the machine not started (GuardedDeferMachine), and an
// entry that breaks a container's invariant still completes (EntryBreakMachine).
#endregion
#region Design
// UML says what an invariant means ("conditions that are always true when this State is the current
// State", 14.5.9) but not when it is checked or what a violation does; those are Ramani decisions,
// each with a test marked "Ramani": checked before entry, at the start and at the end of each step;
// a violation raises InvariantViolated for `.OnViolation()`; unhandled, a typed exception.
//
// Invariant_Should_BeCheckedBeforeTheEntryBehavior:
// 14.5.9 stateInvariant: "conditions that are always true when this State is the current State".
// Ramani: checked before the state is entered, so a state whose invariant fails is never current:
// neither its entry behavior nor its exit behavior runs.
//
// SeveralInvariants_Should_BeCheckedInDeclarationOrder:
// Ramani: several invariants per state (UML's one Constraint as a named conjunction), checked in
// declaration order; the violation names the first that fails.
//
// Invariant_Should_BeCheckedAtTheEndOfAStep:
// Ramani: invariants of every active state are checked at the end of each step. An effect breaks
// Inner's invariant; Inner has no handler, so its container's handler takes it, exiting both.
//
// Invariant_Should_BeCheckedBeforeTheSignalIsDispatched:
// Ramani: invariants are checked at the start of each step, before the signal is dispatched: a
// fact that drifted between steps is handled first, and the signal then meets the new state.
//
// ContainerViolation_Should_BeHandledBeforeItsSubstates:
// Ramani: outermost first. When a composite and its substate both fail, the composite's violation
// is handled (it exits the substate anyway).
//
// UnhandledViolationOnEntry_Should_ThrowATypedException:
// Ramani: an unhandled violation on entry throws a typed exception naming the state and invariant;
// nothing is rolled back, and the state was not entered.
//
// UnhandledViolationWhileActive_Should_ThrowATypedException:
// Ramani: an unhandled violation of an active state throws at the next step, before dispatch.
//
// ViolationOnEntry_Should_UseOnlyTheStatesOwnHandlers:
// Ramani: on entry only the violated state's own handlers apply. Inner fails on entry; Guarded's
// handlers do not take it, because Inner was never entered.
//
// InitialStateViolation_Should_LeaveTheMachineNotStarted:
// Ramani (review M4): an initial state refused by its invariant, with no handler, leaves nothing
// entered, so Start did not happen: the machine is not started and Start can be called again.
//
// EntryThatBreaksAContainerInvariant_Should_StillComplete:
// Ramani (review M5): at the end of a step the violation found on entry is handled first, then the
// completion events, then every active state's invariants after each completion. An entry that
// breaks its container's invariant does not lose its own completion event.
//
// State_stateInvariant_Should_ListTheNamedConditions:
// 14.5.9 stateInvariant: Build lowers `.Invariant(condition, name)` into the State's invariants.
#endregion

using RamaniExamples;

namespace RamaniUmlConformance;

[TestTag("Uml")]
public class StateInvariant_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<StateInvariant_Given_>();

  private sealed class StepRecorder : IMachineStepObserver
  {
    public List<MachineStep> Steps { get; } = [];

    public void OnStep(MachineStep step) => Steps.Add(step);
  }

  private static (InvariantLogMachine Machine, InvariantCtx Context, StepRecorder Steps) Started(InvariantCtx? context = null)
  {
    InvariantLogMachine machine = new();
    context ??= new InvariantCtx();
    StepRecorder steps = new();
    machine.StepObserver = steps;
    machine.Start(context);
    return (machine, context, steps);
  }

  public static async Task Invariant_Should_BeCheckedBeforeTheEntryBehavior()
  {
    (InvariantLogMachine machine, InvariantCtx context, StepRecorder steps) = Started(new InvariantCtx { Allowed = false });

    machine.Send(new InvariantGo());

    context.Log.ShouldBe(["handled Guarded.Allowed", "entry Refused"]);
    machine.Configuration.ActiveStates.ShouldBe(["Refused"]);
    steps.Steps[^1].Violations.ShouldBe([new InvariantViolated("Guarded", "Allowed")]);
    await Task.CompletedTask;
  }

  public static async Task SeveralInvariants_Should_BeCheckedInDeclarationOrder()
  {
    (InvariantLogMachine machine, InvariantCtx context, _) = Started(new InvariantCtx { Second = false });

    machine.Send(new InvariantGo());

    context.Log.ShouldBe(["held Guarded.Second", "entry Hold"]);
    machine.Configuration.ActiveStates.ShouldBe(["Hold"]);
    await Task.CompletedTask;
  }

  public static async Task Invariant_Should_BeCheckedAtTheEndOfAStep()
  {
    (InvariantLogMachine machine, InvariantCtx context, StepRecorder steps) = Started();
    machine.Send(new InvariantGo());
    context.Log.Clear();

    machine.Send(new InvariantPoke());

    context.Log.ShouldBe(["exit Inner", "exit Guarded", "held Inner.Healthy", "entry Hold"]);
    machine.Configuration.ActiveStates.ShouldBe(["Hold"]);
    steps.Steps[^1].Signal.ShouldBeOfType<InvariantPoke>();
    steps.Steps[^1].Violations.ShouldBe([new InvariantViolated("Inner", "Healthy")]);
    await Task.CompletedTask;
  }

  public static async Task Invariant_Should_BeCheckedBeforeTheSignalIsDispatched()
  {
    (InvariantLogMachine machine, InvariantCtx context, _) = Started();
    machine.Send(new InvariantGo());
    context.Log.Clear();

    context.Allowed = false;
    machine.Send(new InvariantPoke());

    context.Log.ShouldBe(["exit Inner", "exit Guarded", "handled Guarded.Allowed", "entry Refused", "discarded InvariantPoke in Refused"]);
    context.Pokes.ShouldBe(0);
    await Task.CompletedTask;
  }

  public static async Task ContainerViolation_Should_BeHandledBeforeItsSubstates()
  {
    (InvariantLogMachine machine, InvariantCtx context, StepRecorder steps) = Started();
    machine.Send(new InvariantGo());
    context.Allowed = false;
    context.Healthy = false;

    machine.Send(new InvariantPoke());

    steps.Steps[^1].Violations.ShouldBe([new InvariantViolated("Guarded", "Allowed")]);
    machine.Configuration.ActiveStates.ShouldBe(["Refused"]);
    await Task.CompletedTask;
  }

  public static async Task UnhandledViolationOnEntry_Should_ThrowATypedException()
  {
    (InvariantLogMachine machine, InvariantCtx context, _) = Started(new InvariantCtx { Allowed = false });

    MachineInvariantViolatedException violation = Should.Throw<MachineInvariantViolatedException>(() => machine.Send(new InvariantBreak()));

    violation.MachineName.ShouldBe("invariant-log");
    violation.State.ShouldBe("Bare");
    violation.Invariant.ShouldBe("BareAllowed");
    violation.IsOnEntry.ShouldBeTrue();
    context.Log.ShouldNotContain("entry Bare");
    await Task.CompletedTask;
  }

  public static async Task UnhandledViolationWhileActive_Should_ThrowATypedException()
  {
    (InvariantLogMachine machine, InvariantCtx context, _) = Started();
    machine.Send(new InvariantBreak());
    context.Allowed = false;

    MachineInvariantViolatedException violation = Should.Throw<MachineInvariantViolatedException>(() => machine.Send(new InvariantGo()));

    violation.State.ShouldBe("Bare");
    violation.IsOnEntry.ShouldBeFalse();
    machine.Configuration.ActiveStates.ShouldBe(["Bare"]);
    await Task.CompletedTask;
  }

  public static async Task ViolationOnEntry_Should_UseOnlyTheStatesOwnHandlers()
  {
    (InvariantLogMachine machine, InvariantCtx context, _) = Started(new InvariantCtx { Healthy = false });

    MachineInvariantViolatedException violation = Should.Throw<MachineInvariantViolatedException>(() => machine.Send(new InvariantGo()));

    violation.State.ShouldBe("Inner");
    violation.IsOnEntry.ShouldBeTrue();
    context.Log.ShouldBe(["entry Guarded"]);
    await Task.CompletedTask;
  }

  public static async Task InitialStateViolation_Should_LeaveTheMachineNotStarted()
  {
    GuardedDeferMachine machine = new();
    GuardedDeferCtx context = new() { WaitOk = false };

    MachineInvariantViolatedException violation = Should.Throw<MachineInvariantViolatedException>(() => machine.Start(context));

    violation.Message.ShouldContain("WaitOk");
    machine.IsStarted.ShouldBeFalse();
    machine.Configuration.ActiveStates.ShouldBeEmpty();
    context.WaitOk = true;
    machine.Start(context);
    machine.Configuration.ActiveStates.ShouldBe(["Wait"]);
    await Task.CompletedTask;
  }

  public static async Task EntryThatBreaksAContainerInvariant_Should_StillComplete()
  {
    EntryBreakMachine machine = new();
    EntryBreakCtx context = new();
    StepRecorder steps = new();
    machine.StepObserver = steps;
    machine.Start(context);

    machine.Send(new EntryBreakGo());

    context.Log.ShouldBe(["entry Second", "completion Second", "entry Third", "handled Box.BoxOk", "entry Out"]);
    machine.Configuration.ActiveStates.ShouldBe(["Out"]);
    steps.Steps[^1].Violations.ShouldBe([new InvariantViolated("Box", "BoxOk")]);
    await Task.CompletedTask;
  }

  public static async Task State_stateInvariant_Should_ListTheNamedConditions()
  {
    Region top = InvariantLogMachine.Definition().Regions[0];
    State guarded = top.Subvertices.OfType<State>().Single(state => state.Name == "Guarded");

    guarded.Invariants.Select(static invariant => invariant.Name).ShouldBe(["Allowed", "Second"]);
    guarded.Invariants.ShouldAllBe(static invariant => invariant.Specification != null && !invariant.IsElse);
    await Task.CompletedTask;
  }
}
