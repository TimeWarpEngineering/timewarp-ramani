#region Purpose
// The 060-007 journal example: the human-merge gate's deferral and invariant, as a compact machine
// journaled through MachineJournal, so the deferred queue and a handled violation go through a
// journal row and back.
#endregion
#region Design
// Working defers GateMerge (the early `ganda pr merge`); GateReached parks in Awaiting, whose
// invariant WorktreeExists sends a violation to Refused; GateMerge then completes Awaiting into Merged
// (final) through a completion transition. GateMerge carries the merge request number so the payload
// contract has something to round-trip. The full example, with every trace, is
// tests/timewarp-ramani-tests/examples/human-merge-machine.cs.
#endregion

namespace RamaniJournalExamples;

public enum JournalGate
{
  Working,
  Awaiting,
  Merging,
  Merged,
  Refused,
}

public sealed record GateMerge(int Request) : ISignal;

public sealed record GateReached : ISignal;

public sealed class JournalGateContext
{
  public bool WorktreeExists { get; set; } = true;

  public List<string> Log { get; } = [];
}

public sealed partial class JournalGateMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<JournalGate, JournalGateContext>("gate")
      .Initial(JournalGate.Working)
      .State(JournalGate.Working, stateBuilder => stateBuilder
        .Defer<GateMerge>()
        .On<GateReached>().GoTo(JournalGate.Awaiting).Done())
      .State(JournalGate.Awaiting, stateBuilder => stateBuilder
        .Invariant(static journalGateContext => journalGateContext.WorktreeExists, "WorktreeExists")
        .OnViolation().GoTo(JournalGate.Refused).Done()
        .On<GateMerge>().GoTo(JournalGate.Merging).Effect(static (journalGateContext, gateMerge) => journalGateContext.Log.Add($"merge {gateMerge.Request}")).Done())
      .State(JournalGate.Merging, stateBuilder => stateBuilder
        .Entry(static journalGateContext => journalGateContext.Log.Add("entry Merging"))
        .OnCompletion().GoTo(JournalGate.Merged).Done())
      .State(JournalGate.Refused, stateBuilder => stateBuilder
        .Entry(static journalGateContext => journalGateContext.Log.Add("entry Refused"))
        .On<GateReached>().GoTo(JournalGate.Awaiting).Done())
      .Final(JournalGate.Merged)
      .Build();
}

[JsonSerializable(typeof(GateMerge))]
[JsonSerializable(typeof(GateReached))]
public sealed partial class JournalGateJsonContext : JsonSerializerContext
{
}
