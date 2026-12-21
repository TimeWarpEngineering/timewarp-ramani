#region Purpose
// Task 008 conformance: the UML discard default (14.2.3.9.1) made observable as Ignored, explicit
// refusals (Refused, with a reason) kept apart from it, and composite bubble-up (14.2.3.9.4,
// 14.2.3.4.5) finishing before a signal is Ignored. One test per rule, named after it.
#endregion
#region Design
// The machines are in refusal-log-machines.cs. Each test records the steps (IMachineStepObserver)
// and the two events, so it asserts the outcome, the reason and the event count together.
//
// Event_discarded_Should_BeIgnoredAndRaiseOneSignalIgnored:
// UML 2.5.1 14.2.3.9.1: "If no Transition is enabled and the corresponding Event type is not in any of
// the deferrableTriggers lists of the active state configuration, the dispatched Event occurrence is
// discarded". With no refusal either, the step is Ignored, OnUnhandled runs, and SignalIgnored carries
// the signal, the configuration and the context.
//
// Explicit_refusal_Should_BeRefusedWithItsReasonNotIgnored:
// (no UML counterpart: UML has no refusal). An explicit `.Refuse<T>(reason)` row consumes the
// signal without a transition, like a discard, but the step is Refused with the reason, OnUnhandled does
// not run, and SignalRefused is raised instead of SignalIgnored.
//
// Guarded_transition_beside_refusal_Should_FallBackToTheRefusalWhenTheGuardIsFalse:
// UML 2.5.1 14.2.3.9.4: the transitions of a state are tried first; a refusal of the same state answers
// only when no transition is enabled. With the guard true the internal transition fires (Taken); with it
// false the refusal is the fallback (Refused), not a discard.
//
// RefuseOthers_Should_RefuseEverySignalTheStateDoesNotDecide:
// `.RefuseOthers(reason)` is a default arm. It refuses whatever the state does not decide,
// with the reason its factory builds from the signal, and leaves the state's own transitions alone.
//
// Composite_bubble_up_Should_LetTheContainerTakeASubstateMissWithoutAnIgnored:
// UML 2.5.1 14.2.3.9.4 and 14.2.3.4.5: a signal with no transition in the active substate is offered to
// each enclosing state in turn. A substate miss that the composite handles is Taken, and nothing is
// reported as ignored on the way up.
//
// Composite_miss_all_the_way_up_Should_BeIgnoredExactlyOnce:
// UML 2.5.1 14.2.3.9.1 after 14.2.3.9.4: only when no state of the active chain (substate, then each
// container) has an enabled transition is the signal discarded. It is Ignored once for the whole chain,
// not once per level: one step, one OnUnhandled call, one SignalIgnored.
//
// Substate_refusal_Should_ShadowTheContainersTransition:
// UML 2.5.1 14.2.3.9.4 priority: "a Transition originating from a substate has higher priority than a
// conflicting Transition originating from any of its containing States". An explicit refusal is a row of
// its state, so a substate's refusal shadows the composite's transition on that signal.
//
// Substate_RefuseOthers_Should_YieldToTheContainerAndAnswerAFullMiss:
// RefuseOthers is consulted only after the whole chain, so a substate's RefuseOthers does not
// swallow a signal its container handles (14.2.3.9.4 still lets the container take it), and it answers
// a signal nothing in the chain decides.
//
// Released_deferred_signal_Should_BeRefusedByTheNewConfiguration:
// UML 2.5.1 14.2.3.4.4: a deferred signal is dispatched again once the configuration changes. If the
// new configuration refuses it, the released signal is a Refused step with the reason; it is not kept.
//
// Orthogonal_regions_Should_TakeRefuseAndRefuseOthersInThatOrder:
// UML 2.5.1 14.2.3.9.4 (orthogonal regions): each region contributes at most one transition. A region
// that takes the signal makes the step Taken even when another region has no row for it; an explicit
// refusal in a region answers when no region takes it, and RefuseOthers after that.
//
// Refusal_queries_Should_KeepRefusalsApartFromTransitionsAndAbsentPairs:
// SignalsHandledIn stays transitions only; refusals are reported by SignalsRefusedIn and
// RefusesOthers, so a transition, a refusal and an absent pair are three different answers.
//
// Mermaid_Should_DrawRefusalsAsStateLines:
// Mermaid draws a refusal as a state line (`T / refuse`, `others / refuse`), never an arrow.
//
// Exhaustive_machine_Should_RunAndStillIgnoreASignalOutsideItsUniverse:
// An `.Exhaustive()` machine compiles only when every pair of its universe is decided; it runs
// like any other machine. A signal outside the declared universe is refused by a RefuseOthers (Broken)
// and otherwise still Ignored (14.2.3.9.1).
//
// Definition_Should_RecordRefusalsAndRejectConflictingOnes:
// The run-time definition keeps refusals beside the UML model (State.Refusals and
// State.RefuseOthersDelegate), and Build enforces what the generator reports as SM023.
#endregion

