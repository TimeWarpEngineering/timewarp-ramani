#region Purpose
// Task 034 conformance: `.Refuse<T>(Func<TContext, string>)` behaves as an explicit refusal everywhere a
// constant `.Refuse<T>` does, and SignalsEffectiveIn lists the signals a state or its containers handle.
#endregion
#region Design
// The machines are in dynamic-refusal-machines.cs. Each refusal test records the steps and the two
// events, so it asserts the outcome, the context-formatted reason and the event count together. The
// SignalsEffectiveIn tests read the generated static query of a flat, a nested and an orthogonal machine.
//
// Dynamic_refusal_Should_BeRefusedWithTheContextFormattedReason:
// A dynamic refusal is Refused with the text its factory builds from the context at the time
// of the step. OnUnhandled does not run, SignalRefused is raised, and no transition fires.
//
// Guarded_transition_beside_dynamic_refusal_Should_FallBackToTheRefusal:
// With UML 2.5.1 14.2.3.9.4: the state's transitions are tried first. With the guard false the
// dynamic refusal (a static method-group factory here) is the fallback; with it true the row fires.
//
// Dynamic_subtype_refusal_Should_WinOverTheBaseTypesConstantRefusal:
// A dynamic refusal of a subtype beside a constant refusal of its base type answers the
// subtype (most specific wins), even though the base was declared first; the base answers the rest.
//
// Substate_dynamic_refusal_Should_ShadowTheContainersTransition:
// With UML 2.5.1 14.2.3.9.4: a dynamic refusal is a row of its state, so a substate's refusal
// shadows a container's transition on the same signal.
//
// Dynamic_refusal_Should_AnswerBeforeTheContainersDeferral:
// With UML 2.5.1 14.2.3.4.4: Outer defers DnHold. In InnerA it is Deferred; once InnerB is
// active, InnerB's dynamic refusal answers before Outer's deferral, so the released signal is Refused
// with the factory text and not kept, and a new DnHold is Refused, not Deferred.
//
// Orthogonal_dynamic_refusal_Should_AnswerWhenNoRegionTakesTheSignal:
// In orthogonal regions (the generated Plan): a region that takes the signal makes the step
// Taken; a region's dynamic refusal answers when no region takes it.
//
// Submachine_dynamic_refusal_Should_BeReportedByTheContainingMachine:
// With UML 2.5.1 14.2.3.4.7: a dynamic refusal inside a submachine shadows the submachine
// state's transition and is reported once by the containing machine with the factory text.
//
// Exhaustive_machine_Should_BeDecidedByDynamicRefusals:
// An `.Exhaustive()` machine whose pairs are decided only by dynamic refusals compiles and runs.
//
// Refusal_queries_and_Mermaid_Should_ListDynamicRefusalsLikeConstantOnes:
// SignalsRefusedIn lists dynamic refusals beside constant ones, in declaration order, and
// SignalsHandledIn stays transitions only. Mermaid draws a dynamic refusal as a constant one is drawn.
//
// Definition_Should_RecordTheFactoryAndRejectConflictingRefusals:
// The run-time definition keeps the factory on State.Refusals (Reason null), and Build rejects
// a dynamic refusal of a type the state already refuses or defers, as the constant overload does.
//
// SignalsEffectiveIn_OnAFlatMachine_Should_EqualSignalsHandledIn:
// A flat machine has no containers, so SignalsEffectiveIn is SignalsHandledIn.
//
// SignalsEffectiveIn_OnNestedComposites_Should_ListInnermostFirstWithoutDuplicates:
// SignalsEffectiveIn walks the state and every composite that contains it, innermost first,
// declaration order within each level, and drops a signal an outer level repeats (DnShared on Mid and
// Outer). SignalsHandledIn stays the state's own rows.
//
// SignalsEffectiveIn_OnAnOrthogonalMachine_Should_IncludeTheOrthogonalStatesRows:
// In an orthogonal machine each region's leaf sees its own rows, then the orthogonal state's.
#endregion

using RamaniExamples;

namespace RamaniUmlConformance;

