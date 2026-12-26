#region Purpose
// Small logging machines with orthogonal states for the UML 2.5.1 clause 14.2 conformance tests of
// 060-010 (uml-conformance/orthogonal-state.cs).
#endregion
#region Design
// OrthoLogMachine (every state logs "enter X" / "exit X"; effects log "effect ..."):
//   Idle -> Busy (OrthoGo, default entry) and -> B2 (OrthoGoB2, explicit entry of one region)
//   Busy (orthogonal; OrthoLeave -> Idle; OrthoTick internal; OrthoReset local -> A1; completion -> Out)
//     region "a": A1 (OrthoStep -> A2; OrthoLeave -> Out; OrthoClash -> Out), A2 (OrthoFinish -> ADone), ADone (final)
//     region "b": B1 (OrthoStep -> B2; OrthoTick -> B2; OrthoClash -> B2), B2 (OrthoFinish -> BDone), BDone (final)
//   Out (OrthoBack -> Busy)
// A1's OrthoLeave conflicts with Busy's (priority test); A1's and B1's OrthoClash conflict with unrelated
// sources (fail-fast test); Busy's internal OrthoTick does not conflict with B1's OrthoTick.
// OrthoPumpMachine (deferral and invariants over the whole configuration):
//   Run (orthogonal)
//     region "side" (first, so a refused entry here precedes the gate's entry): Other2 (initial; invariant
//       Healthy, violation -> Fixed; OrthoPoke -> Other1), Other1 (OrthoJob internal "side took job";
//       OrthoPoke -> Other2), Fixed (OrthoPoke -> Other1)
//     region "gate": Waiting (initial; defers OrthoJob; OrthoOpen -> Ready), Ready (OrthoJob internal
//       "gate took job")
// OrthoNestMachine (local transition into a nested composite of one region; review M1 of 060-010):
//   Top (orthogonal; OrthoDeep local -> N2)
//     region "left": L1 (initial), LNest (composite: N1 initial, N2 composite: M1 initial)
//     region "right": R1 (initial; OrthoStep -> R2), R2
// Signal names carry the Ortho prefix: the example machines share the RamaniExamples namespace.
#endregion

namespace RamaniExamples;

public enum Ortho
{
  Idle,
  Busy,
  A1,
  A2,
  ADone,
  B1,
  B2,
  BDone,
  Out,
}

public sealed record OrthoGo : ISignal;

public sealed record OrthoGoB2 : ISignal;

public sealed record OrthoStep : ISignal;

public sealed record OrthoFinish : ISignal;

public sealed record OrthoLeave : ISignal;

public sealed record OrthoTick : ISignal;

public sealed record OrthoClash : ISignal;

public sealed record OrthoBack : ISignal;

public sealed record OrthoReset : ISignal;

public sealed class OrthoLog
{
  public bool FailEntry { get; init; }

  public List<string> Entries { get; } = [];
}

public sealed partial class OrthoLogMachine
{
  public List<string> Unhandled { get; } = [];

