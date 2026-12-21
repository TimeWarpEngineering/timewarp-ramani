#region Purpose
// UML 2.5.1 conformance for 060-005: the active state configuration, its restore without behaviors,
// and the run-to-completion steps reported to an IMachineStepObserver.
#endregion
#region Design
// One test per normative rule implemented, named after the rule, citing the sub-clause. Uses the
// existing PowerMachine and StepLogMachine (no journal: the core does not reference Taratibu).
// UML does not specify a persisted form (14.2 is silent on it); the refusal tests cover the library
// rules (definition hash, configuration validity) that keep "restore exactly" honest.
//
// Entry_runs_on_enter_Should_NotRunEntryOnRestore:
// UML 2.5.1 14.2.3.4.5: the entry Behavior runs when the State is entered. A restored state was
// already active before the restart, so restore does not enter it and no entry behavior runs.
//
// Exit_runs_on_leave_Should_RunExitOfTheRestoredStateWhenLeft:
// UML 2.5.1 14.2.3.4.6: a State is exited, and its exit Behavior runs, when a transition leaves it.
// A restored state is active, so the first transition out of it runs its exit behavior once.
//
// Active_state_configuration_Should_RoundTripExactly:
// UML 2.5.1 14.2.3.1 and 14.2.3.4.4: the run-time state of a StateMachine is its active state
// configuration. Restoring a configuration taken from a running machine gives an equal configuration.
//
// Final_state_completion_Should_HoldAfterRestore:
// UML 2.5.1 14.2.3.6: a machine whose top region has reached a FinalState has completed. A restored
// final configuration is completed too, and dispatches nothing.
//
// Initialization_Should_ReportOneStartedStep:
// UML 2.5.1 14.2.3.9.1: initialization runs the initial compound transition, then each event
// occurrence is one run-to-completion step. Start is reported as one Started step.
//
// Discarded_occurrence_Should_ReportADiscardedStep:
// UML 2.5.1 14.2.3.9.1: an occurrence that enables no transition is discarded; its step completes
// with the configuration unchanged.
//
// Run_to_completion_Should_ReportEachOccurrenceAsItsOwnStepInOrder:
// UML 2.5.1 14.2.3.9.1 run-to-completion: an occurrence sent by a behavior is processed after the
// current step completes, so it is reported as its own, later step, after the step that sent it.
//
// Failed_step_Should_NotBeReported:
// UML 2.5.1 14.2.3.9.1: a step that does not complete (a behavior throws) is not a completed step,
// so it is not reported; earlier completed steps were reported.
//
// Restore_Should_RefuseAChangedDefinition:
// Library rule: a snapshot taken under another definition is refused before any change.
//
// Restore_Should_RefuseAConfigurationNotValidForTheDefinition:
// Library rule (example.md case 2): a configuration that is not one of the definition's
// states, or does not have one state per region, is refused.
#endregion

using RamaniExamples;

namespace RamaniUmlConformance;

