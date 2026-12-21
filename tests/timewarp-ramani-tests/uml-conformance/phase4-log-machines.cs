#region Purpose
// Small logging machines for the UML 2.5.1 clause 14.2 conformance tests of 060-007: deferral
// (uml-conformance/deferral.cs), completion transitions (completion.cs) and state invariants
// (state-invariant.cs).
#endregion
#region Design
// DeferLogMachine:
//   Idle, Busy (both defer DeferJob; Busy also takes it with a guarded internal transition, the
//   override option) -> Group (composite, defers DeferJob): Inner, Inner2, Taker (takes DeferJob; its
//   entry raises DeferJob(99) through the context, to check that released signals come first)
//   -> Ready (takes DeferJob) -> Outer (composite with a DeferHold transition): Waiting (defers
//   DeferHold) -> Done (final). OnUnhandled logs, then throws when ThrowOnUnhandled (review M9).
// CompletionLogMachine:
//   Start -> Auto (simple; entry raises CompletionPing; completion -> Guarded) -> Guarded (guarded
//   completion; handles CompletionPing) -> Box (composite: BoxA, final BoxDone; completion -> After)
//   -> After -> Stop (final).
// CompletionLoopMachine: LoopA and LoopB complete into each other, a cycle with no stable configuration.
// InvariantLogMachine:
//   Idle -> Guarded (composite; invariants Allowed then Second; violation: Allowed -> Refused, else
//   -> Hold): Inner (invariant Healthy, no handler; InvariantPoke breaks it from an effect)
//   Idle -> Bare (invariant BareAllowed, no handler).
// GuardedDeferMachine (review M3, M4, M6, M9): Wait (initial; defers GuardedJob; invariant WaitOk with no
//   handler) -> Work (takes GuardedJob; the effect throws when ThrowOnJob) -> Hold (defers GuardedJob; invariant HoldOk, violation -> Shut).
// EntryBreakMachine (review M5): Box (composite; invariant BoxOk, violation -> Out): First -> Second
//   (entry breaks BoxOk; completion -> Third) -> Third. Out goes back to Box.
// Signal names carry the machine's prefix: the example machines share the RamaniExamples namespace.
#endregion

namespace RamaniExamples;

public enum DeferState
{
  Idle,
  Busy,
  Group,
  Inner,
  Inner2,
  Taker,
  Ready,
  Outer,
  Waiting,
  Done,
}

public sealed record DeferJob(int Number) : ISignal;

public sealed record DeferNext : ISignal;

public sealed record DeferHold : ISignal;

public sealed class DeferCtx
{
  public bool AllowTake { get; set; }

  public bool ThrowOnUnhandled { get; set; }

  public Action<ISignal>? Raise { get; set; }

  public List<string> Log { get; } = [];
}

public sealed partial class DeferLogMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<DeferState, DeferCtx>("defer-log")
      .Initial(DeferState.Idle)
      .State(DeferState.Idle, stateBuilder => stateBuilder
        .Defer<DeferJob>()
        .On<DeferNext>().GoTo(DeferState.Busy).Done())
      .State(DeferState.Busy, stateBuilder => stateBuilder
        .Defer<DeferJob>()
        .On<DeferJob>().When(static (deferCtx, _) => deferCtx.AllowTake).Internal().Effect(static (deferCtx, deferJob) => deferCtx.Log.Add($"override {deferJob.Number}")).Done()
        .On<DeferNext>().GoTo(DeferState.Group).Done())
      .State(DeferState.Group, stateBuilder => stateBuilder
        .Defer<DeferJob>()
        .Initial(DeferState.Inner)
        .State(DeferState.Inner, innerStateBuilder => innerStateBuilder.On<DeferNext>().GoTo(DeferState.Inner2).Done())
        .State(DeferState.Inner2, inner2StateBuilder => inner2StateBuilder.On<DeferNext>().GoTo(DeferState.Taker).Done())
        .State(DeferState.Taker, takerStateBuilder => takerStateBuilder
          .Entry(static deferCtx => deferCtx.Raise?.Invoke(new DeferJob(99)))
          .On<DeferJob>().Internal().Effect(static (deferCtx, deferJob) => deferCtx.Log.Add($"taker {deferJob.Number}")).Done()
          .On<DeferNext>().GoTo(DeferState.Ready).Done()))
      .State(DeferState.Ready, stateBuilder => stateBuilder
        .On<DeferJob>().Internal().Effect(static (deferCtx, deferJob) => deferCtx.Log.Add($"ready {deferJob.Number}")).Done()
        .On<DeferNext>().GoTo(DeferState.Outer).Done())
      .State(DeferState.Outer, stateBuilder => stateBuilder
        .Initial(DeferState.Waiting)
        .On<DeferHold>().GoTo(DeferState.Done).Effect(static (deferCtx, _) => deferCtx.Log.Add("outer took hold")).Done()
        .State(DeferState.Waiting, waitingStateBuilder => waitingStateBuilder
          .Defer<DeferHold>()
          .On<DeferNext>().GoTo(DeferState.Done).Done()))
      .Final(DeferState.Done)
      .Build();

  partial void OnUnhandled(ISignal signal, DeferState deferState)
  {
    MachineContext.Log.Add($"discarded {signal.GetType().Name} in {deferState}");
    if (MachineContext.ThrowOnUnhandled)
    {
      throw new InvalidOperationException("unhandled hook failed");
    }
  }
}

