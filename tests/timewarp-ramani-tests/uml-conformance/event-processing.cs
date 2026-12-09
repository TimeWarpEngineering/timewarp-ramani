#region Purpose
// UML 2.5.1 conformance for the generated phase-1 dispatch: event processing (14.2.3.9), transition
// execution (14.2.3.8, 14.2.3.9.6), entering and exiting a State (14.2.3.4.5, 14.2.3.4.6) and
// FinalState (14.2.3.6). One test per normative rule, named after it.
#endregion

#region Design
// StateMachine_initialization_Should_RunTheInitialTransitionOnStart:
// UML 2.5.1 14.2.3.9.1: "Upon creation, a StateMachine will perform its initialization during which
// it executes an initial compound transition prompted by the creation, after which it enters a wait
// point." Start runs the initial transition: the initial state is entered and its entry runs.
//
// Transition_execution_sequence_Should_ExitThenEffectThenEnter:
// UML 2.5.1 14.2.3.9.6 Transition execution sequence: exit the main source, then run the effect
// Behavior, then enter the main target (flat machine: the least common ancestor is the top region).
//
// State_entering_Should_BeInTheStateBeforeEntryRunsAndAfterTheEffect:
// UML 2.5.1 14.2.3.4.5 Entering a State: "the StateMachine is deemed to be 'in' that State even
// before any entry Behavior ... of that State start executing", and the entry Behavior runs "only
// after any effect Behavior associated with the incoming Transition is completed".
//
// State_exiting_Should_StillBeInTheStateWhileExitRuns:
// UML 2.5.1 14.2.3.4.6 Exiting a State: "the StateMachine is deemed to have 'left' that State only
// after the exit Behavior (if defined) of that State has completed execution."
//
// Transition_kind_external_Should_ExitAndReenterOnASelfTransition:
// UML 2.5.1 14.2.3.8.1 kind = external: "the Transition exits its source Vertex ... executing this
// Transition will result in the execution of any associated exit Behavior of that State." An external
// self-transition exits and re-enters its state.
//
// RunToCompletion_Should_DispatchASignalSentDuringAStepAfterThatStep:
// UML 2.5.1 14.2.3.9.1 run-to-completion: "an Event occurrence will never be dispatched while the
// StateMachine execution is busy processing the previous one." A signal sent from B's entry
// behavior is dispatched after the step that entered B completes, not inside it.
//
// Event_not_enabling_a_transition_Should_BeDiscarded:
// UML 2.5.1 14.2.3.9.1: "If no Transition is enabled and the corresponding Event type is not in any
// of the deferrableTriggers lists of the active state configuration, the dispatched Event occurrence
// is discarded and the run-to-completion step is completed trivially."
//
// SignalEvent_compatible_type_Should_EnableTheTransition:
// UML 2.5.1 14.2.3.9.2 Enabled Transitions: "In case of Signal Events, any occurrence of the same or
// compatible type as specified in the Trigger will match." A has a transition on BaseSignal only.
//
// SignalEvent_compatible_type_Should_MatchEveryListedInterfaceOfTheSignal:
// UML 2.5.1 14.2.3.9.2 Enabled Transitions, compatible type through a second interface: a signal
// that implements two listed signal interfaces matches the trigger on either one. B lists only
// ISecondSignal; IFirstSignal is listed earlier (on A) and must not hide B's transition.
//
// FinalState_completion_Should_CompleteTheMachineAndDiscardLaterSignals:
// UML 2.5.1 14.2.3.6 FinalState: reaching it means the enclosing Region has completed; for the top
// Region the StateMachine completes (14.2.3.9.1: the cycle repeats "until ... the StateMachine
// completes its Behavior"). A later signal enables nothing and is discarded.
//
// FinalState_no_outgoing_no_entry_no_exit_Should_HoldInEmittedCode:
// UML 2.5.1 14.5.2.5 FinalState constraints no_outgoing_transitions, no_entry_behavior and
// no_exit_behavior, checked on the emitted dispatch: no row leaves a final state, entering it only
// sets State, and it has no Exit_ method.
#endregion

using RamaniExamples;

namespace RamaniUmlConformance;