[TestTag("Uml")]
public class Restore_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Restore_Given_>();

  private sealed class StepRecorder : IMachineStepObserver
  {
    public List<MachineStep> Steps { get; } = [];

    public void OnStep(MachineStep machineStep) => Steps.Add(machineStep);
  }

  private static MachineSnapshot Snapshot(string state) => new(PowerMachine.DefinitionHash, new MachineConfiguration([state]));

  public static async Task Entry_runs_on_enter_Should_NotRunEntryOnRestore()
  {
    PowerMachine powerMachine = new();
    Lamp lamp = new();

    powerMachine.Restore(Snapshot("On"), lamp);

    powerMachine.State.ShouldBe(Power.On);
    lamp.Entries.ShouldBe(0);
    lamp.Exits.ShouldBe(0);
    await Task.CompletedTask;
  }

  public static async Task Exit_runs_on_leave_Should_RunExitOfTheRestoredStateWhenLeft()
  {
    PowerMachine powerMachine = new();
    Lamp lamp = new();
    powerMachine.Restore(Snapshot("On"), lamp);

    powerMachine.Send(new Toggle());

    powerMachine.State.ShouldBe(Power.Off);
    lamp.Exits.ShouldBe(1);
    lamp.Entries.ShouldBe(0);
    await Task.CompletedTask;
  }

  public static async Task Active_state_configuration_Should_RoundTripExactly()
  {
    PowerMachine runningPowerMachine = new();
    runningPowerMachine.Start(new Lamp());
    runningPowerMachine.Send(new Toggle());
    MachineSnapshot machineSnapshot = new(PowerMachine.DefinitionHash, runningPowerMachine.MachineConfiguration);

    PowerMachine restoredPowerMachine = new();
    restoredPowerMachine.Restore(machineSnapshot, new Lamp());

    restoredPowerMachine.MachineConfiguration.ShouldBe(runningPowerMachine.MachineConfiguration);
    restoredPowerMachine.MachineConfiguration.ActiveStates.ShouldBe(["On"]);
    await Task.CompletedTask;
  }

  public static async Task Final_state_completion_Should_HoldAfterRestore()
  {
    PowerMachine powerMachine = new();
    powerMachine.Restore(Snapshot("Broken"), new Lamp());

    powerMachine.IsCompleted.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task Initialization_Should_ReportOneStartedStep()
  {
    StepRecorder stepRecorder = new();
    PowerMachine powerMachine = new() { MachineStepObserver = stepRecorder };

    powerMachine.Start(new Lamp());

    MachineStep machineStep = stepRecorder.Steps.ShouldHaveSingleItem();
    machineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Started);
    machineStep.Signal.ShouldBeNull();
    machineStep.MachineConfiguration.ActiveStates.ShouldBe(["Off"]);
    await Task.CompletedTask;
  }

  public static async Task Discarded_occurrence_Should_ReportADiscardedStep()
  {
    StepRecorder stepRecorder = new();
    PowerMachine powerMachine = new() { MachineStepObserver = stepRecorder };
    powerMachine.Start(new Lamp());

    powerMachine.Send(new Smash());

    stepRecorder.Steps[1].MachineStepOutcome.ShouldBe(MachineStepOutcome.Ignored);
    stepRecorder.Steps[1].MachineConfiguration.ActiveStates.ShouldBe(["Off"]);
    await Task.CompletedTask;
  }

  public static async Task Run_to_completion_Should_ReportEachOccurrenceAsItsOwnStepInOrder()
  {
    StepRecorder stepRecorder = new();
    StepLogMachine stepLogMachine = new() { MachineStepObserver = stepRecorder };
    StepLog stepLog = new() { StepLogMachine = stepLogMachine, SendGoOnEnterB = true };
    stepLogMachine.Start(stepLog);

    stepLogMachine.Send(new Go());

    stepRecorder.Steps.Select(static machineStep => $"{machineStep.MachineStepOutcome} {machineStep.Signal?.GetType().Name} {machineStep.MachineConfiguration}").ShouldBe
    ([
      "Started  [A]",
      "Taken Go [B]",
      "Taken Go [C]",
    ]);
    await Task.CompletedTask;
  }

  public static async Task Failed_step_Should_NotBeReported()
  {
    StepRecorder stepRecorder = new();
    StepLogMachine stepLogMachine = new() { MachineStepObserver = stepRecorder };
    StepLog stepLog = new() { StepLogMachine = stepLogMachine };
    stepLogMachine.Start(stepLog);
    stepLogMachine.Send(new Go());

    Should.Throw<InvalidOperationException>(() => stepLogMachine.Send(new Fail()));

    stepRecorder.Steps.Count.ShouldBe(2);
    await Task.CompletedTask;
  }

  public static async Task Restore_Should_RefuseAChangedDefinition()
  {
    PowerMachine powerMachine = new();
    MachineSnapshot machineSnapshot = new(new string('0', 64), new MachineConfiguration(["On"]));

    MachineDefinitionChangedException refusalMachineDefinitionChangedException = Should.Throw<MachineDefinitionChangedException>(() => powerMachine.Restore(machineSnapshot, new Lamp()));

    refusalMachineDefinitionChangedException.MachineName.ShouldBe("power");
    refusalMachineDefinitionChangedException.CurrentHash.ShouldBe(PowerMachine.DefinitionHash);
    refusalMachineDefinitionChangedException.Message.ShouldContain(new string('0', 64));
    refusalMachineDefinitionChangedException.Message.ShouldContain(PowerMachine.DefinitionHash);
    powerMachine.IsStarted.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Restore_Should_RefuseAConfigurationNotValidForTheDefinition()
  {
    PowerMachine powerMachine = new();

    Should.Throw<MachineConfigurationNotValidException>(() => powerMachine.Restore(Snapshot("Merged"), new Lamp()))
      .Message.ShouldContain("not valid for machine 'power'");
    Should.Throw<MachineConfigurationNotValidException>(() => powerMachine.Restore(new MachineSnapshot(PowerMachine.DefinitionHash, MachineConfiguration.EmptyMachineConfiguration), new Lamp()));
    Should.Throw<MachineConfigurationNotValidException>(() => powerMachine.Restore(new MachineSnapshot(PowerMachine.DefinitionHash, new MachineConfiguration(["On", "Off"])), new Lamp()));
    powerMachine.IsStarted.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Configuration_Should_BeEmptyBeforeStart()
  {
    PowerMachine powerMachine = new();

    powerMachine.MachineConfiguration.ShouldBe(MachineConfiguration.EmptyMachineConfiguration);
    ((IRestorableMachine<Lamp>)powerMachine).Name.ShouldBe("power");
    ((IRestorableMachine<Lamp>)powerMachine).DefinitionHash.ShouldBe(PowerMachine.DefinitionHash);
    await Task.CompletedTask;
  }
}