  public static StateMachineDefinition Definition() =>
    Machine.Named<Ortho, OrthoLog>("ortho-log")
      .Initial(Ortho.Idle)
      .State(Ortho.Idle, stateBuilder => stateBuilder
        .Entry(static orthoLog => orthoLog.Entries.Add("enter Idle"))
        .Exit(static orthoLog => orthoLog.Entries.Add("exit Idle"))
        .On<OrthoGo>().GoTo(Ortho.Busy).Done()
        .On<OrthoGoB2>().GoTo(Ortho.B2).Done())
      .State(Ortho.Busy, busyStateBuilder => busyStateBuilder
        .Entry(static orthoLog => orthoLog.Entries.Add("enter Busy"))
        .Exit(static orthoLog => orthoLog.Entries.Add("exit Busy"))
        .On<OrthoLeave>().GoTo(Ortho.Idle).Effect(static (orthoLog, _) => orthoLog.Entries.Add("effect Busy leave")).Done()
        .On<OrthoTick>().Internal().Effect(static (orthoLog, _) => orthoLog.Entries.Add("effect Busy tick")).Done()
        .On<OrthoReset>().GoToLocal(Ortho.A1).Effect(static (orthoLog, _) => orthoLog.Entries.Add("effect Busy reset")).Done()
        .OnCompletion().GoTo(Ortho.Out).Effect(static orthoLog => orthoLog.Entries.Add("effect Busy completed")).Done()
        .Region("a", regionBuilder => regionBuilder
          .Initial(Ortho.A1)
          .State(Ortho.A1, stateBuilder => stateBuilder
            .Entry(static orthoLog => orthoLog.Entries.Add("enter A1"))
            .Exit(static orthoLog => orthoLog.Entries.Add("exit A1"))
            .On<Fail>().GoTo(Ortho.A2).Done()
            .On<OrthoStep>().GoTo(Ortho.A2).Effect(static (orthoLog, _) => orthoLog.Entries.Add("effect A1 step")).Done()
            .On<OrthoLeave>().GoTo(Ortho.Out).Effect(static (orthoLog, _) => orthoLog.Entries.Add("effect A1 leave")).Done()
            .On<OrthoClash>().GoTo(Ortho.Out).Done())
          .State(Ortho.A2, stateBuilder => stateBuilder
            .Entry(static orthoLog => orthoLog.Entries.Add("enter A2"))
            .Exit(static orthoLog => orthoLog.Entries.Add("exit A2"))
            .On<OrthoFinish>().GoTo(Ortho.ADone).Done())
          .Final(Ortho.ADone))
        .Region("b", regionBuilder => regionBuilder
          .Initial(Ortho.B1)
          .State(Ortho.B1, stateBuilder => stateBuilder
            .Entry(static orthoLog => orthoLog.Entries.Add("enter B1"))
            .Exit(static orthoLog => orthoLog.Entries.Add("exit B1"))
            .On<Fail>().GoTo(Ortho.B2).Effect(static (_, _) => throw new InvalidOperationException("second region")).Done()
            .On<OrthoStep>().GoTo(Ortho.B2).Effect(static (orthoLog, _) => orthoLog.Entries.Add("effect B1 step")).Done()
            .On<OrthoTick>().GoTo(Ortho.B2).Effect(static (orthoLog, _) => orthoLog.Entries.Add("effect B1 tick")).Done()
            .On<OrthoClash>().GoTo(Ortho.B2).Done())
          .State(Ortho.B2, stateBuilder => stateBuilder
            .Entry(static orthoLog => orthoLog.Entries.Add("enter B2"))
            .Exit(static orthoLog => orthoLog.Entries.Add("exit B2"))
            .On<OrthoFinish>().GoTo(Ortho.BDone).Done())
          .Final(Ortho.BDone)))
      .State(Ortho.Out, stateBuilder => stateBuilder
        .Entry(static orthoLog => orthoLog.Entries.Add("enter Out"))
        .Exit(static orthoLog => orthoLog.Entries.Add("exit Out"))
        .On<OrthoBack>().GoTo(Ortho.Busy).Done())
      .Build();

  partial void OnUnhandled(ISignal signal, IReadOnlyList<Ortho> leaves) =>
    Unhandled.Add($"{signal.GetType().Name} in {string.Join("/", leaves)}");
}

public enum OrthoPump
{
  Run,
  Other2,
  Other1,
  Fixed,
  Waiting,
  Ready,
}

public sealed record OrthoJob(int Number) : ISignal;

public sealed record OrthoPoke : ISignal;

public sealed record OrthoOpen : ISignal;

public sealed class OrthoPumpLog
{
  public bool Healthy { get; set; } = true;

  public List<string> Entries { get; } = [];
}

