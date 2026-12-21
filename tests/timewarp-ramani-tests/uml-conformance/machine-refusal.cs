#region Purpose
// Task 012 conformance: the machine-wide `.RefuseOthers(reason)`, the RefuseOthers of UML's implicit top
// state. It answers last, after the whole active chain (state-level RefuseOthers included), refuses
// signals outside the universe, never lets OnUnhandled run, and shows once on the machine-level surface.
#endregion
#region Design
// The machines are in machine-refusal-log-machines.cs. Each test records the steps and both events, as
// refusal.cs does, so it asserts the outcome, the reason and the event count together.
//
// Machine_wide_RefuseOthers_Should_RefuseAFullMissWithTheInnermostState:
// A signal no state of the active chain decides is refused by the machine-wide RefuseOthers, not
// ignored. The factory gets the innermost active state, so the reason is per state. OnUnhandled does not run.
//
// State_level_RefuseOthers_Should_TakePrecedenceOverTheMachineWideOne:
// A state-level RefuseOthers still takes precedence (the innermost declarer answers); the
// machine-wide one is consulted only after it.
//
// Machine_wide_RefuseOthers_Should_YieldToTransitionsAndDeferrals:
// Transitions of the chain (a container's included, 14.2.3.9.4) and deferrals (14.2.3.4.4) are
// tried before the machine-wide refusal, so it never swallows a signal the chain decides.
// The deferred BayHold is released on leaving Loading; Away does not decide it, so it is refused there.
//
// Signal_outside_the_universe_Should_BeRefusedByTheMachineWideRefuseOthers:
// A signal outside the machine's signal universe (no state names its type) is refused too,
// matching state-level RefuseOthers.
//
// Exhaustive_machine_Should_BeDecidedByTheMachineWideFallback:
// An exhaustive machine whose states decide only their own rows compiles because the
// machine-wide RefuseOthers decides every other pair (SM027 satisfied); a method group is a valid factory.
//
// Orthogonal_machine_Should_PassTheFirstActiveLeafToTheMachineWideFactory:
// Orthogonal Plan: explicit refusals of the regions answer first; with none, the machine-wide
// RefuseOthers answers with the first active leaf in configuration order as its state.
//
// Machine_level_surface_Should_ShowTheMachineWideRefusalOnce:
// (task 008 kept refusals visible apart from absent pairs): the per-state queries never synthesize
// a machine-wide row; MachineRefusesOthers answers for the machine, and the diagram draws one note.
//
// Builder_Should_KeepTheFactoryAndRejectASecondCall:
// Build lowers the machine-wide factory into StateMachineDefinition.RefuseOthersDelegate, and a second
// call throws, as a second state-level RefuseOthers does.
#endregion

using RamaniExamples;

namespace RamaniUmlConformance;

