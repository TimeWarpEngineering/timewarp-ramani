#region Purpose
// Machines for the 060-009 submachine conformance tests (submachine.cs): InnerLogMachine, a submachine
// with an entry point into a nested state, two exit points and a final state; HostLogMachine, which
// holds it in a top-level submachine state (Hosting) and in a submachine state nested in a composite
// (Box/Nested).
#endregion
#region Design
// Every state logs its entry and exit, and every effect logs, so a test asserts the full order of a
// step (14.2.3.9.6). Hosting has only a guarded entry reference, so with UseDeep false it is entered by
// default entry. Hosting's own SubShared row competes with InA's internal SubShared row (the submachine
// sees the signal first); InB has no SubShared row, so there the signal falls through. Hosting binds
// "spare" only under UseDeep, so with UseDeep false leaving through it has no enabled binding.
// SubPing's effect raises SubGo through the context, the way a behavior sends a signal to the
// containing machine; Raise is set to HostLogMachine.Send.
#endregion

namespace RamaniExamples;

public enum InnerState
{
  InA,
  InB,
  InB1,
  InB2,
  InEnd,
}

public enum HostState
{
  Idle,
  Hosting,
  Other,
  Box,
  Nested,
  Finished,
}

public sealed record SubGo : ISignal;

public sealed record SubLeave : ISignal;

public sealed record SubShared : ISignal;

public sealed record SubStop : ISignal;

public sealed record SubFinish : ISignal;

public sealed record SubSpare : ISignal;

public sealed record SubPing : ISignal;

public sealed class SubCtx
{
  public bool UseDeep { get; set; }

  public Action<ISignal>? Raise { get; set; }

  public List<string> Log { get; } = [];
}

public sealed partial class InnerLogMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<InnerState, SubCtx>("inner-log")
      .EntryPoint("deep", to: InnerState.InB2)
      .ExitPoint("out")
      .ExitPoint("spare")
      .Initial(InnerState.InA)
      .State(InnerState.InA, s => s
        .Entry(static ctx => ctx.Log.Add("entry InA"))
        .Exit(static ctx => ctx.Log.Add("exit InA"))
        .On<SubGo>().GoTo(InnerState.InB).Done()
        .On<SubShared>().Internal().Effect(static (ctx, _) => ctx.Log.Add("inner SubShared")).Done()
        .On<SubLeave>().ExitVia("out").Effect(static (ctx, _) => ctx.Log.Add("effect to out")).Done()
        .On<SubFinish>().GoTo(InnerState.InEnd).Done()
        .On<SubSpare>().ExitVia("spare").Done()
        .On<SubPing>().Internal().Effect(static (ctx, _) => ctx.Raise!(new SubGo())).Done())
      .State(InnerState.InB, s => s
        .Initial(InnerState.InB1)
        .Entry(static ctx => ctx.Log.Add("entry InB"))
        .Exit(static ctx => ctx.Log.Add("exit InB"))
        .On<SubLeave>().ExitVia("out").Done()
        .State(InnerState.InB1, b => b
          .Entry(static ctx => ctx.Log.Add("entry InB1"))
          .Exit(static ctx => ctx.Log.Add("exit InB1")))
        .State(InnerState.InB2, b => b
          .Entry(static ctx => ctx.Log.Add("entry InB2"))
          .Exit(static ctx => ctx.Log.Add("exit InB2"))))
      .Final(InnerState.InEnd)
      .Build();
}

public sealed partial class HostLogMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<HostState, SubCtx>("host-log")
      .Initial(HostState.Idle)
      .State(HostState.Idle, s => s
        .On<SubGo>().GoTo(HostState.Hosting).Done()
        .On<SubStop>().GoTo(HostState.Box).Done())
      .Submachine<InnerLogMachine>(HostState.Hosting, sm => sm
        .Entry(static ctx => ctx.Log.Add("entry Hosting"))
        .Exit(static ctx => ctx.Log.Add("exit Hosting"))
        .ViaEntry("deep", when: static ctx => ctx.UseDeep)
        .ViaExit("out", x => x.GoTo(HostState.Other).Effect(static ctx => ctx.Log.Add("effect from out")))
        .ViaExit("spare", x => x.When(static ctx => ctx.UseDeep).GoTo(HostState.Idle))
        .On<SubShared>().GoTo(HostState.Other).Effect(static (ctx, _) => ctx.Log.Add("host SubShared")).Done()
        .On<SubStop>().GoTo(HostState.Other).Done()
        .OnCompletion().GoTo(HostState.Finished).Effect(static ctx => ctx.Log.Add("Hosting completed")).Done())
      .State(HostState.Other, s => s
        .Entry(static ctx => ctx.Log.Add("entry Other"))
        .On<SubGo>().GoTo(HostState.Hosting).Done()
        .On<SubStop>().GoTo(HostState.Box).Done())
      .State(HostState.Box, s => s
        .Initial(HostState.Nested)
        .Entry(static ctx => ctx.Log.Add("entry Box"))
        .Exit(static ctx => ctx.Log.Add("exit Box"))
        .On<SubStop>().GoTo(HostState.Other).Done()
        .Submachine<InnerLogMachine>(HostState.Nested, n => n
          .Entry(static ctx => ctx.Log.Add("entry Nested"))
          .Exit(static ctx => ctx.Log.Add("exit Nested"))
          .ViaExit("out", x => x.GoTo(HostState.Idle))
          .ViaExit("spare", x => x.GoTo(HostState.Idle))))
      .Final(HostState.Finished)
      .Build();
}
