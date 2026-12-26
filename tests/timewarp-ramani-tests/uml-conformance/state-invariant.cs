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
// configuration and history are restored, while context and external effects remain.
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

    public void OnStep(MachineStep machineStep) => Steps.Add(machineStep);
  }

  private static (InvariantLogMachine Machine, InvariantCtx Context, StepRecorder Steps) Started(InvariantCtx? contextInvariantCtx = null)
  {
    InvariantLogMachine invariantLogMachine = new();
    contextInvariantCtx ??= new InvariantCtx();
    StepRecorder stepsStepRecorder = new();
    invariantLogMachine.MachineStepObserver = stepsStepRecorder;
    invariantLogMachine.Start(contextInvariantCtx);
    return (invariantLogMachine, contextInvariantCtx, stepsStepRecorder);
  }

  public static async Task Invariant_Should_BeCheckedBeforeTheEntryBehavior()
  {
    (InvariantLogMachine invariantLogMachine, InvariantCtx contextInvariantCtx, StepRecorder stepsStepRecorder) = Started(new InvariantCtx { Allowed = false });

    invariantLogMachine.Send(new InvariantGo());

    contextInvariantCtx.Log.ShouldBe(["handled Guarded.Allowed", "entry Refused"]);
    invariantLogMachine.MachineConfiguration.ActiveStates.ShouldBe(["Refused"]);
    stepsStepRecorder.Steps[^1].Violations.ShouldBe([new InvariantViolated("Guarded", "Allowed")]);
    await Task.CompletedTask;
  }

  public static async Task SeveralInvariants_Should_BeCheckedInDeclarationOrder()
  {
    (InvariantLogMachine invariantLogMachine, InvariantCtx contextInvariantCtx, _) = Started(new InvariantCtx { Second = false });

    invariantLogMachine.Send(new InvariantGo());

    contextInvariantCtx.Log.ShouldBe(["held Guarded.Second", "entry Hold"]);
    invariantLogMachine.MachineConfiguration.ActiveStates.ShouldBe(["Hold"]);
    await Task.CompletedTask;
  }

  public static async Task Invariant_Should_BeCheckedAtTheEndOfAStep()
  {
    (InvariantLogMachine invariantLogMachine, InvariantCtx contextInvariantCtx, StepRecorder stepsStepRecorder) = Started();
    invariantLogMachine.Send(new InvariantGo());
    contextInvariantCtx.Log.Clear();

    invariantLogMachine.Send(new InvariantPoke());

    contextInvariantCtx.Log.ShouldBe(["exit Inner", "exit Guarded", "held Inner.Healthy", "entry Hold"]);
    invariantLogMachine.MachineConfiguration.ActiveStates.ShouldBe(["Hold"]);
    stepsStepRecorder.Steps[^1].Signal.ShouldBeOfType<InvariantPoke>();
    stepsStepRecorder.Steps[^1].Violations.ShouldBe([new InvariantViolated("Inner", "Healthy")]);
    await Task.CompletedTask;
  }

  public static async Task Invariant_Should_BeCheckedBeforeTheSignalIsDispatched()
  {
    (InvariantLogMachine invariantLogMachine, InvariantCtx contextInvariantCtx, _) = Started();
    invariantLogMachine.Send(new InvariantGo());
    contextInvariantCtx.Log.Clear();

    contextInvariantCtx.Allowed = false;
    invariantLogMachine.Send(new InvariantPoke());

    contextInvariantCtx.Log.ShouldBe(["exit Inner", "exit Guarded", "handled Guarded.Allowed", "entry Refused", "discarded InvariantPoke in Refused"]);
    contextInvariantCtx.Pokes.ShouldBe(0);
    await Task.CompletedTask;
  }

  public static async Task ContainerViolation_Should_BeHandledBeforeItsSubstates()
  {
    (InvariantLogMachine invariantLogMachine, InvariantCtx contextInvariantCtx, StepRecorder stepsStepRecorder) = Started();
    invariantLogMachine.Send(new InvariantGo());
    contextInvariantCtx.Allowed = false;
    contextInvariantCtx.Healthy = false;

    invariantLogMachine.Send(new InvariantPoke());

    stepsStepRecorder.Steps[^1].Violations.ShouldBe([new InvariantViolated("Guarded", "Allowed")]);
    invariantLogMachine.MachineConfiguration.ActiveStates.ShouldBe(["Refused"]);
    await Task.CompletedTask;
  }

  public static async Task UnhandledViolationOnEntry_Should_ThrowATypedException()
  {
    (InvariantLogMachine invariantLogMachine, InvariantCtx contextInvariantCtx, _) = Started(new InvariantCtx { Allowed = false });

    MachineInvariantViolatedException violationMachineInvariantViolatedException = Should.Throw<MachineInvariantViolatedException>(() => invariantLogMachine.Send(new InvariantBreak()));

    violationMachineInvariantViolatedException.MachineName.ShouldBe("invariant-log");
    violationMachineInvariantViolatedException.State.ShouldBe("Bare");
    violationMachineInvariantViolatedException.Invariant.ShouldBe("BareAllowed");
    violationMachineInvariantViolatedException.IsOnEntry.ShouldBeTrue();
    contextInvariantCtx.Log.ShouldNotContain("entry Bare");
    await Task.CompletedTask;
  }

  public static async Task UnhandledViolationWhileActive_Should_ThrowATypedException()
  {
    (InvariantLogMachine invariantLogMachine, InvariantCtx contextInvariantCtx, _) = Started();
    invariantLogMachine.Send(new InvariantBreak());
    contextInvariantCtx.Allowed = false;

    MachineInvariantViolatedException violationMachineInvariantViolatedException = Should.Throw<MachineInvariantViolatedException>(() => invariantLogMachine.Send(new InvariantGo()));

    violationMachineInvariantViolatedException.State.ShouldBe("Bare");
    violationMachineInvariantViolatedException.IsOnEntry.ShouldBeFalse();
    invariantLogMachine.MachineConfiguration.ActiveStates.ShouldBe(["Bare"]);
    await Task.CompletedTask;
  }

  public static async Task ViolationOnEntry_Should_UseOnlyTheStatesOwnHandlers()
  {
    (InvariantLogMachine invariantLogMachine, InvariantCtx contextInvariantCtx, _) = Started(new InvariantCtx { Healthy = false });

    MachineInvariantViolatedException violationMachineInvariantViolatedException = Should.Throw<MachineInvariantViolatedException>(() => invariantLogMachine.Send(new InvariantGo()));

    violationMachineInvariantViolatedException.State.ShouldBe("Inner");
    violationMachineInvariantViolatedException.IsOnEntry.ShouldBeTrue();
    contextInvariantCtx.Log.ShouldBe(["entry Guarded"]);
    await Task.CompletedTask;
  }

  public static async Task InitialStateViolation_Should_LeaveTheMachineNotStarted()
  {
    GuardedDeferMachine guardedDeferMachine = new();
    GuardedDeferCtx contextGuardedDeferCtx = new() { WaitOk = false };

    MachineInvariantViolatedException violationMachineInvariantViolatedException = Should.Throw<MachineInvariantViolatedException>(() => guardedDeferMachine.Start(contextGuardedDeferCtx));

    violationMachineInvariantViolatedException.Message.ShouldContain("WaitOk");
    violationMachineInvariantViolatedException.Message.ShouldContain("Configuration and history are restored. Context and external effects remain.");
    guardedDeferMachine.IsStarted.ShouldBeFalse();
    guardedDeferMachine.MachineConfiguration.ActiveStates.ShouldBeEmpty();
    contextGuardedDeferCtx.WaitOk = true;
    guardedDeferMachine.Start(contextGuardedDeferCtx);
    guardedDeferMachine.MachineConfiguration.ActiveStates.ShouldBe(["Wait"]);
    await Task.CompletedTask;
  }

  public static async Task EntryThatBreaksAContainerInvariant_Should_StillComplete()
  {
    EntryBreakMachine entryBreakMachine = new();
    EntryBreakCtx contextEntryBreakCtx = new();
    StepRecorder stepsStepRecorder = new();
    entryBreakMachine.MachineStepObserver = stepsStepRecorder;
    entryBreakMachine.Start(contextEntryBreakCtx);

    entryBreakMachine.Send(new EntryBreakGo());

    contextEntryBreakCtx.Log.ShouldBe(["entry Second", "completion Second", "entry Third", "handled Box.BoxOk", "entry Out"]);
    entryBreakMachine.MachineConfiguration.ActiveStates.ShouldBe(["Out"]);
    stepsStepRecorder.Steps[^1].Violations.ShouldBe([new InvariantViolated("Box", "BoxOk")]);
    await Task.CompletedTask;
  }

  public static async Task State_stateInvariant_Should_ListTheNamedConditions()
  {
    Region topRegion = InvariantLogMachine.Definition().Regions[0];
    State guardedState = topRegion.Subvertices.OfType<State>().Single(state => state.Name == "Guarded");

    guardedState.Invariants.Select(static invariantConstraint => invariantConstraint.Name).ShouldBe(["Allowed", "Second"]);
    guardedState.Invariants.ShouldAllBe(static invariantConstraint => invariantConstraint.SpecificationDelegate != null && !invariantConstraint.IsElse);
    await Task.CompletedTask;
  }
}