public enum CompletionState
{
  Start,
  Auto,
  Guarded,
  Box,
  BoxA,
  BoxDone,
  After,
  Stop,
}

public sealed record CompletionGo : ISignal;

public sealed record CompletionPing : ISignal;

public sealed class CompletionCtx
{
  public bool AllowGuarded { get; set; }

  public Action<ISignal>? Raise { get; set; }

  public List<string> Log { get; } = [];
}

public sealed partial class CompletionLogMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<CompletionState, CompletionCtx>("completion-log")
      .Initial(CompletionState.Start)
      .State(CompletionState.Start, stateBuilder => stateBuilder.On<CompletionGo>().GoTo(CompletionState.Auto).Done())
      .State(CompletionState.Auto, stateBuilder => stateBuilder
        .Entry(static completionCtx =>
        {
          completionCtx.Log.Add("entry Auto");
          completionCtx.Raise?.Invoke(new CompletionPing());
        })
        .Exit(static completionCtx => completionCtx.Log.Add("exit Auto"))
        .OnCompletion().GoTo(CompletionState.Guarded).Effect(static completionCtx => completionCtx.Log.Add("completion Auto")).Done())
      .State(CompletionState.Guarded, stateBuilder => stateBuilder
        .Entry(static completionCtx => completionCtx.Log.Add("entry Guarded"))
        .OnCompletion().When(static completionCtx => completionCtx.AllowGuarded).GoTo(CompletionState.Box).Effect(static completionCtx => completionCtx.Log.Add("completion Guarded")).Done()
        .On<CompletionPing>().Internal().Effect(static (completionCtx, _) => completionCtx.Log.Add("ping in Guarded")).Done()
        .On<CompletionGo>().GoTo(CompletionState.Box).Done())
      .State(CompletionState.Box, stateBuilder => stateBuilder
        .Initial(CompletionState.BoxA)
        .Entry(static completionCtx => completionCtx.Log.Add("entry Box"))
        .Exit(static completionCtx => completionCtx.Log.Add("exit Box"))
        .OnCompletion().GoTo(CompletionState.After).Effect(static completionCtx => completionCtx.Log.Add("completion Box")).Done()
        .State(CompletionState.BoxA, boxAStateBuilder => boxAStateBuilder
          .Entry(static completionCtx => completionCtx.Log.Add("entry BoxA"))
          .On<CompletionGo>().GoTo(CompletionState.BoxDone).Done())
        .Final(CompletionState.BoxDone))
      .State(CompletionState.After, stateBuilder => stateBuilder
        .Entry(static completionCtx => completionCtx.Log.Add("entry After"))
        .On<CompletionGo>().GoTo(CompletionState.Stop).Done())
      .Final(CompletionState.Stop)
      .Build();

  partial void OnUnhandled(ISignal signal, CompletionState completionState) => MachineContext.Log.Add($"discarded {signal.GetType().Name} in {completionState}");
}