using RamaniExamples;

namespace RamaniUmlConformance;

[TestTag("Uml")]
public class Refusal_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Refusal_Given_>();

  private sealed class Recorder : IMachineStepObserver
  {
    public List<MachineStep> Steps { get; } = [];

    public List<string> Events { get; } = [];

    public void OnStep(MachineStep machineStep) => Steps.Add(machineStep);

    public MachineStep LastMachineStep => Steps[^1];
  }

  private static (GateLogMachine Machine, RefusalLog Log, Recorder Recorder) Gate()
  {
    GateLogMachine gateLogMachine = new();
    RefusalLog refusalLog = new();
    Recorder recorder = new();
    gateLogMachine.MachineStepObserver = recorder;
    gateLogMachine.SignalIgnored += ignoredSignal => recorder.Events.Add($"ignored {ignoredSignal.Signal.GetType().Name} in {string.Join("/", ignoredSignal.MachineConfiguration.ActiveStates)}");
    gateLogMachine.SignalRefused += refusedSignal => recorder.Events.Add($"refused {refusedSignal.Signal.GetType().Name}: {refusedSignal.Reason}");
    gateLogMachine.Start(refusalLog);
    return (gateLogMachine, refusalLog, recorder);
  }

  private static (RefusalNestMachine Machine, Recorder Recorder) Nest()
  {
    RefusalNestMachine refusalNestMachine = new();
    Recorder recorder = new();
    refusalNestMachine.MachineStepObserver = recorder;
    refusalNestMachine.SignalIgnored += ignoredSignal => recorder.Events.Add($"ignored {ignoredSignal.Signal.GetType().Name}");
    refusalNestMachine.SignalRefused += refusedSignal => recorder.Events.Add($"refused {refusedSignal.Signal.GetType().Name}: {refusedSignal.Reason}");
    refusalNestMachine.Start(new RefusalLog());
    return (refusalNestMachine, recorder);
  }

  public static async Task Event_discarded_Should_BeIgnoredAndRaiseOneSignalIgnored()
  {
    GateLogMachine gateLogMachine = new();
    RefusalLog refusalLog = new();
    Recorder recorder = new();
    gateLogMachine.MachineStepObserver = recorder;
    List<IgnoredSignal<RefusalLog>> ignored = [];
    gateLogMachine.SignalIgnored += ignored.Add;
    gateLogMachine.Start(refusalLog);

    gateLogMachine.Send(new GatePing());

    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Ignored);
    recorder.LastMachineStep.Reason.ShouldBeNull();
    gateLogMachine.State.ShouldBe(GateState.Idle);
    gateLogMachine.Unhandled.ShouldBe(["GatePing in Idle"]);
    IgnoredSignal<RefusalLog> payloadIgnoredSignal = ignored.ShouldHaveSingleItem();
    payloadIgnoredSignal.Signal.ShouldBeOfType<GatePing>();
    payloadIgnoredSignal.MachineConfiguration.ActiveStates.ShouldBe(["Idle"]);
    payloadIgnoredSignal.Context.ShouldBeSameAs(refusalLog);
    await Task.CompletedTask;
  }

  public static async Task Explicit_refusal_Should_BeRefusedWithItsReasonNotIgnored()
  {
    (GateLogMachine gateLogMachine, _, Recorder recorder) = Gate();

    gateLogMachine.Send(new GateStop());

    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.LastMachineStep.Reason.ShouldBe("not running");
    gateLogMachine.Unhandled.ShouldBeEmpty();
    recorder.Events.ShouldBe(["refused GateStop: not running"]);
    gateLogMachine.State.ShouldBe(GateState.Idle);
    await Task.CompletedTask;
  }

  public static async Task Guarded_transition_beside_refusal_Should_FallBackToTheRefusalWhenTheGuardIsFalse()
  {
    (GateLogMachine gateLogMachine, RefusalLog refusalLog, Recorder recorder) = Gate();

    gateLogMachine.Send(new GatePoke());
    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.LastMachineStep.Reason.ShouldBe("poke not allowed");

    refusalLog.AllowPoke = true;
    gateLogMachine.Send(new GatePoke());
    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Taken);
    recorder.LastMachineStep.Reason.ShouldBeNull();
    refusalLog.Entries.ShouldBe(["poked"]);
    await Task.CompletedTask;
  }

  public static async Task RefuseOthers_Should_RefuseEverySignalTheStateDoesNotDecide()
  {
    (GateLogMachine gateLogMachine, _, Recorder recorder) = Gate();
    gateLogMachine.Send(new GateGo());

    gateLogMachine.Send(new GatePing());
    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.LastMachineStep.Reason.ShouldBe("busy: ping");
    gateLogMachine.Send(new GateGo());
    recorder.LastMachineStep.Reason.ShouldBe("busy");
    gateLogMachine.Send(new GateStop());
    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Taken);

    gateLogMachine.State.ShouldBe(GateState.Idle);
    gateLogMachine.Unhandled.ShouldBeEmpty();
    recorder.Events.ShouldBe(["refused GatePing: busy: ping", "refused GateGo: busy"]);
    await Task.CompletedTask;
  }

  public static async Task Composite_bubble_up_Should_LetTheContainerTakeASubstateMissWithoutAnIgnored()
  {
    (RefusalNestMachine refusalNestMachine, Recorder recorder) = Nest();

    refusalNestMachine.Send(new RnGo());

    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Taken);
    refusalNestMachine.State.ShouldBe(RefusalNest.Away);
    refusalNestMachine.Unhandled.ShouldBeEmpty();
    recorder.Events.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Composite_miss_all_the_way_up_Should_BeIgnoredExactlyOnce()
  {
    (RefusalNestMachine refusalNestMachine, Recorder recorder) = Nest();

    refusalNestMachine.Send(new RnPing());

    recorder.Steps.Count(static machineStep => machineStep.MachineStepOutcome == MachineStepOutcome.Ignored).ShouldBe(1);
    refusalNestMachine.Unhandled.ShouldBe(["RnPing in InnerA"]);
    recorder.Events.ShouldBe(["ignored RnPing"]);
    refusalNestMachine.State.ShouldBe(RefusalNest.InnerA);
    await Task.CompletedTask;
  }

  public static async Task Substate_refusal_Should_ShadowTheContainersTransition()
  {
    (RefusalNestMachine refusalNestMachine, Recorder recorder) = Nest();
    refusalNestMachine.Send(new RnNext());

    refusalNestMachine.Send(new RnGo());

    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.LastMachineStep.Reason.ShouldBe("inner says no");
    refusalNestMachine.State.ShouldBe(RefusalNest.InnerB);
    await Task.CompletedTask;
  }

  public static async Task Substate_RefuseOthers_Should_YieldToTheContainerAndAnswerAFullMiss()
  {
    (RefusalNestMachine refusalNestMachine, Recorder recorder) = Nest();
    refusalNestMachine.Send(new RnNext());

    refusalNestMachine.Send(new RnPing());
    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.LastMachineStep.Reason.ShouldBe("InnerB refuses ping");

    refusalNestMachine.Send(new RnStop());
    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Taken);
    refusalNestMachine.State.ShouldBe(RefusalNest.Away);
    refusalNestMachine.Unhandled.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Released_deferred_signal_Should_BeRefusedByTheNewConfiguration()
  {
    (RefusalNestMachine refusalNestMachine, Recorder recorder) = Nest();
    refusalNestMachine.Send(new RnHold());
    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Deferred);

    refusalNestMachine.Send(new RnNext());

    MachineStep refusedMachineStep = recorder.Steps.Last(static machineStep => machineStep.Signal is RnHold);
    refusedMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    refusedMachineStep.Reason.ShouldBe("InnerB refuses");
    refusalNestMachine.Deferred.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Orthogonal_regions_Should_TakeRefuseAndRefuseOthersInThatOrder()
  {
    RefusalOrthoMachine refusalOrthoMachine = new();
    Recorder recorder = new();
    refusalOrthoMachine.MachineStepObserver = recorder;
    refusalOrthoMachine.Start(new RefusalLog());

    refusalOrthoMachine.Send(new SplitPing());
    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.LastMachineStep.Reason.ShouldBe("b refuses others");

    refusalOrthoMachine.Send(new SplitGo());
    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Taken);
    refusalOrthoMachine.MachineConfiguration.ActiveStates.ShouldContain("A2");

    refusalOrthoMachine.Send(new SplitGo());
    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.LastMachineStep.Reason.ShouldBe("a2 says no");

    refusalOrthoMachine.Send(new SplitStop());
    recorder.LastMachineStep.Reason.ShouldBe("b says stop is not legal");
    await Task.CompletedTask;
  }

  public static async Task Refusal_queries_Should_KeepRefusalsApartFromTransitionsAndAbsentPairs()
  {
    GateLogMachine.SignalsHandledIn(GateState.Idle).ShouldBe([typeof(GateGo), typeof(GatePoke)]);
    GateLogMachine.SignalsRefusedIn(GateState.Idle).ShouldBe([typeof(GateStop), typeof(GatePoke)]);
    GateLogMachine.RefusesOthers(GateState.Idle).ShouldBeFalse();
    GateLogMachine.SignalsRefusedIn(GateState.Busy).ShouldBeEmpty();
    GateLogMachine.RefusesOthers(GateState.Busy).ShouldBeTrue();
    TaskPhaseMachine.SignalsRefusedIn(TaskPhase.Backlog).ShouldBeEmpty();
    TaskPhaseMachine.RefusesOthers(TaskPhase.Backlog).ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Mermaid_Should_DrawRefusalsAsStateLines()
  {
    GateLogMachine.Mermaid.ShouldContain("GateStop / refuse");
    GateLogMachine.Mermaid.ShouldContain("others / refuse");
    GateLogMachine.Mermaid.ShouldNotContain("Idle --> Idle");
    GateLogMachine.Mermaid.ShouldContain("Busy --> Idle : GateStop");
    await Task.CompletedTask;
  }

  public static async Task Exhaustive_machine_Should_RunAndStillIgnoreASignalOutsideItsUniverse()
  {
    LampMachine lampMachine = new();
    Recorder recorder = new();
    lampMachine.MachineStepObserver = recorder;
    lampMachine.Start(new RefusalLog());

    lampMachine.Send(new LampRepair());
    recorder.LastMachineStep.Reason.ShouldBe("nothing to repair");
    lampMachine.Send(new LampBreak());
    lampMachine.Send(new LampSwitch());
    recorder.LastMachineStep.Reason.ShouldBe("the lamp is broken");
    lampMachine.Send(new GatePing());
    recorder.LastMachineStep.Reason.ShouldBe("the lamp is broken");
    lampMachine.Send(new LampRepair());
    lampMachine.Send(new GatePing());
    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Ignored);
    LampMachine.Definition().IsExhaustive.ShouldBeTrue();
    LampMachine.Definition().DeclaredSignals.ShouldBe([typeof(LampSwitch), typeof(LampBreak), typeof(LampRepair)]);
    await Task.CompletedTask;
  }

  public static async Task Definition_Should_RecordRefusalsAndRejectConflictingOnes()
  {
    StateMachineDefinition stateMachineDefinition = GateLogMachine.Definition();
    State idleState = stateMachineDefinition.Regions[0].Subvertices.OfType<State>().Single(static state => state.Name == "Idle");
    idleState.Refusals.Select(static stateRefusal => $"{stateRefusal.Trigger.Name}: {stateRefusal.Reason}").ShouldBe(["GateStop: not running", "GatePoke: poke not allowed"]);
    idleState.RefuseOthersDelegate.ShouldBeNull();
    stateMachineDefinition.Regions[0].Subvertices.OfType<State>().Single(static state => state.Name == "Busy").RefuseOthersDelegate.ShouldNotBeNull();

    Should.Throw<InvalidOperationException>(() => Machine.Named<GateState, RefusalLog>("dup").Initial(GateState.Idle).State(GateState.Idle).Refuse<GateStop>("a").Refuse<GateStop>("b"));
    Should.Throw<InvalidOperationException>(() => Machine.Named<GateState, RefusalLog>("mix").Initial(GateState.Idle).State(GateState.Idle).Defer<GateStop>().Refuse<GateStop>("a"));
    Should.Throw<InvalidOperationException>(() => Machine.Named<GateState, RefusalLog>("mix").Initial(GateState.Idle).State(GateState.Idle).Refuse<GateStop>("a").Defer<GateStop>());
    Should.Throw<InvalidOperationException>(() => Machine.Named<GateState, RefusalLog>("two").Initial(GateState.Idle).State(GateState.Idle).RefuseOthers(static (_, _) => "a").RefuseOthers(static (_, _) => "b"));
    await Task.CompletedTask;
  }
}
