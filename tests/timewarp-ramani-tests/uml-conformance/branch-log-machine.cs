#region Purpose
// A small machine with guards, internal transitions, a choice and a junction that logs every
// behavior and guard, for the UML 2.5.1 clause 14.2 branching conformance tests
// (uml-conformance/branching.cs).
#endregion
#region Design
// BranchLog.Level starts at 1. Leaving Home sets it to 2 only through a transition effect, so a
// guard that reads Level tells whether it was evaluated before the effect (junction: static) or
// after it (choice: dynamic). Both pseudostates have the same branches: [Level == 2] -> Left,
// else -> Right. Gate's guard reads the context; Pick's guard reads the signal. Overlap has two
// guards that can both hold, which the generator cannot see, so the run-time check fires.
// Guards log through BranchLog.Saw only to show when they run; a guard with side effects is
// otherwise outside the UML rules, and the log is test instrumentation.
#endregion

namespace RamaniExamples;

public enum Branch
{
  Home,
  Left,
  Right,
}

public sealed record Gate : ISignal;

public sealed record Pick(bool Left) : ISignal;

public sealed record Tick : ISignal;

public sealed record ViaChoice : ISignal;

public sealed record ViaJunction : ISignal;

public sealed record Overlap : ISignal;

public sealed record Reset : ISignal;

public sealed class BranchLog
{
  public int Level { get; set; } = 1;

  public bool GateOpen { get; set; }

  public List<string> Entries { get; } = [];

  public bool Saw(string what)
  {
    Entries.Add(what);
    return true;
  }
}

public sealed partial class BranchLogMachine
{
  public List<string> Unhandled { get; } = [];

  public static StateMachineDefinition Definition() =>
    Machine.Named<Branch, BranchLog>("branch-log")
      .Initial(Branch.Home)
      .State(Branch.Home)
        .Entry(static log => log.Entries.Add("enter Home"))
        .Exit(static log => log.Entries.Add("exit Home"))
        .On<Gate>().When(static (log, _) => log.Saw("guard Gate") && log.GateOpen).GoTo(Branch.Left).Done()
        .On<Pick>().When(static (_, pick) => pick.Left).GoTo(Branch.Left).Done()
        .On<Pick>().Else().GoTo(Branch.Right).Done()
        .On<Tick>().Internal().Effect(static (log, _) => log.Entries.Add("effect Tick")).Done()
        .On<ViaChoice>().GoToChoice("dynamic").Effect(static (log, _) => { log.Entries.Add("effect ViaChoice"); log.Level = 2; }).Done()
        .On<ViaJunction>().GoToJunction("static").Effect(static (log, _) => { log.Entries.Add("effect ViaJunction"); log.Level = 2; }).Done()
        .On<Overlap>().When(static (log, _) => log.Level > 0).GoTo(Branch.Left).Done()
        .On<Overlap>().When(static (log, _) => log.Level >= 1).GoTo(Branch.Right).Done()
        .Done()
      .State(Branch.Left)
        .Entry(static log => log.Entries.Add("enter Left"))
        .On<Reset>().GoTo(Branch.Home).Effect(static (log, _) => log.Level = 1).Done()
        .Done()
      .State(Branch.Right)
        .Entry(static log => log.Entries.Add("enter Right"))
        .On<Reset>().GoTo(Branch.Home).Effect(static (log, _) => log.Level = 1).Done()
        .Done()
      .Choice("dynamic")
        .When(static (log, _) => log.Saw($"choice guard sees Level {log.Level}") && log.Level == 2, Branch.Left)
        .Else(Branch.Right)
        .Done()
      .Junction("static")
        .When(static (log, _) => log.Saw($"junction guard sees Level {log.Level}") && log.Level == 2, Branch.Left)
        .Else(Branch.Right)
        .Done()
      .Build();

  partial void OnUnhandled(ISignal signal, Branch branch) => Unhandled.Add($"{signal.GetType().Name} in {branch}");
}