public enum LoopState
{
  LoopA,
  LoopB,
}

public sealed partial class CompletionLoopMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<LoopState, CompletionCtx>("completion-loop")
      .Initial(LoopState.LoopA)
      .State(LoopState.LoopA, stateBuilder => stateBuilder.OnCompletion().GoTo(LoopState.LoopB).Done())
      .State(LoopState.LoopB, stateBuilder => stateBuilder.OnCompletion().GoTo(LoopState.LoopA).Done())
      .Build();
}

public enum InvariantState
{
  Idle,
  Guarded,
  Inner,
  Refused,
  Hold,
  Bare,
}

public sealed record InvariantGo : ISignal;

public sealed record InvariantPoke : ISignal;

public sealed record InvariantBreak : ISignal;

public sealed class InvariantCtx
{
  public bool Allowed { get; set; } = true;

  public bool Second { get; set; } = true;

  public bool Healthy { get; set; } = true;

  public int Pokes { get; set; }

  public List<string> Log { get; } = [];
}

public sealed partial class InvariantLogMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<InvariantState, InvariantCtx>("invariant-log")
      .Initial(InvariantState.Idle)
      .State(InvariantState.Idle, stateBuilder => stateBuilder
        .On<InvariantGo>().GoTo(InvariantState.Guarded).Done()
        .On<InvariantBreak>().GoTo(InvariantState.Bare).Done())
      .State(InvariantState.Guarded, stateBuilder => stateBuilder
        .Invariant(static invariantCtx => invariantCtx.Allowed, "Allowed")
        .Invariant(static invariantCtx => invariantCtx.Second, "Second")
        .Entry(static invariantCtx => invariantCtx.Log.Add("entry Guarded"))
        .Exit(static invariantCtx => invariantCtx.Log.Add("exit Guarded"))
        .OnViolation().When(static (_, invariantViolated) => invariantViolated.Invariant == "Allowed").GoTo(InvariantState.Refused)
          .Effect(static (invariantCtx, invariantViolated) => invariantCtx.Log.Add($"handled {invariantViolated.State}.{invariantViolated.Invariant}")).Done()
        .OnViolation().Else().GoTo(InvariantState.Hold)
          .Effect(static (invariantCtx, invariantViolated) => invariantCtx.Log.Add($"held {invariantViolated.State}.{invariantViolated.Invariant}")).Done()
        .Initial(InvariantState.Inner)
        .State(InvariantState.Inner, innerStateBuilder => innerStateBuilder
          .Invariant(static invariantCtx => invariantCtx.Healthy, "Healthy")
          .Entry(static invariantCtx => invariantCtx.Log.Add("entry Inner"))
          .Exit(static invariantCtx => invariantCtx.Log.Add("exit Inner"))
          .On<InvariantPoke>().Internal().Effect(static (invariantCtx, _) =>
          {
            invariantCtx.Pokes++;
            invariantCtx.Healthy = false;
          }).Done()))
      .State(InvariantState.Refused, stateBuilder => stateBuilder
        .Entry(static invariantCtx => invariantCtx.Log.Add("entry Refused"))
        .On<InvariantGo>().GoTo(InvariantState.Guarded).Done())
      .State(InvariantState.Hold, stateBuilder => stateBuilder
        .Entry(static invariantCtx => invariantCtx.Log.Add("entry Hold"))
        .On<InvariantGo>().GoTo(InvariantState.Guarded).Done())
      .State(InvariantState.Bare, stateBuilder => stateBuilder
        .Invariant(static invariantCtx => invariantCtx.Allowed, "BareAllowed")
        .Entry(static invariantCtx => invariantCtx.Log.Add("entry Bare"))
        .On<InvariantGo>().GoTo(InvariantState.Idle).Done())
      .Build();

  partial void OnUnhandled(ISignal signal, InvariantState invariantState) => MachineContext.Log.Add($"discarded {signal.GetType().Name} in {invariantState}");
}

public enum GuardedDeferState
{
  Wait,
  Work,
  Hold,
  Shut,
}

public sealed record GuardedJob(int Number) : ISignal;

public sealed record GuardedNext : ISignal;

