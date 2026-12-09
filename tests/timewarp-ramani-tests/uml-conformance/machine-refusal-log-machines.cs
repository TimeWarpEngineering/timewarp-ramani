#region Purpose
// Machines for the task 012 machine-wide RefuseOthers conformance tests (machine-refusal.cs): one
// hierarchical machine with a deferral, one flat exhaustive machine, and one orthogonal machine.
#endregion
#region Design
// BayMachine is hierarchical (composite Dock with Loading and Sealed, then Away) and declares one
// machine-wide RefuseOthers whose reason names the state it gets. Sealed has its own state-level
// RefuseOthers, so the precedence test reads which reason answers; Loading defers BayHold, so a deferral
// still wins over the machine-wide refusal. Its OnUnhandled is implemented on purpose, to prove the hook
// never runs, so SM031 (the warning that says so) is suppressed around it.
// KioskMachine is `.Exhaustive()` with a declared universe and no per-state refusal at all: it compiles
// only because the machine-wide RefuseOthers decides every pair (SM027 satisfied).
// SplitBayMachine is orthogonal; its machine-wide reason names the first active leaf.
//
// BayStranger:
// Named by no state of BayMachine: outside its signal universe.
//
// Implemented on purpose: the tests prove the machine-wide refusal never lets it run.
//
// NotHere:
// A method group form of the machine-wide reason factory.
//
// Left and Right only refuse: the test reads refusals, not progress.
#endregion

namespace RamaniExamples;

public enum Bay
{
  Dock,
  Loading,
  Sealed,
  Away,
}

public sealed record BayNext : ISignal;

public sealed record BayLeave : ISignal;

public sealed record BayPing : ISignal;

public sealed record BayHold : ISignal;

public sealed record BayStranger : ISignal;

public sealed partial class BayMachine
{
  public List<string> Unhandled { get; } = [];

  public static StateMachineDefinition Definition() =>
    Machine.Named<Bay, RefusalLog>("bay")
      .RefuseOthers(static (_, state, signal) => $"{signal.GetType().Name} is not legal in {state}")
      .Initial(Bay.Dock)
      .State(Bay.Dock, dock => dock
        .On<BayLeave>().GoTo(Bay.Away).Done()
        .Initial(Bay.Loading)
        .State(Bay.Loading, s => s
          .On<BayNext>().GoTo(Bay.Sealed).Done()
          .Defer<BayHold>())
        .State(Bay.Sealed, s => s
          .RefuseOthers(static (_, signal) => $"sealed refuses {signal.GetType().Name}")))
      .State(Bay.Away, s => s
        .On<BayNext>().GoTo(Bay.Dock).Done())
      .Build();

#pragma warning disable SM031
  partial void OnUnhandled(ISignal signal, Bay bay) => Unhandled.Add($"{signal.GetType().Name} in {bay}");
#pragma warning restore SM031
}

public enum Kiosk
{
  Idle,
  Serving,
}

public sealed record KioskStart : ISignal;

public sealed record KioskDone : ISignal;

public sealed record KioskPay : ISignal;

public sealed partial class KioskMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<Kiosk, RefusalLog>("kiosk")
      .Exhaustive()
      .Signals<KioskStart, KioskDone, KioskPay>()
      .RefuseOthers(KioskReasons.NotHere)
      .Initial(Kiosk.Idle)
      .State(Kiosk.Idle)
        .On<KioskStart>().GoTo(Kiosk.Serving).Done()
        .Done()
      .State(Kiosk.Serving)
        .On<KioskDone>().GoTo(Kiosk.Idle).Done()
        .Done()
      .Build();
}

public static class KioskReasons
{
  public static string NotHere(RefusalLog refusalLog, Kiosk kiosk, ISignal signal) => $"{signal.GetType().Name}: not while {kiosk}";
}

public enum SplitBay
{
  Both,
  Left,
  Right,
}

public sealed record SplitBayPing : ISignal;

public sealed record SplitBayStop : ISignal;

public sealed partial class SplitBayMachine
{
#pragma warning disable SM010
  public static StateMachineDefinition Definition() =>
    Machine.Named<SplitBay, RefusalLog>("split-bay")
      .RefuseOthers(static (_, state, _) => $"first leaf {state}")
      .Initial(SplitBay.Both)
      .State(SplitBay.Both, both => both
        .Region("left", left => left
          .Initial(SplitBay.Left)
          .State(SplitBay.Left, s => s
            .Refuse<SplitBayStop>("left says stop is not legal")))
        .Region("right", right => right
          .Initial(SplitBay.Right)
          .State(SplitBay.Right, s => s
            .Refuse<SplitBayStop>("right says stop is not legal"))))
      .Build();
#pragma warning restore SM010
}
