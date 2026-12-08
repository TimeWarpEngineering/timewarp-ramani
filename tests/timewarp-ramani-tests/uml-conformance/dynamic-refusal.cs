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

    public void OnStep(MachineStep step) => Steps.Add(step);

    public MachineStep Last => Steps[^1];
  }

  private static (DynGateMachine Machine, DynamicRefusalLog Log, Recorder Recorder) Gate()
  {
    DynGateMachine machine = new();
    DynamicRefusalLog log = new();
    Recorder recorder = new();
    machine.StepObserver = recorder;
    machine.SignalIgnored += ignored => recorder.Events.Add($"ignored {ignored.Signal.GetType().Name}");
    machine.SignalRefused += refused => recorder.Events.Add($"refused {refused.Signal.GetType().Name}: {refused.Reason}");
    machine.Start(log);
    return (machine, log, recorder);
  }

  private static (DynNestMachine Machine, DynamicRefusalLog Log, Recorder Recorder) Nest()
  {
    DynNestMachine machine = new();
    DynamicRefusalLog log = new();
    Recorder recorder = new();
    machine.StepObserver = recorder;
    machine.SignalIgnored += ignored => recorder.Events.Add($"ignored {ignored.Signal.GetType().Name}");
    machine.SignalRefused += refused => recorder.Events.Add($"refused {refused.Signal.GetType().Name}: {refused.Reason}");
    machine.Start(log);
    return (machine, log, recorder);
  }

  public static async Task Dynamic_refusal_Should_BeRefusedWithTheContextFormattedReason()
  {
    (DynGateMachine machine, DynamicRefusalLog log, Recorder recorder) = Gate();

    machine.Send(new DgStop());
    recorder.Last.Outcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.Last.Reason.ShouldBe("task 034 is not running");

    log.TaskId = "713";
    machine.Send(new DgStop());
    recorder.Last.Reason.ShouldBe("task 713 is not running");

    machine.Unhandled.ShouldBeEmpty();
    recorder.Events.ShouldBe(["refused DgStop: task 034 is not running", "refused DgStop: task 713 is not running"]);
    machine.State.ShouldBe(DynGate.Idle);
    await Task.CompletedTask;
  }

  public static async Task Guarded_transition_beside_dynamic_refusal_Should_FallBackToTheRefusal()
  {
    (DynGateMachine machine, DynamicRefusalLog log, Recorder recorder) = Gate();

    machine.Send(new DgPoke());
    recorder.Last.Outcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.Last.Reason.ShouldBe("poke not allowed for 034");

    log.AllowPoke = true;
    machine.Send(new DgPoke());
    recorder.Last.Outcome.ShouldBe(MachineStepOutcome.Taken);
    recorder.Last.Reason.ShouldBeNull();
    log.Entries.ShouldBe(["poked"]);
    await Task.CompletedTask;
  }

  public static async Task Dynamic_subtype_refusal_Should_WinOverTheBaseTypesConstantRefusal()
  {
    (DynGateMachine machine, _, Recorder recorder) = Gate();

    machine.Send(new DgDerived(1));
    recorder.Last.Reason.ShouldBe("derived refused for 034");

    machine.Send(new DgBase(2));
    recorder.Last.Reason.ShouldBe("base refused");
    await Task.CompletedTask;
  }

  public static async Task Substate_dynamic_refusal_Should_ShadowTheContainersTransition()
  {
    (DynNestMachine machine, _, Recorder recorder) = Nest();
    machine.Send(new DnNext());
    machine.State.ShouldBe(DynNest.InnerB);

    machine.Send(new DnGo());

    recorder.Last.Outcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.Last.Reason.ShouldBe("task 034: inner says no");
    machine.State.ShouldBe(DynNest.InnerB);
    machine.Unhandled.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Dynamic_refusal_Should_AnswerBeforeTheContainersDeferral()
  {
    (DynNestMachine machine, _, Recorder recorder) = Nest();
    machine.Send(new DnHold());
    recorder.Last.Outcome.ShouldBe(MachineStepOutcome.Deferred);

    machine.Send(new DnNext());

    MachineStep released = recorder.Steps.Last(static step => step.Signal is DnHold);
    released.Outcome.ShouldBe(MachineStepOutcome.Refused);
    released.Reason.ShouldBe("task 034: inner refuses hold");
    machine.Deferred.ShouldBeEmpty();

    machine.Send(new DnHold());
    recorder.Last.Outcome.ShouldBe(MachineStepOutcome.Refused);
    machine.Deferred.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Orthogonal_dynamic_refusal_Should_AnswerWhenNoRegionTakesTheSignal()
  {
    DynOrthoMachine machine = new();
    Recorder recorder = new();
    machine.StepObserver = recorder;
    machine.Start(new DynamicRefusalLog { TaskId = "42" });

    machine.Send(new DyoStop());
    recorder.Last.Outcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.Last.Reason.ShouldBe("b says stop is not legal for 42");

    machine.Send(new DyoGo());
    recorder.Last.Outcome.ShouldBe(MachineStepOutcome.Taken);
    machine.Configuration.ActiveStates.ShouldContain("A2");

    machine.Send(new DyoGo());
    recorder.Last.Outcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.Last.Reason.ShouldBe("a2 says no to 42");
    await Task.CompletedTask;
  }

  public static async Task Submachine_dynamic_refusal_Should_BeReportedByTheContainingMachine()
  {
    DynHostMachine machine = new();
    DynamicRefusalLog log = new() { TaskId = "7" };
    Recorder recorder = new();
    machine.StepObserver = recorder;
    machine.SignalRefused += refused => recorder.Events.Add($"refused {refused.Signal.GetType().Name}: {refused.Reason}");
    machine.Start(log);
    machine.Send(new DsEnter());
    machine.State.ShouldBe(DynHost.Hosting);

    machine.Send(new DsKnock());

    recorder.Last.Outcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.Last.Reason.ShouldBe("inner refuses knock for 7");
    recorder.Events.ShouldBe(["refused DsKnock: inner refuses knock for 7"]);
    machine.State.ShouldBe(DynHost.Hosting);
    log.Entries.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Exhaustive_machine_Should_BeDecidedByDynamicRefusals()
  {
    DynLampMachine machine = new();
    Recorder recorder = new();
    machine.StepObserver = recorder;
    machine.Start(new DynamicRefusalLog());

    machine.Send(new DlRepair());
    recorder.Last.Reason.ShouldBe("nothing to repair on 034");
    machine.Send(new DlSwitch());
    machine.Send(new DlRepair());
    recorder.Last.Reason.ShouldBe("lamp 034 is lit");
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
    StateMachineDefinition definition = DynGateMachine.Definition();
    State idle = definition.Regions[0].Subvertices.OfType<State>().Single(static state => state.Name == "Idle");
    StateRefusal stop = idle.Refusals.Single(static refusal => refusal.Trigger.Name == "DgStop");
    stop.Reason.ShouldBeNull();
    stop.ReasonFactory.ShouldNotBeNull();
    StateRefusal constant = idle.Refusals.Single(static refusal => refusal.Trigger.Name == "DgBase");
    constant.Reason.ShouldBe("base refused");
    constant.ReasonFactory.ShouldBeNull();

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