public sealed class GuardedDeferCtx
{
  public bool WaitOk { get; set; } = true;

  public bool HoldOk { get; set; } = true;

  public bool ThrowOnJob { get; set; }

  public List<string> Log { get; } = [];

  public void TakeJob(GuardedJob guardedJob)
  {
    Log.Add($"job {guardedJob.Number}");
    if (ThrowOnJob)
    {
      throw new InvalidOperationException($"job {guardedJob.Number} failed");
    }
  }
}

public sealed partial class GuardedDeferMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<GuardedDeferState, GuardedDeferCtx>("guarded-defer")
      .Initial(GuardedDeferState.Wait)
      .State(GuardedDeferState.Wait, stateBuilder => stateBuilder
        .Invariant(static guardedDeferCtx => guardedDeferCtx.WaitOk, "WaitOk")
        .Defer<GuardedJob>()
        .On<GuardedNext>().GoTo(GuardedDeferState.Work).Done())
      .State(GuardedDeferState.Work, stateBuilder => stateBuilder
        .On<GuardedJob>().Internal().Effect(static (guardedDeferCtx, guardedJob) => guardedDeferCtx.TakeJob(guardedJob)).Done()
        .On<GuardedNext>().GoTo(GuardedDeferState.Hold).Done())
      .State(GuardedDeferState.Hold, stateBuilder => stateBuilder
        .Invariant(static guardedDeferCtx => guardedDeferCtx.HoldOk, "HoldOk")
        .Defer<GuardedJob>()
        .OnViolation().GoTo(GuardedDeferState.Shut).Effect(static (guardedDeferCtx, invariantViolated) => guardedDeferCtx.Log.Add($"handled {invariantViolated.State}.{invariantViolated.Invariant}")).Done()
        .On<GuardedNext>().GoTo(GuardedDeferState.Work).Done())
      .State(GuardedDeferState.Shut, stateBuilder => stateBuilder
        .On<GuardedJob>().Internal().Effect(static (guardedDeferCtx, guardedJob) => guardedDeferCtx.Log.Add($"shut job {guardedJob.Number}")).Done()
        .On<GuardedNext>().GoTo(GuardedDeferState.Work).Done())
      .Build();
}

public enum EntryBreakState
{
  Box,
  First,
  Second,
  Third,
  Out,
}

public sealed record EntryBreakGo : ISignal;

public sealed class EntryBreakCtx
{
  public bool BoxOk { get; set; } = true;

  public List<string> Log { get; } = [];
}

public sealed partial class EntryBreakMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<EntryBreakState, EntryBreakCtx>("entry-break")
      .Initial(EntryBreakState.Box)
      .State(EntryBreakState.Box, stateBuilder => stateBuilder
        .Invariant(static entryBreakCtx => entryBreakCtx.BoxOk, "BoxOk")
        .OnViolation().GoTo(EntryBreakState.Out).Effect(static (entryBreakCtx, invariantViolated) => entryBreakCtx.Log.Add($"handled {invariantViolated.State}.{invariantViolated.Invariant}")).Done()
        .Initial(EntryBreakState.First)
        .State(EntryBreakState.First, firstStateBuilder => firstStateBuilder.On<EntryBreakGo>().GoTo(EntryBreakState.Second).Done())
        .State(EntryBreakState.Second, secondStateBuilder => secondStateBuilder
          .Entry(static entryBreakCtx =>
          {
            entryBreakCtx.Log.Add("entry Second");
            entryBreakCtx.BoxOk = false;
          })
          .OnCompletion().GoTo(EntryBreakState.Third).Effect(static entryBreakCtx => entryBreakCtx.Log.Add("completion Second")).Done())
        .State(EntryBreakState.Third, thirdStateBuilder => thirdStateBuilder
          .Entry(static entryBreakCtx => entryBreakCtx.Log.Add("entry Third"))
          .On<EntryBreakGo>().GoTo(EntryBreakState.First).Done()))
      .State(EntryBreakState.Out, stateBuilder => stateBuilder
        .Entry(static entryBreakCtx => entryBreakCtx.Log.Add("entry Out"))
        .On<EntryBreakGo>().GoTo(EntryBreakState.Box).Done())
      .Build();
}