[TestTag("Uml")]
public class MachineRefusal_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<MachineRefusal_Given_>();

  private sealed class Recorder : IMachineStepObserver
  {
    public List<MachineStep> Steps { get; } = [];

    public List<string> Events { get; } = [];

    public void OnStep(MachineStep machineStep) => Steps.Add(machineStep);

    public MachineStep LastMachineStep => Steps[^1];
  }

  private static (BayMachine Machine, Recorder Recorder) Bay()
  {
    BayMachine bayMachine = new();
    Recorder recorder = new();
    bayMachine.MachineStepObserver = recorder;
    bayMachine.SignalIgnored += ignoredSignal => recorder.Events.Add($"ignored {ignoredSignal.Signal.GetType().Name}");
    bayMachine.SignalRefused += refusedSignal => recorder.Events.Add($"refused {refusedSignal.Signal.GetType().Name}: {refusedSignal.Reason}");
    bayMachine.Start(new RefusalLog());
    return (bayMachine, recorder);
  }

  public static async Task Machine_wide_RefuseOthers_Should_RefuseAFullMissWithTheInnermostState()
  {
    (BayMachine bayMachine, Recorder recorder) = Bay();

    bayMachine.Send(new BayPing());

    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.LastMachineStep.Reason.ShouldBe("BayPing is not legal in Loading");
    bayMachine.State.ShouldBe(RamaniExamples.Bay.Loading);
    bayMachine.Unhandled.ShouldBeEmpty();
    recorder.Events.ShouldBe(["refused BayPing: BayPing is not legal in Loading"]);
    await Task.CompletedTask;
  }

  public static async Task State_level_RefuseOthers_Should_TakePrecedenceOverTheMachineWideOne()
  {
    (BayMachine bayMachine, Recorder recorder) = Bay();
    bayMachine.Send(new BayNext());

    bayMachine.Send(new BayPing());

    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.LastMachineStep.Reason.ShouldBe("sealed refuses BayPing");
    recorder.Events.ShouldBe(["refused BayPing: sealed refuses BayPing"]);
    await Task.CompletedTask;
  }

  public static async Task Machine_wide_RefuseOthers_Should_YieldToTransitionsAndDeferrals()
  {
    (BayMachine bayMachine, Recorder recorder) = Bay();

    bayMachine.Send(new BayHold());
    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Deferred);

    bayMachine.Send(new BayLeave());
    recorder.Steps.ShouldContain(static machineStep => machineStep.MachineStepOutcome == MachineStepOutcome.Taken);
    bayMachine.State.ShouldBe(RamaniExamples.Bay.Away);

    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.LastMachineStep.Reason.ShouldBe("BayHold is not legal in Away");
    bayMachine.Unhandled.ShouldBeEmpty();
    recorder.Events.ShouldBe(["refused BayHold: BayHold is not legal in Away"]);
    await Task.CompletedTask;
  }

  public static async Task Signal_outside_the_universe_Should_BeRefusedByTheMachineWideRefuseOthers()
  {
    (BayMachine bayMachine, Recorder recorder) = Bay();
    bayMachine.Send(new BayLeave());

    bayMachine.Send(new BayStranger());

    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.LastMachineStep.Reason.ShouldBe("BayStranger is not legal in Away");
    bayMachine.Unhandled.ShouldBeEmpty();
    recorder.Events.ShouldNotContain(static e => e.StartsWith("ignored", StringComparison.Ordinal));
    await Task.CompletedTask;
  }

  public static async Task Exhaustive_machine_Should_BeDecidedByTheMachineWideFallback()
  {
    KioskMachine kioskMachine = new();
    Recorder recorder = new();
    kioskMachine.MachineStepObserver = recorder;
    kioskMachine.Start(new RefusalLog());

    kioskMachine.Send(new KioskPay());
    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.LastMachineStep.Reason.ShouldBe("KioskPay: not while Idle");

    kioskMachine.Send(new KioskStart());
    kioskMachine.Send(new KioskStart());
    recorder.LastMachineStep.Reason.ShouldBe("KioskStart: not while Serving");
    KioskMachine.Definition().IsExhaustive.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task Orthogonal_machine_Should_PassTheFirstActiveLeafToTheMachineWideFactory()
  {
    SplitBayMachine splitBayMachine = new();
    Recorder recorder = new();
    splitBayMachine.MachineStepObserver = recorder;
    splitBayMachine.Start(new RefusalLog());

    splitBayMachine.Send(new SplitBayStop());
    recorder.LastMachineStep.Reason.ShouldBe("left says stop is not legal");

    splitBayMachine.Send(new SplitBayPing());
    recorder.LastMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.LastMachineStep.Reason.ShouldBe("first leaf Left");
    await Task.CompletedTask;
  }

  public static async Task Machine_level_surface_Should_ShowTheMachineWideRefusalOnce()
  {
    BayMachine.MachineRefusesOthers.ShouldBeTrue();
    BayMachine.RefusesOthers(RamaniExamples.Bay.Loading).ShouldBeFalse();
    BayMachine.RefusesOthers(RamaniExamples.Bay.Sealed).ShouldBeTrue();
    BayMachine.SignalsHandledIn(RamaniExamples.Bay.Loading).ShouldBe([typeof(BayNext)]);
    BayMachine.SignalsRefusedIn(RamaniExamples.Bay.Loading).ShouldBeEmpty();
    GateLogMachine.MachineRefusesOthers.ShouldBeFalse();

    BayMachine.Mermaid.Split('\n').Count(static line => line.Contains("«machine» others / refuse", StringComparison.Ordinal)).ShouldBe(1);
    BayMachine.Mermaid.ShouldContain("note left of Dock");
    BayMachine.Mermaid.Split('\n').Count(static line => line.Contains("others / refuse", StringComparison.Ordinal)).ShouldBe(2);
    GateLogMachine.Mermaid.ShouldNotContain("«machine»");
    await Task.CompletedTask;
  }

  public static async Task Builder_Should_KeepTheFactoryAndRejectASecondCall()
  {
    BayMachine.Definition().RefuseOthersDelegate.ShouldNotBeNull();
    GateLogMachine.Definition().RefuseOthersDelegate.ShouldBeNull();

    StateMachineBuilder<Kiosk, RefusalLog> stateMachineBuilder = Machine.Named<Kiosk, RefusalLog>("twice")
      .RefuseOthers(static (_, _, _) => "first");
    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(() => stateMachineBuilder.RefuseOthers(static (_, _, _) => "second"));
    invalidOperationException.Message.ShouldContain("already declares a machine-wide RefuseOthers");
    await Task.CompletedTask;
  }
}
