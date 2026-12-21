#region Purpose
// UML 2.5.1 conformance for orthogonal states: one active substate per region (14.2.3.4.1,
// 14.2.3.4.4), entering and exiting an orthogonal state (14.2.3.4.5, 14.2.3.4.6), one event offered to
// every region in one run-to-completion step (14.2.3.9.1, 14.2.3.9.4), the conflict and priority rules of
// 14.2.3.9.4, completion when all regions are final (14.2.3.8.3, 14.2.3.6), deferral and invariants over
// the whole configuration (14.2.3.4.4), and the configuration round trip (14.2.3.1). One test per
// normative rule, named after it, citing the sub-clause.
#endregion
#region Design
// The machines are in orthogonal-log-machines.cs. Each test sends one signal and checks the configuration
// (outermost first, regions in declaration order) and the logged behaviors, so the order of exits, effects
// and entries across regions is part of what is checked.
//
// Orthogonal_state_Should_OwnTwoNamedRegions:
// UML 2.5.1 14.2.3.4.1: "A State that has more than one Region is an orthogonal State"; 14.2.3.2: each
// Region owns its own vertices and initial pseudostate; 14.5.8.6 owned: the regions are owned by the State.
//
// Default_entry_Should_EnterEveryRegionByItsInitialTransition:
// UML 2.5.1 14.2.3.4.5 default entry: "the default entry ... for each of its orthogonal Regions", and
// 14.2.3.4.4: one active substate per region. Regions are entered in declaration order.
//
// Explicit_entry_Should_EnterTheOtherRegionsByDefault:
// UML 2.5.1 14.2.3.4.5 explicit entry: when the target is a substate in one region of an orthogonal State,
// "the other orthogonal Regions are entered by default" (their initial transitions).
//
// One_event_in_every_region_Should_FireOneTransitionPerRegionInOneStep:
// UML 2.5.1 14.2.3.9.4: "it is possible to fire multiple Transitions as a result of the same Event
// occurrence — as many as one Transition in each Region"; 14.2.3.9.1: the occurrence is one
// run-to-completion step. Regions fire in declaration order (Ramani's defined order).
//
// Firing_priority_Should_PreferTheSubstateTransitionOverItsContainers:
// UML 2.5.1 14.2.3.9.4 firing priorities: "a Transition originating from a substate has higher priority
// than a conflicting Transition originating from any of its containing States". 14.2.3.4.6: exiting an
// orthogonal State exits every region first (Ramani: in reverse declaration order), then the State.
//
// Container_transition_Should_FireOnceWhenNoSubstateTakesTheEvent:
// UML 2.5.1 14.2.3.9.4: a container's transition is enabled from every region whose substate does not
// take the event, and it is selected once, exiting every region.
//
// Conflicting_transitions_without_priority_Should_ThrowBeforeAnyBehavior:
// UML 2.5.1 14.2.3.9.4: two Transitions conflict when "the intersection of the set of States they exit is
// non-empty", and priorities resolve only sources in a containment relationship. Ramani fails fast on the
// rest, before any behavior runs (060-004's rule for overlapping guards).
//
// Internal_transition_conflict_Should_FireBesideARegionTransitionThatDoesNotExitIt:
// UML 2.5.1 14.2.3.9.4: "An internal Transition in a State conflicts only with Transitions that cause an
// exit from that State", so the container's internal transition fires beside a region's transition.
//
// Local_transition_Should_ExitOnlyTheRegionThatHoldsTheTarget:
// UML 2.5.1 14.2.3.8.1 kind = local: the transition does not exit its containing State. Ramani exits only
// the region that holds the target (OrthogonalEmitter Design); the other regions stay as they are.
//
// Local_transition_into_a_nested_composite_Should_LeaveTheOtherRegionsAlone:
// UML 2.5.1 14.2.3.8.1 with 14.2.3.4.5: a local transition into a nested composite of one region exits
// that region's active state only; the path's composites are entered explicitly, the target by default,
// and the other regions keep their active states and run no behavior (review M1 of 060-010).
//
// Completion_of_an_orthogonal_state_Should_WaitForEveryRegionToBeFinal:
// UML 2.5.1 14.2.3.8.3 with 14.2.3.6: a composite State completes when "all its orthogonal Regions have
// reached a FinalState"; one final region is not enough.
//
// Event_enabling_nothing_Should_BeDiscardedWithTheActiveLeaves:
// UML 2.5.1 14.2.3.9.1: an event that enables no transition in any region is discarded.
//
// Active_state_configuration_Should_RoundTripEveryRegion:
// UML 2.5.1 14.2.3.1 and 14.2.3.4.4: the configuration holds every region's active state; a restored
// configuration equals the stored one and runs no behavior.
//
// One_state_per_region_Should_RefuseAConfigurationMissingARegion:
// UML 2.5.1 14.2.3.4.4: every active region has exactly one active state, so a stored configuration that
// misses a region, or names a state out of region order, is refused before anything changes.
//
// Deferral_in_one_region_Should_NotStopAnotherRegionTakingTheEvent:
// UML 2.5.1 14.2.3.4.4 Deferred Events with 14.2.3.9.4: a deferral holds only where no region takes the
// event. A transition in another region consumes it (Ramani's decision, OrthogonalEmitter Design).
//
// Deferred_event_Should_BeReleasedWhenTheDeferringRegionChanges:
// UML 2.5.1 14.2.3.4.4: a deferred event is released when the deferring state is left; here the deferring
// region moves and its new state takes the event.
//
// Deferred_event_Should_BeReleasedWhenAnyRegionChanges:
// Release rule over the whole configuration: a change in any region releases the deferred queue,
// so a region that can now take the event does (UML 2.5.1 14.2.3.4.4, 14.2.3.9.4).
//
// Invariants_Should_BeCheckedInEveryRegionAtStepStart:
// Invariant check at the start of a step, over every active state of every region: a signal for
// one region still finds the broken invariant of another region's state first.
//
// Refused_entry_in_one_region_Should_StillEnterTheOtherRegions:
// Invariant check on entry, UML 2.5.1 14.2.3.4.5 with 14.2.3.4.1: a state refused on entry is not
// entered, but the other regions of the orthogonal state still are, so each region has one active state.
#endregion

