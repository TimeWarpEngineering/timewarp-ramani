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

    public void OnStep(MachineStep step) => Steps.Add(step);
  }

  private static MachineSnapshot Snapshot(string state) => new(PowerMachine.DefinitionHash, new MachineConfiguration([state]));

  public static async Task Entry_runs_on_enter_Should_NotRunEntryOnRestore()
  {
    PowerMachine machine = new();
    Lamp lamp = new();

    machine.Restore(Snapshot("On"), lamp);

    machine.State.ShouldBe(Power.On);
    lamp.Entries.ShouldBe(0);
    lamp.Exits.ShouldBe(0);
    await Task.CompletedTask;
  }

  public static async Task Exit_runs_on_leave_Should_RunExitOfTheRestoredStateWhenLeft()
  {
    PowerMachine machine = new();
    Lamp lamp = new();
    machine.Restore(Snapshot("On"), lamp);

    machine.Send(new Toggle());

    machine.State.ShouldBe(Power.Off);
    lamp.Exits.ShouldBe(1);
    lamp.Entries.ShouldBe(0);
    await Task.CompletedTask;
  }

  public static async Task Active_state_configuration_Should_RoundTripExactly()
  {
    PowerMachine running = new();
    running.Start(new Lamp());
    running.Send(new Toggle());
    MachineSnapshot snapshot = new(PowerMachine.DefinitionHash, running.Configuration);

    PowerMachine restored = new();
    restored.Restore(snapshot, new Lamp());

    restored.Configuration.ShouldBe(running.Configuration);
    restored.Configuration.ActiveStates.ShouldBe(["On"]);
    await Task.CompletedTask;
  }

  public static async Task Final_state_completion_Should_HoldAfterRestore()
  {
    PowerMachine machine = new();
    machine.Restore(Snapshot("Broken"), new Lamp());

    machine.IsCompleted.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task Initialization_Should_ReportOneStartedStep()
  {
    StepRecorder recorder = new();
    PowerMachine machine = new() { StepObserver = recorder };

    machine.Start(new Lamp());

    MachineStep step = recorder.Steps.ShouldHaveSingleItem();
    step.Outcome.ShouldBe(MachineStepOutcome.Started);
    step.Signal.ShouldBeNull();
    step.Configuration.ActiveStates.ShouldBe(["Off"]);
    await Task.CompletedTask;
  }

  public static async Task Discarded_occurrence_Should_ReportADiscardedStep()
  {
    StepRecorder recorder = new();
    PowerMachine machine = new() { StepObserver = recorder };
    machine.Start(new Lamp());

    machine.Send(new Smash());

    recorder.Steps[1].Outcome.ShouldBe(MachineStepOutcome.Ignored);
    recorder.Steps[1].Configuration.ActiveStates.ShouldBe(["Off"]);
    await Task.CompletedTask;
  }

  public static async Task Run_to_completion_Should_ReportEachOccurrenceAsItsOwnStepInOrder()
  {
    StepRecorder recorder = new();
    StepLogMachine machine = new() { StepObserver = recorder };
    StepLog log = new() { Machine = machine, SendGoOnEnterB = true };
    machine.Start(log);

    machine.Send(new Go());

    recorder.Steps.Select(static s => $"{s.Outcome} {s.Signal?.GetType().Name} {s.Configuration}").ShouldBe
    ([
      "Started  [A]",
      "Taken Go [B]",
      "Taken Go [C]",
    ]);
    await Task.CompletedTask;
  }

  public static async Task Failed_step_Should_NotBeReported()
  {
    StepRecorder recorder = new();
    StepLogMachine machine = new() { StepObserver = recorder };
    StepLog log = new() { Machine = machine };
    machine.Start(log);
    machine.Send(new Go());

    Should.Throw<InvalidOperationException>(() => machine.Send(new Fail()));

    recorder.Steps.Count.ShouldBe(2);
    await Task.CompletedTask;
  }

  public static async Task Restore_Should_RefuseAChangedDefinition()
  {
    PowerMachine machine = new();
    MachineSnapshot snapshot = new(new string('0', 64), new MachineConfiguration(["On"]));

    MachineDefinitionChangedException refusal = Should.Throw<MachineDefinitionChangedException>(() => machine.Restore(snapshot, new Lamp()));

    refusal.MachineName.ShouldBe("power");
    refusal.CurrentHash.ShouldBe(PowerMachine.DefinitionHash);
    refusal.Message.ShouldContain(new string('0', 64));
    refusal.Message.ShouldContain(PowerMachine.DefinitionHash);
    machine.IsStarted.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Restore_Should_RefuseAConfigurationNotValidForTheDefinition()
  {
    PowerMachine machine = new();

    Should.Throw<MachineConfigurationNotValidException>(() => machine.Restore(Snapshot("Merged"), new Lamp()))
      .Message.ShouldContain("not valid for machine 'power'");
    Should.Throw<MachineConfigurationNotValidException>(() => machine.Restore(new MachineSnapshot(PowerMachine.DefinitionHash, MachineConfiguration.Empty), new Lamp()));
    Should.Throw<MachineConfigurationNotValidException>(() => machine.Restore(new MachineSnapshot(PowerMachine.DefinitionHash, new MachineConfiguration(["On", "Off"])), new Lamp()));
    machine.IsStarted.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Configuration_Should_BeEmptyBeforeStart()
  {
    PowerMachine machine = new();

    machine.Configuration.ShouldBe(MachineConfiguration.Empty);
    ((IRestorableMachine<Lamp>)machine).Name.ShouldBe("power");
    ((IRestorableMachine<Lamp>)machine).DefinitionHash.ShouldBe(PowerMachine.DefinitionHash);
    await Task.CompletedTask;
  }
}
