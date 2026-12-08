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
// , orthogonal Plan: explicit refusals of the regions answer first; with none, the machine-wide
// RefuseOthers answers with the first active leaf in configuration order as its state.
//
// Machine_level_surface_Should_ShowTheMachineWideRefusalOnce:
// (task 008 kept refusals visible apart from absent pairs): the per-state queries never synthesize
// a machine-wide row; MachineRefusesOthers answers for the machine, and the diagram draws one note.
//
// Builder_Should_KeepTheFactoryAndRejectASecondCall:
// Build lowers the machine-wide factory into StateMachineDefinition.RefuseOthers, and a second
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

    public void OnStep(MachineStep step) => Steps.Add(step);

    public MachineStep Last => Steps[^1];
  }

  private static (BayMachine Machine, Recorder Recorder) Bay()
  {
    BayMachine machine = new();
    Recorder recorder = new();
    machine.StepObserver = recorder;
    machine.SignalIgnored += ignored => recorder.Events.Add($"ignored {ignored.Signal.GetType().Name}");
    machine.SignalRefused += refused => recorder.Events.Add($"refused {refused.Signal.GetType().Name}: {refused.Reason}");
    machine.Start(new RefusalLog());
    return (machine, recorder);
  }

  public static async Task Machine_wide_RefuseOthers_Should_RefuseAFullMissWithTheInnermostState()
  {
    (BayMachine machine, Recorder recorder) = Bay();

    machine.Send(new BayPing());

    recorder.Last.Outcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.Last.Reason.ShouldBe("BayPing is not legal in Loading");
    machine.State.ShouldBe(RamaniExamples.Bay.Loading);
    machine.Unhandled.ShouldBeEmpty();
    recorder.Events.ShouldBe(["refused BayPing: BayPing is not legal in Loading"]);
    await Task.CompletedTask;
  }

  public static async Task State_level_RefuseOthers_Should_TakePrecedenceOverTheMachineWideOne()
  {
    (BayMachine machine, Recorder recorder) = Bay();
    machine.Send(new BayNext());

    machine.Send(new BayPing());

    recorder.Last.Outcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.Last.Reason.ShouldBe("sealed refuses BayPing");
    recorder.Events.ShouldBe(["refused BayPing: sealed refuses BayPing"]);
    await Task.CompletedTask;
  }

  public static async Task Machine_wide_RefuseOthers_Should_YieldToTransitionsAndDeferrals()
  {
    (BayMachine machine, Recorder recorder) = Bay();

    machine.Send(new BayHold());
    recorder.Last.Outcome.ShouldBe(MachineStepOutcome.Deferred);

    machine.Send(new BayLeave());
    recorder.Steps.ShouldContain(static step => step.Outcome == MachineStepOutcome.Taken);
    machine.State.ShouldBe(RamaniExamples.Bay.Away);

    recorder.Last.Outcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.Last.Reason.ShouldBe("BayHold is not legal in Away");
    machine.Unhandled.ShouldBeEmpty();
    recorder.Events.ShouldBe(["refused BayHold: BayHold is not legal in Away"]);
    await Task.CompletedTask;
  }

  public static async Task Signal_outside_the_universe_Should_BeRefusedByTheMachineWideRefuseOthers()
  {
    (BayMachine machine, Recorder recorder) = Bay();
    machine.Send(new BayLeave());

    machine.Send(new BayStranger());

    recorder.Last.Outcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.Last.Reason.ShouldBe("BayStranger is not legal in Away");
    machine.Unhandled.ShouldBeEmpty();
    recorder.Events.ShouldNotContain(static e => e.StartsWith("ignored", StringComparison.Ordinal));
    await Task.CompletedTask;
  }

  public static async Task Exhaustive_machine_Should_BeDecidedByTheMachineWideFallback()
  {
    KioskMachine machine = new();
    Recorder recorder = new();
    machine.StepObserver = recorder;
    machine.Start(new RefusalLog());

    machine.Send(new KioskPay());
    recorder.Last.Outcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.Last.Reason.ShouldBe("KioskPay: not while Idle");

    machine.Send(new KioskStart());
    machine.Send(new KioskStart());
    recorder.Last.Reason.ShouldBe("KioskStart: not while Serving");
    KioskMachine.Definition().IsExhaustive.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task Orthogonal_machine_Should_PassTheFirstActiveLeafToTheMachineWideFactory()
  {
    SplitBayMachine machine = new();
    Recorder recorder = new();
    machine.StepObserver = recorder;
    machine.Start(new RefusalLog());

    machine.Send(new SplitBayStop());
    recorder.Last.Reason.ShouldBe("left says stop is not legal");

    machine.Send(new SplitBayPing());
    recorder.Last.Outcome.ShouldBe(MachineStepOutcome.Refused);
    recorder.Last.Reason.ShouldBe("first leaf Left");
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
    BayMachine.Definition().RefuseOthers.ShouldNotBeNull();
    GateLogMachine.Definition().RefuseOthers.ShouldBeNull();

    StateMachineBuilder<Kiosk, RefusalLog> builder = Machine.Named<Kiosk, RefusalLog>("twice")
      .RefuseOthers(static (_, _, _) => "first");
    InvalidOperationException exception = Should.Throw<InvalidOperationException>(() => builder.RefuseOthers(static (_, _, _) => "second"));
    exception.Message.ShouldContain("already declares a machine-wide RefuseOthers");
    await Task.CompletedTask;
  }
}