using RamaniExamples;

namespace RamaniUmlConformance;

[TestTag("Uml")]
public class OrthogonalState_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<OrthogonalState_Given_>();

  private sealed class StepRecorder : IMachineStepObserver
  {
    public List<MachineStep> Steps { get; } = [];

    public void OnStep(MachineStep machineStep) => Steps.Add(machineStep);
  }

  private static (OrthoLogMachine Machine, OrthoLog Log) Restored(params string[] activeStates)
  {
    OrthoLogMachine orthoLogMachine = new();
    OrthoLog orthoLog = new();
    orthoLogMachine.Restore(new MachineSnapshot(OrthoLogMachine.DefinitionHash, new MachineConfiguration(activeStates)), orthoLog);
    return (orthoLogMachine, orthoLog);
  }

  private static void Send(OrthoLogMachine orthoLogMachine, OrthoLog orthoLog, ISignal signal, string[] configuration, string[] entries)
  {
    orthoLog.Entries.Clear();
    orthoLogMachine.Send(signal);
    orthoLogMachine.MachineConfiguration.ActiveStates.ShouldBe(configuration);
    orthoLog.Entries.ShouldBe(entries);
  }

  private static (OrthoPumpMachine Machine, OrthoPumpLog Log, StepRecorder Steps) RestoredPump(params string[] activeStates)
  {
    OrthoPumpMachine orthoPumpMachine = new();
    OrthoPumpLog orthoPumpLog = new();
    StepRecorder stepsStepRecorder = new();
    orthoPumpMachine.Restore(new MachineSnapshot(OrthoPumpMachine.DefinitionHash, new MachineConfiguration(activeStates)), orthoPumpLog);
    orthoPumpMachine.MachineStepObserver = stepsStepRecorder;
    return (orthoPumpMachine, orthoPumpLog, stepsStepRecorder);
  }

  public static async Task Orthogonal_state_Should_OwnTwoNamedRegions()
  {
    Region topRegion = OrthoLogMachine.Definition().Regions[0];
    State busyState = topRegion.Subvertices.OfType<State>().Single(static state => state.Name == "Busy");

    busyState.IsOrthogonal.ShouldBeTrue();
    busyState.IsComposite.ShouldBeTrue();
    busyState.Regions.Select(static region => region.Name).ShouldBe(["a", "b"]);
    busyState.Regions.ShouldAllBe(region => region.State == busyState);
    busyState.Regions[0].Subvertices.OfType<State>().Select(static state => state.Name).ShouldBe(["A1", "A2", "ADone"]);
    busyState.Regions[1].Subvertices.OfType<State>().Select(static state => state.Name).ShouldBe(["B1", "B2", "BDone"]);
    busyState.Regions[1].Outgoing(busyState.Regions[1].InitialPseudostate).ShouldHaveSingleItem().TargetVertex.Name.ShouldBe("B1");
    await Task.CompletedTask;
  }

  public static async Task Default_entry_Should_EnterEveryRegionByItsInitialTransition()
  {
    OrthoLogMachine orthoLogMachine = new();
    OrthoLog orthoLog = new();
    orthoLogMachine.Start(orthoLog);

    Send(orthoLogMachine, orthoLog, new OrthoGo(), ["Busy", "A1", "B1"], ["exit Idle", "enter Busy", "enter A1", "enter B1"]);
    orthoLogMachine.IsActive(Ortho.A1).ShouldBeTrue();
    orthoLogMachine.IsActive(Ortho.B1).ShouldBeTrue();
    orthoLogMachine.IsActive(Ortho.A2).ShouldBeFalse();
    orthoLogMachine.ActiveStates.ShouldBe([Ortho.Busy, Ortho.A1, Ortho.B1]);
    await Task.CompletedTask;
  }

  public static async Task Explicit_entry_Should_EnterTheOtherRegionsByDefault()
  {
    (OrthoLogMachine orthoLogMachine, OrthoLog orthoLog) = Restored("Idle");

    Send(orthoLogMachine, orthoLog, new OrthoGoB2(), ["Busy", "A1", "B2"], ["exit Idle", "enter Busy", "enter A1", "enter B2"]);
    await Task.CompletedTask;
  }

  public static async Task One_event_in_every_region_Should_FireOneTransitionPerRegionInOneStep()
  {
    (OrthoLogMachine orthoLogMachine, OrthoLog orthoLog) = Restored("Busy", "A1", "B1");
    StepRecorder stepsStepRecorder = new();
    orthoLogMachine.MachineStepObserver = stepsStepRecorder;

    Send
    (
      orthoLogMachine,
      orthoLog,
      new OrthoStep(),
      ["Busy", "A2", "B2"],
      ["exit A1", "effect A1 step", "enter A2", "exit B1", "effect B1 step", "enter B2"]
    );

    MachineStep machineStep = stepsStepRecorder.Steps.ShouldHaveSingleItem();
    machineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Taken);
    machineStep.MachineConfiguration.ActiveStates.ShouldBe(["Busy", "A2", "B2"]);
    await Task.CompletedTask;
  }

  public static async Task Firing_priority_Should_PreferTheSubstateTransitionOverItsContainers()
  {
    (OrthoLogMachine orthoLogMachine, OrthoLog orthoLog) = Restored("Busy", "A1", "B1");

    Send(orthoLogMachine, orthoLog, new OrthoLeave(), ["Out"], ["exit B1", "exit A1", "exit Busy", "effect A1 leave", "enter Out"]);
    await Task.CompletedTask;
  }

  public static async Task Container_transition_Should_FireOnceWhenNoSubstateTakesTheEvent()
  {
    (OrthoLogMachine orthoLogMachine, OrthoLog orthoLog) = Restored("Busy", "A2", "B1");

    Send(orthoLogMachine, orthoLog, new OrthoLeave(), ["Idle"], ["exit B1", "exit A2", "exit Busy", "effect Busy leave", "enter Idle"]);
    await Task.CompletedTask;
  }

  public static async Task Conflicting_transitions_without_priority_Should_ThrowBeforeAnyBehavior()
  {
    (OrthoLogMachine orthoLogMachine, OrthoLog orthoLog) = Restored("Busy", "A1", "B1");

    InvalidOperationException errorInvalidOperationException = Should.Throw<InvalidOperationException>(() => orthoLogMachine.Send(new OrthoClash()));

    errorInvalidOperationException.Message.ShouldContain("'A1' and 'B1'");
    errorInvalidOperationException.Message.ShouldContain("14.2.3.9.4");
    orthoLog.Entries.ShouldBeEmpty();
    orthoLogMachine.MachineConfiguration.ActiveStates.ShouldBe(["Busy", "A1", "B1"]);
    await Task.CompletedTask;
  }

  public static async Task Internal_transition_conflict_Should_FireBesideARegionTransitionThatDoesNotExitIt()
  {
    (OrthoLogMachine orthoLogMachine, OrthoLog orthoLog) = Restored("Busy", "A1", "B1");

    Send(orthoLogMachine, orthoLog, new OrthoTick(), ["Busy", "A1", "B2"], ["effect Busy tick", "exit B1", "effect B1 tick", "enter B2"]);
    await Task.CompletedTask;
  }

  public static async Task Local_transition_Should_ExitOnlyTheRegionThatHoldsTheTarget()
  {
    (OrthoLogMachine orthoLogMachine, OrthoLog orthoLog) = Restored("Busy", "A2", "B2");

    Send(orthoLogMachine, orthoLog, new OrthoReset(), ["Busy", "A1", "B2"], ["exit A2", "effect Busy reset", "enter A1"]);
    await Task.CompletedTask;
  }

  public static async Task Local_transition_into_a_nested_composite_Should_LeaveTheOtherRegionsAlone()
  {
    (OrthoNestMachine fromSimpleOrthoNestMachine, OrthoLog simpleOrthoLog) = RestoredNest("Top", "L1", "R2");
    SendNest
    (
      fromSimpleOrthoNestMachine,
      simpleOrthoLog,
      ["Top", "LNest", "N2", "M1", "R2"],
      ["exit L1", "effect Top deep", "enter LNest", "enter N2", "enter M1"]
    );

    (OrthoNestMachine fromNestedOrthoNestMachine, OrthoLog nestedOrthoLog) = RestoredNest("Top", "LNest", "N1", "R2");
    SendNest
    (
      fromNestedOrthoNestMachine,
      nestedOrthoLog,
      ["Top", "LNest", "N2", "M1", "R2"],
      ["exit N1", "exit LNest", "effect Top deep", "enter LNest", "enter N2", "enter M1"]
    );
    await Task.CompletedTask;
  }

  private static (OrthoNestMachine Machine, OrthoLog Log) RestoredNest(params string[] activeStates)
  {
    OrthoNestMachine orthoNestMachine = new();
    OrthoLog orthoLog = new();
    orthoNestMachine.Restore(new MachineSnapshot(OrthoNestMachine.DefinitionHash, new MachineConfiguration(activeStates)), orthoLog);
    return (orthoNestMachine, orthoLog);
  }

  private static void SendNest(OrthoNestMachine orthoNestMachine, OrthoLog orthoLog, string[] configuration, string[] entries)
  {
    orthoLog.Entries.Clear();
    orthoNestMachine.Send(new OrthoDeep());
    orthoNestMachine.MachineConfiguration.ActiveStates.ShouldBe(configuration);
    orthoLog.Entries.ShouldBe(entries);
  }

  public static async Task Completion_of_an_orthogonal_state_Should_WaitForEveryRegionToBeFinal()
  {
    (OrthoLogMachine orthoLogMachine, OrthoLog orthoLog) = Restored("Busy", "A2", "B1");

    Send(orthoLogMachine, orthoLog, new OrthoFinish(), ["Busy", "ADone", "B1"], ["exit A2"]);
    Send(orthoLogMachine, orthoLog, new OrthoStep(), ["Busy", "ADone", "B2"], ["exit B1", "effect B1 step", "enter B2"]);
    Send(orthoLogMachine, orthoLog, new OrthoFinish(), ["Out"], ["exit B2", "exit Busy", "effect Busy completed", "enter Out"]);
    await Task.CompletedTask;
  }

  public static async Task Event_enabling_nothing_Should_BeDiscardedWithTheActiveLeaves()
  {
    (OrthoLogMachine orthoLogMachine, OrthoLog orthoLog) = Restored("Busy", "A1", "B1");

    Send(orthoLogMachine, orthoLog, new OrthoBack(), ["Busy", "A1", "B1"], []);

    orthoLogMachine.Unhandled.ShouldBe(["OrthoBack in A1/B1"]);
    await Task.CompletedTask;
  }

  public static async Task Active_state_configuration_Should_RoundTripEveryRegion()
  {
    OrthoLogMachine runningOrthoLogMachine = new();
    OrthoLog orthoLog = new();
    runningOrthoLogMachine.Start(orthoLog);
    runningOrthoLogMachine.Send(new OrthoGo());
    runningOrthoLogMachine.Send(new OrthoStep());

    (OrthoLogMachine restoredOrthoLogMachine, OrthoLog restoredOrthoLog) = Restored(runningOrthoLogMachine.MachineConfiguration.ActiveStates.ToArray());

    restoredOrthoLogMachine.MachineConfiguration.ShouldBe(runningOrthoLogMachine.MachineConfiguration);
    restoredOrthoLogMachine.MachineConfiguration.ActiveStates.ShouldBe(["Busy", "A2", "B2"]);
    restoredOrthoLog.Entries.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task One_state_per_region_Should_RefuseAConfigurationMissingARegion()
  {
    OrthoLogMachine orthoLogMachine = new();

    MachineConfigurationNotValidException missingMachineConfigurationNotValidException = Should.Throw<MachineConfigurationNotValidException>
    (
      () => orthoLogMachine.Restore(new MachineSnapshot(OrthoLogMachine.DefinitionHash, new MachineConfiguration(["Busy", "A2"])), new OrthoLog())
    );
    MachineConfigurationNotValidException misplacedMachineConfigurationNotValidException = Should.Throw<MachineConfigurationNotValidException>
    (
      () => orthoLogMachine.Restore(new MachineSnapshot(OrthoLogMachine.DefinitionHash, new MachineConfiguration(["Busy", "B1", "A1"])), new OrthoLog())
    );

    missingMachineConfigurationNotValidException.Message.ShouldContain("region 'b' of 'Busy' has no active state");
    misplacedMachineConfigurationNotValidException.Message.ShouldContain("'B1' is not a state of region 'a' of 'Busy'");
    orthoLogMachine.IsStarted.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Deferral_in_one_region_Should_NotStopAnotherRegionTakingTheEvent()
  {
    (OrthoPumpMachine orthoPumpMachine, OrthoPumpLog orthoPumpLog, StepRecorder stepsStepRecorder) = RestoredPump("Run", "Other1", "Waiting");

    orthoPumpMachine.Send(new OrthoJob(1));

    orthoPumpLog.Entries.ShouldBe(["side took job 1"]);
    orthoPumpMachine.Deferred.ShouldBeEmpty();
    stepsStepRecorder.Steps.ShouldHaveSingleItem().MachineStepOutcome.ShouldBe(MachineStepOutcome.Taken);
    await Task.CompletedTask;
  }

  public static async Task Deferred_event_Should_BeReleasedWhenTheDeferringRegionChanges()
  {
    (OrthoPumpMachine orthoPumpMachine, OrthoPumpLog orthoPumpLog, StepRecorder stepsStepRecorder) = RestoredPump("Run", "Other2", "Waiting");

    orthoPumpMachine.Send(new OrthoJob(2));
    orthoPumpMachine.Deferred.ShouldBe([new OrthoJob(2)]);
    orthoPumpMachine.Send(new OrthoOpen());

    orthoPumpLog.Entries.ShouldBe(["gate took job 2"]);
    orthoPumpMachine.Deferred.ShouldBeEmpty();
    orthoPumpMachine.MachineConfiguration.ActiveStates.ShouldBe(["Run", "Other2", "Ready"]);
    stepsStepRecorder.Steps.Select(static machineStep => machineStep.MachineStepOutcome).ShouldBe([MachineStepOutcome.Deferred, MachineStepOutcome.Taken, MachineStepOutcome.Taken]);
    await Task.CompletedTask;
  }

  public static async Task Deferred_event_Should_BeReleasedWhenAnyRegionChanges()
  {
    (OrthoPumpMachine orthoPumpMachine, OrthoPumpLog orthoPumpLog, _) = RestoredPump("Run", "Other2", "Waiting");

    orthoPumpMachine.Send(new OrthoJob(3));
    orthoPumpMachine.Send(new OrthoPoke());

    orthoPumpLog.Entries.ShouldBe(["side took job 3"]);
    orthoPumpMachine.Deferred.ShouldBeEmpty();
    orthoPumpMachine.MachineConfiguration.ActiveStates.ShouldBe(["Run", "Other1", "Waiting"]);
    await Task.CompletedTask;
  }

  public static async Task Invariants_Should_BeCheckedInEveryRegionAtStepStart()
  {
    (OrthoPumpMachine orthoPumpMachine, OrthoPumpLog orthoPumpLog, StepRecorder stepsStepRecorder) = RestoredPump("Run", "Other2", "Waiting");
    orthoPumpLog.Healthy = false;

    orthoPumpMachine.Send(new OrthoOpen());

    orthoPumpLog.Entries.ShouldBe(["violated Other2.Healthy", "enter Fixed"]);
    orthoPumpMachine.MachineConfiguration.ActiveStates.ShouldBe(["Run", "Fixed", "Ready"]);
    stepsStepRecorder.Steps.ShouldHaveSingleItem().Violations.ShouldBe([new InvariantViolated("Other2", "Healthy")]);
    await Task.CompletedTask;
  }

  public static async Task Refused_entry_in_one_region_Should_StillEnterTheOtherRegions()
  {
    OrthoPumpMachine orthoPumpMachine = new();
    OrthoPumpLog orthoPumpLog = new() { Healthy = false };
    StepRecorder stepsStepRecorder = new();
    orthoPumpMachine.MachineStepObserver = stepsStepRecorder;

    orthoPumpMachine.Start(orthoPumpLog);

    orthoPumpLog.Entries.ShouldBe(["enter Waiting", "violated Other2.Healthy", "enter Fixed"]);
    orthoPumpMachine.MachineConfiguration.ActiveStates.ShouldBe(["Run", "Fixed", "Waiting"]);
    MachineStep startedMachineStep = stepsStepRecorder.Steps.ShouldHaveSingleItem();
    startedMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Started);
    startedMachineStep.Violations.ShouldBe([new InvariantViolated("Other2", "Healthy")]);
    await Task.CompletedTask;
  }
}