[TestTag("Uml")]
public class EventProcessing_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<EventProcessing_Given_>();

  private static (StepLogMachine Machine, StepLog Log) Started(bool sendGoOnEnterB = false)
  {
    StepLogMachine stepLogMachine = new();
    StepLog stepLog = new() { StepLogMachine = stepLogMachine, SendGoOnEnterB = sendGoOnEnterB };
    stepLogMachine.Start(stepLog);
    return (stepLogMachine, stepLog);
  }

  public static async Task StateMachine_initialization_Should_RunTheInitialTransitionOnStart()
  {
    (StepLogMachine stepLogMachine, StepLog stepLog) = Started();

    stepLogMachine.State.ShouldBe(Step.A);
    stepLogMachine.IsStarted.ShouldBeTrue();
    stepLog.Entries.ShouldBe(["enter A in A"]);
    await Task.CompletedTask;
  }

  public static async Task Transition_execution_sequence_Should_ExitThenEffectThenEnter()
  {
    (StepLogMachine stepLogMachine, StepLog stepLog) = Started();
    stepLog.Entries.Clear();

    stepLogMachine.Send(new Go());

    stepLog.Entries.Select(static entry => entry.Split(" in ")[0]).ShouldBe(["exit A", "effect A->B", "enter B", "enter B done"]);
    stepLogMachine.State.ShouldBe(Step.B);
    await Task.CompletedTask;
  }

  public static async Task State_entering_Should_BeInTheStateBeforeEntryRunsAndAfterTheEffect()
  {
    (StepLogMachine stepLogMachine, StepLog stepLog) = Started();
    stepLog.Entries.Clear();

    stepLogMachine.Send(new Go());

    stepLog.Entries.ShouldContain("enter B in B");
    stepLog.Entries.IndexOf("effect A->B in A").ShouldBeLessThan(stepLog.Entries.IndexOf("enter B in B"));
    await Task.CompletedTask;
  }

  public static async Task State_exiting_Should_StillBeInTheStateWhileExitRuns()
  {
    (StepLogMachine stepLogMachine, StepLog stepLog) = Started();
    stepLog.Entries.Clear();

    stepLogMachine.Send(new Go());

    stepLog.Entries[0].ShouldBe("exit A in A");
    stepLog.Entries[1].ShouldBe("effect A->B in A");
    await Task.CompletedTask;
  }

  public static async Task Transition_kind_external_Should_ExitAndReenterOnASelfTransition()
  {
    (StepLogMachine stepLogMachine, StepLog stepLog) = Started();
    stepLogMachine.Send(new Go());
    stepLog.Entries.Clear();

    stepLogMachine.Send(new Again());

    stepLog.Entries.ShouldBe(["exit B in B", "effect B->B on Again in B", "enter B in B", "enter B done in B"]);
    await Task.CompletedTask;
  }

  public static async Task RunToCompletion_Should_DispatchASignalSentDuringAStepAfterThatStep()
  {
    (StepLogMachine stepLogMachine, StepLog stepLog) = Started(sendGoOnEnterB: true);
    stepLog.Entries.Clear();

    stepLogMachine.Send(new Go());

    stepLog.Entries.ShouldBe(["exit A in A", "effect A->B in A", "enter B in B", "enter B done in B", "exit B in B", "enter C in C"]);
    stepLogMachine.State.ShouldBe(Step.C);
    await Task.CompletedTask;
  }

  public static async Task Event_not_enabling_a_transition_Should_BeDiscarded()
  {
    (StepLogMachine stepLogMachine, StepLog stepLog) = Started();
    stepLog.Entries.Clear();

    stepLogMachine.Send(new Finish());

    stepLogMachine.State.ShouldBe(Step.A);
    stepLog.Entries.ShouldBeEmpty();
    stepLogMachine.Unhandled.ShouldBe(["Finish in A"]);
    await Task.CompletedTask;
  }

  public static async Task SignalEvent_compatible_type_Should_EnableTheTransition()
  {
    (StepLogMachine stepLogMachine, _) = Started();

    stepLogMachine.Send(new DerivedSignal());

    stepLogMachine.State.ShouldBe(Step.C);
    stepLogMachine.Unhandled.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task SignalEvent_compatible_type_Should_MatchEveryListedInterfaceOfTheSignal()
  {
    CompatibleSignalMachine compatibleSignalMachine = new();
    PairingLog pairingLog = new();
    compatibleSignalMachine.Start(pairingLog);

    compatibleSignalMachine.Send(new BothSignals());
    compatibleSignalMachine.State.ShouldBe(Pairing.A);
    compatibleSignalMachine.Send(new BothSignals());

    compatibleSignalMachine.State.ShouldBe(Pairing.End);
    pairingLog.Entries.ShouldBe(["enter B", "enter A"]);
    compatibleSignalMachine.Unhandled.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task FinalState_completion_Should_CompleteTheMachineAndDiscardLaterSignals()
  {
    (StepLogMachine stepLogMachine, StepLog stepLog) = Started();
    stepLogMachine.Send(new DerivedSignal());
    stepLogMachine.Send(new Finish());
    stepLogMachine.IsCompleted.ShouldBeTrue();
    stepLog.Entries.Clear();

    stepLogMachine.Send(new Go());

    stepLogMachine.State.ShouldBe(Step.End);
    stepLog.Entries.ShouldBeEmpty();
    stepLogMachine.Unhandled.ShouldBe(["Go in End"]);
    await Task.CompletedTask;
  }

  public static async Task FinalState_no_outgoing_no_entry_no_exit_Should_HoldInEmittedCode()
  {
    string text = RamaniGeneratorTests.RamaniGeneratorDriver.RunExample().GeneratedSources.Single().SourceText.ToString();

    text.ShouldNotContain("case (global::RamaniExamples.TaskPhase.Archived,");
    text.ShouldNotContain("Exit_Archived");
    text.ShouldContain
    (
      """
        private void Enter_Archived()
        {
          State = global::RamaniExamples.TaskPhase.Archived;
        }
      """.Replace("\r\n", "\n", StringComparison.Ordinal)
    );
    StepLogMachine.SignalsHandledIn(Step.End).ShouldBeEmpty();
    await Task.CompletedTask;
  }
}
