#region Purpose
// A small hierarchical machine that logs every entry, exit and effect, for the UML 2.5.1 clause 14.2
// conformance tests of composite states and history (uml-conformance/composite-state.cs,
// uml-conformance/history.cs). 060-006.
#endregion
#region Design
// Shape (every state logs "enter X" / "exit X"; transitions with an effect log "effect ..."):
//   Outer (composite, shallow history, default B)
//     A (composite): A1, A2, final ADone
//     B
//     final OuterDone
//   Out
//   Deep (composite, deep history, no default: SM008 suppressed, the point of two tests)
//     D1 (composite): D1a, D1b, final D1Done
//     D2
// Outer handles NestLeave and NestPing itself while A1 also handles NestPing (priority test);
// NestReset is an external transition from Outer into its own substate A2, NestJump the local one;
// NestTick is internal to Outer; NestSelf is Outer's external self-transition.
//
// Deep has no default history transition on purpose (history.cs).
#endregion

namespace RamaniExamples;

public enum Nest
{
  Outer,
  A,
  A1,
  A2,
  ADone,
  B,
  OuterDone,
  Out,
  Deep,
  D1,
  D1a,
  D1b,
  D1Done,
  D2,
}

public sealed record NestLeave : ISignal;

public sealed record NestPing : ISignal;

public sealed record NestReset : ISignal;

public sealed record NestJump : ISignal;

public sealed record NestTick : ISignal;

public sealed record NestSelf : ISignal;

public sealed record NestNext : ISignal;

public sealed record NestOver : ISignal;

public sealed record NestBack : ISignal;

public sealed record NestBackDeep : ISignal;

public sealed record NestEnterA2 : ISignal;

public sealed record NestGoDeep : ISignal;

public sealed class NestLog
{
  public bool FailEntry { get; init; }

  public List<string> Entries { get; } = [];
}

public sealed partial class NestLogMachine
{
#pragma warning disable SM008
  public static StateMachineDefinition Definition() =>
    Machine.Named<Nest, NestLog>("nest-log")
      .Initial(Nest.Outer)
      .State(Nest.Outer, stateBuilder => stateBuilder
        .Initial(Nest.A)
        .History(HistoryKind.Shallow, @default: Nest.B)
        .Entry(static nestLog => nestLog.Entries.Add("enter Outer"))
        .Exit(static nestLog => nestLog.Entries.Add("exit Outer"))
        .On<Fail>().GoTo(Nest.Out).Effect(static (_, _) => throw new InvalidOperationException("after history")).Done()
        .On<NestLeave>().GoTo(Nest.Out).Effect(static (nestLog, _) => nestLog.Entries.Add("effect Outer->Out")).Done()
        .On<NestPing>().GoTo(Nest.Out).Effect(static (nestLog, _) => nestLog.Entries.Add("effect Outer ping")).Done()
        .On<NestReset>().GoTo(Nest.A2).Effect(static (nestLog, _) => nestLog.Entries.Add("effect reset")).Done()
        .On<NestJump>().GoToLocal(Nest.A2).Effect(static (nestLog, _) => nestLog.Entries.Add("effect jump")).Done()
        .On<NestTick>().Internal().Effect(static (nestLog, _) => nestLog.Entries.Add("effect tick")).Done()
        .On<NestSelf>().GoTo(Nest.Outer).Done()
        .State(Nest.A, aStateBuilder => aStateBuilder
          .Initial(Nest.A1)
          .Entry(static nestLog => nestLog.Entries.Add("enter A"))
          .Exit(static nestLog => nestLog.Entries.Add("exit A"))
          .State(Nest.A1, a1StateBuilder => a1StateBuilder
            .Entry(static nestLog =>
            {
              nestLog.Entries.Add("enter A1");
              if (nestLog.FailEntry)
              {
                throw new InvalidOperationException("entry failed");
              }
            })
            .Exit(static nestLog => nestLog.Entries.Add("exit A1"))
            .On<NestPing>().GoTo(Nest.A2).Effect(static (nestLog, _) => nestLog.Entries.Add("effect A1 ping")).Done()
            .On<NestNext>().GoTo(Nest.A2).Done())
          .State(Nest.A2, a2StateBuilder => a2StateBuilder
            .Entry(static nestLog => nestLog.Entries.Add("enter A2"))
            .Exit(static nestLog => nestLog.Entries.Add("exit A2"))
            .On<NestNext>().GoTo(Nest.ADone).Done()
            .On<NestOver>().GoTo(Nest.B).Effect(static (nestLog, _) => nestLog.Entries.Add("effect A2->B")).Done())
          .Final(Nest.ADone))
        .State(Nest.B, bStateBuilder => bStateBuilder
          .Entry(static nestLog => nestLog.Entries.Add("enter B"))
          .Exit(static nestLog => nestLog.Entries.Add("exit B"))
          .On<NestNext>().GoTo(Nest.OuterDone).Done())
        .Final(Nest.OuterDone))
      .State(Nest.Out, stateBuilder => stateBuilder
        .Entry(static nestLog => nestLog.Entries.Add("enter Out"))
        .Exit(static nestLog => nestLog.Entries.Add("exit Out"))
        .On<NestBack>().GoToHistory(Nest.Outer).Done()
        .On<NestBackDeep>().GoToHistory(Nest.Deep).Done()
        .On<NestEnterA2>().GoTo(Nest.A2).Done()
        .On<NestGoDeep>().GoTo(Nest.Deep).Done())
      .State(Nest.Deep, stateBuilder => stateBuilder
        .Initial(Nest.D1)
        .History(HistoryKind.Deep)
        .Entry(static nestLog => nestLog.Entries.Add("enter Deep"))
        .Exit(static nestLog => nestLog.Entries.Add("exit Deep"))
        .On<NestLeave>().GoTo(Nest.Out).Done()
        .State(Nest.D1, d1StateBuilder => d1StateBuilder
          .Initial(Nest.D1a)
          .Entry(static nestLog => nestLog.Entries.Add("enter D1"))
          .Exit(static nestLog => nestLog.Entries.Add("exit D1"))
          .State(Nest.D1a, d1aStateBuilder => d1aStateBuilder
            .Entry(static nestLog => nestLog.Entries.Add("enter D1a"))
            .Exit(static nestLog => nestLog.Entries.Add("exit D1a"))
            .On<NestNext>().GoTo(Nest.D1b).Done())
          .State(Nest.D1b, d1bStateBuilder => d1bStateBuilder
            .Entry(static nestLog => nestLog.Entries.Add("enter D1b"))
            .Exit(static nestLog => nestLog.Entries.Add("exit D1b"))
            .On<NestNext>().GoTo(Nest.D1Done).Done()
            .On<NestOver>().GoTo(Nest.D2).Done())
          .Final(Nest.D1Done))
        .State(Nest.D2, d2StateBuilder => d2StateBuilder
          .Entry(static nestLog => nestLog.Entries.Add("enter D2"))
          .Exit(static nestLog => nestLog.Entries.Add("exit D2"))))
      .Build();
#pragma warning restore SM008
}