[TestTag("Uml")]
public class DynamicRefusal_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DynamicRefusal_Given_>();

  private sealed class Recorder : IMachineStepObserver
  {
    public List<MachineStep> Steps { get; } = [];

    public List<string> Events { get; } = [];

    public void OnStep(MachineStep machineStep) => Steps.Add(machineStep);

    public MachineStep LastMachineStep => Steps[^1];
  }

  private static (DynGateMachine Machine, DynamicRefusalLog Log, Recorder Recorder) Gate()
  {
    DynGateMachine dynGateMachine = new();
    DynamicRefusalLog dynamicRefusalLog = new();
    Recorder recorder = new();
    dynGateMachine.MachineStepObserver = recorder;
    dynGateMachine.SignalIgnored += ignoredSignal => recorder.Events.Add($"ignored {ignoredSignal.Signal.GetType().Name}");
    dynGateMachine.SignalRefused += refusedSignal => recorder.Events.Add($"refused {refusedSignal.Signal.GetType().Name}: {refusedSignal.Reason}");
    dynGateMachine.Start(dynamicRefusalLog);
    return (dynGateMachine, dynamicRefusalLog, recorder);
  }

  private static (DynNestMachine Machine, DynamicRefusalLog Log, Recorder Recorder) Nest()
  {
    DynNestMachine dynNestMachine = new();
    DynamicRefusalLog dynamicRefusalLog = new();
    Recorder recorder = new();
    dynNestMachine.MachineStepObserver = recorder;
    dynNestMachine.SignalIgnored += ignoredSignal => recorder.Events.Add($"ignored {ignoredSignal.Signal.GetType().Name}");
    dynNestMachine.SignalRefused += refusedSignal => recorder.Events.Add($"refused {refusedSignal.Signal.GetType().Name}: {refusedSignal.Reason}");
    dynNestMachine.Start(dynamicRefusalLog);
    return (dynNestMachine, dynamicRefusalLog, recorder);
  }

  public static async Task Dynamic_refusal_Should_BeRefusedWithTheContextFormattedReason()
  {
    (DynGateMachine dynGateMachine, DynamicRefusalLog dynamicRefusalLog, Recorder recorder) = Gate();

    dynGateMachine.Send(new DgStop());
    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.LastMachineStep.Reason.ShouldBe("task 034 is not running");

    dynamicRefusalLog.TaskId = "713";
    dynGateMachine.Send(new DgStop());
    recorder.LastMachineStep.Reason.ShouldBe("task 713 is not running");

    dynGateMachine.Unhandled.ShouldBeEmpty();
    recorder.Events.ShouldBe(["refused DgStop: task 034 is not running", "refused DgStop: task 713 is not running"]);
    dynGateMachine.State.ShouldBe(DynGate.Idle);
    await Task.CompletedTask;
  }

  public static async Task Guarded_transition_beside_dynamic_refusal_Should_FallBackToTheRefusal()
  {
    (DynGateMachine dynGateMachine, DynamicRefusalLog dynamicRefusalLog, Recorder recorder) = Gate();

    dynGateMachine.Send(new DgPoke());
    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.LastMachineStep.Reason.ShouldBe("poke not allowed for 034");

    dynamicRefusalLog.AllowPoke = true;
    dynGateMachine.Send(new DgPoke());
    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Taken);
    recorder.LastMachineStep.Reason.ShouldBeNull();
    dynamicRefusalLog.Entries.ShouldBe(["poked"]);
    await Task.CompletedTask;
  }

  public static async Task Dynamic_subtype_refusal_Should_WinOverTheBaseTypesConstantRefusal()
  {
    (DynGateMachine dynGateMachine, _, Recorder recorder) = Gate();

    dynGateMachine.Send(new DgDerived(1));
    recorder.LastMachineStep.Reason.ShouldBe("derived refused for 034");

    dynGateMachine.Send(new DgBase(2));
    recorder.LastMachineStep.Reason.ShouldBe("base refused");
    await Task.CompletedTask;
  }

  public static async Task Substate_dynamic_refusal_Should_ShadowTheContainersTransition()
  {
    (DynNestMachine dynNestMachine, _, Recorder recorder) = Nest();
    dynNestMachine.Send(new DnNext());
    dynNestMachine.State.ShouldBe(DynNest.InnerB);

    dynNestMachine.Send(new DnGo());

    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.LastMachineStep.Reason.ShouldBe("task 034: inner says no");
    dynNestMachine.State.ShouldBe(DynNest.InnerB);
    dynNestMachine.Unhandled.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Dynamic_refusal_Should_AnswerBeforeTheContainersDeferral()
  {
    (DynNestMachine dynNestMachine, _, Recorder recorder) = Nest();
    dynNestMachine.Send(new DnHold());
    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Deferred);

    dynNestMachine.Send(new DnNext());

    MachineStep releasedMachineStep = recorder.Steps.Last(static machineStep => machineStep.Signal is DnHold);
    releasedMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    releasedMachineStep.Reason.ShouldBe("task 034: inner refuses hold");
    dynNestMachine.Deferred.ShouldBeEmpty();

    dynNestMachine.Send(new DnHold());
    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    dynNestMachine.Deferred.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Orthogonal_dynamic_refusal_Should_AnswerWhenNoRegionTakesTheSignal()
  {
    DynOrthoMachine dynOrthoMachine = new();
    Recorder recorder = new();
    dynOrthoMachine.MachineStepObserver = recorder;
    dynOrthoMachine.Start(new DynamicRefusalLog { TaskId = "42" });

    dynOrthoMachine.Send(new DyoStop());
    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.LastMachineStep.Reason.ShouldBe("b says stop is not legal for 42");

    dynOrthoMachine.Send(new DyoGo());
    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Taken);
    dynOrthoMachine.MachineConfiguration.ActiveStates.ShouldContain("A2");

    dynOrthoMachine.Send(new DyoGo());
    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.LastMachineStep.Reason.ShouldBe("a2 says no to 42");
    await Task.CompletedTask;
  }

  public static async Task Submachine_dynamic_refusal_Should_BeReportedByTheContainingMachine()
  {
    DynHostMachine dynHostMachine = new();
    DynamicRefusalLog dynamicRefusalLog = new() { TaskId = "7" };
    Recorder recorder = new();
    dynHostMachine.MachineStepObserver = recorder;
    dynHostMachine.SignalRefused += refusedSignal => recorder.Events.Add($"refused {refusedSignal.Signal.GetType().Name}: {refusedSignal.Reason}");
    dynHostMachine.Start(dynamicRefusalLog);
    dynHostMachine.Send(new DsEnter());
    dynHostMachine.State.ShouldBe(DynHost.Hosting);

    dynHostMachine.Send(new DsKnock());

    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.LastMachineStep.Reason.ShouldBe("inner refuses knock for 7");
    recorder.Events.ShouldBe(["refused DsKnock: inner refuses knock for 7"]);
    dynHostMachine.State.ShouldBe(DynHost.Hosting);
    dynamicRefusalLog.Entries.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Exhaustive_machine_Should_BeDecidedByDynamicRefusals()
  {
    DynLampMachine dynLampMachine = new();
    Recorder recorder = new();
    dynLampMachine.MachineStepObserver = recorder;
    dynLampMachine.Start(new DynamicRefusalLog());

    dynLampMachine.Send(new DlRepair());
    recorder.LastMachineStep.Reason.ShouldBe("nothing to repair on 034");
    dynLampMachine.Send(new DlSwitch());
    dynLampMachine.Send(new DlRepair());
    recorder.LastMachineStep.Reason.ShouldBe("lamp 034 is lit");
    DynLampMachine.Definition().IsExhaustive.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task Refusal_queries_and_Mermaid_Should_ListDynamicRefusalsLikeConstantOnes()
  {
    DynGateMachine.SignalsHandledIn(DynGate.Idle).ShouldBe([typeof(DgGo), typeof(DgPoke)]);
    DynGateMachine.SignalsRefusedIn(DynGate.Idle).ShouldBe([typeof(DgStop), typeof(DgPoke), typeof(DgBase), typeof(DgDerived)]);
    DynNestMachine.SignalsRefusedIn(DynNest.InnerB).ShouldBe([typeof(DnGo), typeof(DnHold)]);
    DynGateMachine.Mermaid.ShouldContain("DgStop / refuse");
    DynGateMachine.Mermaid.ShouldContain("DgDerived / refuse");
    DynGateMachine.Mermaid.ShouldContain("DgBase / refuse");
    DynGateMachine.Mermaid.ShouldNotContain("Idle --> Idle");
    await Task.CompletedTask;
  }

  public static async Task Definition_Should_RecordTheFactoryAndRejectConflictingRefusals()
  {
    StateMachineDefinition stateMachineDefinition = DynGateMachine.Definition();
    State idleState = stateMachineDefinition.Regions[0].Subvertices.OfType<State>().Single(static state => state.Name == "Idle");
    StateRefusal stopStateRefusal = idleState.Refusals.Single(static stateRefusal => stateRefusal.Trigger.Name == "DgStop");
    stopStateRefusal.Reason.ShouldBeNull();
    stopStateRefusal.ReasonFactoryDelegate.ShouldNotBeNull();
    StateRefusal constantStateRefusal = idleState.Refusals.Single(static stateRefusal => stateRefusal.Trigger.Name == "DgBase");
    constantStateRefusal.Reason.ShouldBe("base refused");
    constantStateRefusal.ReasonFactoryDelegate.ShouldBeNull();

    Should.Throw<InvalidOperationException>(() => Machine.Named<DynGate, DynamicRefusalLog>("dup").Initial(DynGate.Idle).State(DynGate.Idle).Refuse<DgStop>("a").Refuse<DgStop>(static _ => "b"));
    Should.Throw<InvalidOperationException>(() => Machine.Named<DynGate, DynamicRefusalLog>("dup").Initial(DynGate.Idle).State(DynGate.Idle).Refuse<DgStop>(static _ => "a").Refuse<DgStop>(static _ => "b"));
    Should.Throw<InvalidOperationException>(() => Machine.Named<DynGate, DynamicRefusalLog>("mix").Initial(DynGate.Idle).State(DynGate.Idle).Defer<DgStop>().Refuse<DgStop>(static _ => "a"));
    Should.Throw<InvalidOperationException>(() => Machine.Named<DynGate, DynamicRefusalLog>("mix").Initial(DynGate.Idle).State(DynGate.Idle).Refuse<DgStop>(static _ => "a").Defer<DgStop>());
    Should.Throw<ArgumentNullException>(() => Machine.Named<DynGate, DynamicRefusalLog>("null").Initial(DynGate.Idle).State(DynGate.Idle).Refuse<DgStop>((Func<DynamicRefusalLog, string>)null!));
    await Task.CompletedTask;
  }

  public static async Task SignalsEffectiveIn_OnAFlatMachine_Should_EqualSignalsHandledIn()
  {
    DynGateMachine.SignalsEffectiveIn(DynGate.Idle).ShouldBe(DynGateMachine.SignalsHandledIn(DynGate.Idle));
    DynGateMachine.SignalsEffectiveIn(DynGate.Busy).ShouldBe([typeof(DgStop)]);
    await Task.CompletedTask;
  }

  public static async Task SignalsEffectiveIn_OnNestedComposites_Should_ListInnermostFirstWithoutDuplicates()
  {
    DynNestMachine.SignalsHandledIn(DynNest.InnerA).ShouldBe([typeof(DnNext)]);
    DynNestMachine.SignalsEffectiveIn(DynNest.InnerA).ShouldBe([typeof(DnNext), typeof(DnShared), typeof(DnGo)]);
    DynNestMachine.SignalsHandledIn(DynNest.InnerB).ShouldBeEmpty();
    DynNestMachine.SignalsEffectiveIn(DynNest.InnerB).ShouldBe([typeof(DnShared), typeof(DnGo)]);
    DynNestMachine.SignalsEffectiveIn(DynNest.Mid).ShouldBe([typeof(DnShared), typeof(DnGo)]);
    DynNestMachine.SignalsEffectiveIn(DynNest.Outer).ShouldBe([typeof(DnGo), typeof(DnShared)]);
    DynNestMachine.SignalsEffectiveIn(DynNest.Away).ShouldBe([typeof(DnNext)]);
    await Task.CompletedTask;
  }

  public static async Task SignalsEffectiveIn_OnAnOrthogonalMachine_Should_IncludeTheOrthogonalStatesRows()
  {
    DynOrthoMachine.SignalsEffectiveIn(DynOrtho.A1).ShouldBe([typeof(DyoGo), typeof(DyoLeave)]);
    DynOrthoMachine.SignalsEffectiveIn(DynOrtho.A2).ShouldBe([typeof(DyoReset), typeof(DyoLeave)]);
    DynOrthoMachine.SignalsEffectiveIn(DynOrtho.B1).ShouldBe([typeof(DyoReset), typeof(DyoLeave)]);
    DynOrthoMachine.SignalsHandledIn(DynOrtho.B1).ShouldBe([typeof(DyoReset)]);
    await Task.CompletedTask;
  }
}