public sealed partial class OrthoPumpMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<OrthoPump, OrthoPumpLog>("ortho-pump")
      .Initial(OrthoPump.Run)
      .State(OrthoPump.Run, runStateBuilder => runStateBuilder
        .Region("side", sideRegionBuilder => sideRegionBuilder
          .Initial(OrthoPump.Other2)
          .State(OrthoPump.Other2, stateBuilder => stateBuilder
            .Entry(static orthoPumpLog => orthoPumpLog.Entries.Add("enter Other2"))
            .Invariant(static orthoPumpLog => orthoPumpLog.Healthy, "Healthy")
            .OnViolation().GoTo(OrthoPump.Fixed).Effect(static (orthoPumpLog, invariantViolated) => orthoPumpLog.Entries.Add($"violated {invariantViolated.State}.{invariantViolated.Invariant}")).Done()
            .On<OrthoPoke>().GoTo(OrthoPump.Other1).Done())
          .State(OrthoPump.Other1, stateBuilder => stateBuilder
            .On<OrthoJob>().Internal().Effect(static (orthoPumpLog, orthoJob) => orthoPumpLog.Entries.Add($"side took job {orthoJob.Number}")).Done()
            .On<OrthoPoke>().GoTo(OrthoPump.Other2).Done())
          .State(OrthoPump.Fixed, stateBuilder => stateBuilder
            .Entry(static orthoPumpLog => orthoPumpLog.Entries.Add("enter Fixed"))
            .On<OrthoPoke>().GoTo(OrthoPump.Other1).Done()))
        .Region("gate", gateRegionBuilder => gateRegionBuilder
          .Initial(OrthoPump.Waiting)
          .State(OrthoPump.Waiting, stateBuilder => stateBuilder
            .Entry(static orthoPumpLog => orthoPumpLog.Entries.Add("enter Waiting"))
            .Defer<OrthoJob>()
            .On<OrthoOpen>().GoTo(OrthoPump.Ready).Done())
          .State(OrthoPump.Ready, stateBuilder => stateBuilder
            .On<OrthoJob>().Internal().Effect(static (orthoPumpLog, orthoJob) => orthoPumpLog.Entries.Add($"gate took job {orthoJob.Number}")).Done())))
      .Build();
}

public enum OrthoNest
{
  Top,
  L1,
  LNest,
  N1,
  N2,
  M1,
  R1,
  R2,
}

public sealed record OrthoDeep : ISignal;

public sealed partial class OrthoNestMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<OrthoNest, OrthoLog>("ortho-nest")
      .Initial(OrthoNest.Top)
      .State(OrthoNest.Top, topStateBuilder => topStateBuilder
        .Entry(static orthoLog => orthoLog.Entries.Add("enter Top"))
        .Exit(static orthoLog => orthoLog.Entries.Add("exit Top"))
        .On<OrthoDeep>().GoToLocal(OrthoNest.N2).Effect(static (orthoLog, _) => orthoLog.Entries.Add("effect Top deep")).Done()
        .Region("left", leftRegionBuilder => leftRegionBuilder
          .Initial(OrthoNest.L1)
          .State(OrthoNest.L1, stateBuilder => stateBuilder
            .Entry(static orthoLog => orthoLog.Entries.Add("enter L1"))
            .Exit(static orthoLog => orthoLog.Entries.Add("exit L1")))
          .State(OrthoNest.LNest, stateBuilder => stateBuilder
            .Initial(OrthoNest.N1)
            .Entry(static orthoLog => orthoLog.Entries.Add("enter LNest"))
            .Exit(static orthoLog => orthoLog.Entries.Add("exit LNest"))
            .State(OrthoNest.N1, n1StateBuilder => n1StateBuilder
              .Entry(static orthoLog => orthoLog.Entries.Add("enter N1"))
              .Exit(static orthoLog => orthoLog.Entries.Add("exit N1")))
            .State(OrthoNest.N2, n2StateBuilder => n2StateBuilder
              .Initial(OrthoNest.M1)
              .Entry(static orthoLog => orthoLog.Entries.Add("enter N2"))
              .Exit(static orthoLog => orthoLog.Entries.Add("exit N2"))
              .State(OrthoNest.M1, m1StateBuilder => m1StateBuilder
                .Entry(static orthoLog => orthoLog.Entries.Add("enter M1"))
                .Exit(static orthoLog => orthoLog.Entries.Add("exit M1"))))))
        .Region("right", rightRegionBuilder => rightRegionBuilder
          .Initial(OrthoNest.R1)
          .State(OrthoNest.R1, stateBuilder => stateBuilder
            .Entry(static orthoLog =>
            {
              orthoLog.Entries.Add("enter R1");
              if (orthoLog.FailEntry)
              {
                throw new InvalidOperationException("entry failed");
              }
            })
            .Exit(static orthoLog => orthoLog.Entries.Add("exit R1"))
            .On<OrthoStep>().GoTo(OrthoNest.R2).Done())
          .State(OrthoNest.R2, stateBuilder => stateBuilder
            .Entry(static orthoLog => orthoLog.Entries.Add("enter R2"))
            .Exit(static orthoLog => orthoLog.Entries.Add("exit R2")))))
      .Build();
}
