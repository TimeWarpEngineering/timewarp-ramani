#region Purpose
// Machines for the task 008 refusal conformance tests (refusal.cs): flat without a pump, hierarchical
// with a deferral (pump), orthogonal, and one `.Exhaustive()` machine with a declared signal universe.
#endregion
#region Design
// GateLogMachine is flat and has no run-to-completion feature, so its Dispatch returns the outcome only
// because it refuses (DispatchReturnsOutcome). RefusalNestMachine covers bubble-up (a substate miss the
// composite handles, a miss all the way up), a substate's explicit refusal shadowing the composite's
// transition, RefuseOthers consulted after the container, and a deferred signal refused once released.
// RefusalOrthoMachine covers the orthogonal Plan. LampMachine compiles only because every pair of its
// declared universe is decided. SM028 is off for the test project (tests/Directory.Build.props); the
// dead ends of the orthogonal machine are intended (SM010).
//
// A2 and B1 only refuse: the test reads refusals, not progress.
#endregion

namespace RamaniExamples;

public enum GateState
{
  Idle,
  Busy,
}

public sealed record GateGo : ISignal;

public sealed record GateStop : ISignal;

public sealed record GatePoke : ISignal;

public sealed record GatePing : ISignal;

public sealed class RefusalLog
{
  public List<string> Entries { get; } = [];

  public bool AllowPoke { get; set; }
}

public sealed partial class GateLogMachine
{
  public List<string> Unhandled { get; } = [];

  public static StateMachineDefinition Definition() =>
    Machine.Named<GateState, RefusalLog>("gate-log")
      .Initial(GateState.Idle)
      .State(GateState.Idle)
        .On<GateGo>().GoTo(GateState.Busy).Done()
        .On<GatePoke>().When(static (refusalLog, _) => refusalLog.AllowPoke).Internal().Effect(static (refusalLog, _) => refusalLog.Entries.Add("poked")).Done()
        .Refuse<GateStop>("not running")
        .Refuse<GatePoke>("poke not allowed")
        .Done()
      .State(GateState.Busy)
        .On<GateStop>().GoTo(GateState.Idle).Done()
        .RefuseOthers(static (_, signal) => signal is GatePing ? "busy: ping" : "busy")
        .Done()
      .Build();

  partial void OnUnhandled(ISignal signal, GateState gateState) => Unhandled.Add($"{signal.GetType().Name} in {gateState}");
}

public enum RefusalNest
{
  Outer,
  InnerA,
  InnerB,
  Away,
}

public sealed record RnGo : ISignal;

public sealed record RnStop : ISignal;

public sealed record RnNext : ISignal;

public sealed record RnPing : ISignal;

public sealed record RnHold : ISignal;

public sealed partial class RefusalNestMachine
{
  public List<string> Unhandled { get; } = [];

  public static StateMachineDefinition Definition() =>
    Machine.Named<RefusalNest, RefusalLog>("refusal-nest")
      .Initial(RefusalNest.Outer)
      .State(RefusalNest.Outer, outerStateBuilder => outerStateBuilder
        .On<RnGo>().GoTo(RefusalNest.Away).Done()
        .On<RnStop>().GoTo(RefusalNest.Away).Done()
        .Initial(RefusalNest.InnerA)
        .State(RefusalNest.InnerA, stateBuilder => stateBuilder
          .On<RnNext>().GoTo(RefusalNest.InnerB).Done()
          .Defer<RnHold>())
        .State(RefusalNest.InnerB, stateBuilder => stateBuilder
          .Refuse<RnGo>("inner says no")
          .RefuseOthers(static (_, signal) => signal is RnPing ? "InnerB refuses ping" : "InnerB refuses")))
      .State(RefusalNest.Away, stateBuilder => stateBuilder
        .On<RnNext>().GoTo(RefusalNest.Outer).Done())
      .Build();

  partial void OnUnhandled(ISignal signal, RefusalNest refusalNest) => Unhandled.Add($"{signal.GetType().Name} in {refusalNest}");
}

public enum RefusalOrtho
{
  Both,
  A1,
  A2,
  B1,
}

public sealed record SplitGo : ISignal;

public sealed record SplitStop : ISignal;

public sealed record SplitPing : ISignal;

public sealed partial class RefusalOrthoMachine
{
#pragma warning disable SM010
  public static StateMachineDefinition Definition() =>
    Machine.Named<RefusalOrtho, RefusalLog>("refusal-ortho")
      .Initial(RefusalOrtho.Both)
      .State(RefusalOrtho.Both, bothStateBuilder => bothStateBuilder
        .Region("a", regionBuilder => regionBuilder
          .Initial(RefusalOrtho.A1)
          .State(RefusalOrtho.A1, stateBuilder => stateBuilder
            .On<SplitGo>().GoTo(RefusalOrtho.A2).Done())
          .State(RefusalOrtho.A2, stateBuilder => stateBuilder
            .Refuse<SplitGo>("a2 says no")))
        .Region("b", regionBuilder => regionBuilder
          .Initial(RefusalOrtho.B1)
          .State(RefusalOrtho.B1, stateBuilder => stateBuilder
            .Refuse<SplitStop>("b says stop is not legal")
            .RefuseOthers(static (_, _) => "b refuses others"))))
      .Build();
#pragma warning restore SM010
}

public enum LampState
{
  Off,
  Lit,
  Broken,
}

public sealed record LampSwitch : ISignal;

public sealed record LampBreak : ISignal;

public sealed record LampRepair : ISignal;

public sealed partial class LampMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<LampState, RefusalLog>("lamp")
      .Exhaustive()
      .Signals<LampSwitch, LampBreak, LampRepair>()
      .Initial(LampState.Off)
      .State(LampState.Off)
        .On<LampSwitch>().GoTo(LampState.Lit).Done()
        .On<LampBreak>().GoTo(LampState.Broken).Done()
        .Refuse<LampRepair>("nothing to repair")
        .Done()
      .State(LampState.Lit)
        .On<LampSwitch>().GoTo(LampState.Off).Done()
        .On<LampBreak>().GoTo(LampState.Broken).Done()
        .Refuse<LampRepair>("nothing to repair")
        .Done()
      .State(LampState.Broken)
        .On<LampRepair>().GoTo(LampState.Off).Done()
        .RefuseOthers(static (_, _) => "the lamp is broken")
        .Done()
      .Build();
}
