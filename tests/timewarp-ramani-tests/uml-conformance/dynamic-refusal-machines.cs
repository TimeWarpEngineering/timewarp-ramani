#region Purpose
// Machines for the task 034 tests (dynamic-refusal.cs): `.Refuse<T>(Func<TContext, string>)` in a flat,
// a hierarchical (with a deferral), an orthogonal, an exhaustive and a submachine machine, and the
// composites SignalsEffectiveIn walks.
#endregion
#region Design
// DynGateMachine is flat: a dynamic refusal behind a guarded row (fallback), a method-group factory, and
// a constant base-type refusal beside a dynamic subtype refusal (most specific wins, declared base first
// so the emitter's rank order matters). DynNestMachine nests Outer > Mid > InnerA/InnerB: Mid and Outer
// both handle DnShared (SignalsEffectiveIn drops the duplicate), InnerB's dynamic refusal shadows Outer's
// DnGo row, and InnerB refuses the DnHold that Outer defers (refusal of the substate before the
// container's deferral). DynOrthoMachine covers the orthogonal Plan and an orthogonal SignalsEffectiveIn.
// DynLampMachine compiles only because dynamic refusals decide every pair. DynInnerMachine runs as a
// submachine of DynHostMachine. SM028 is off for the test project.
#endregion

namespace RamaniExamples;

public sealed class DynamicRefusalLog
{
  public string TaskId { get; set; } = "034";

  public bool AllowPoke { get; set; }

  public List<string> Entries { get; } = [];
}

public enum DynGate
{
  Idle,
  Busy,
}

public sealed record DgGo : ISignal;

public sealed record DgStop : ISignal;

public sealed record DgPoke : ISignal;

public record DgBase(int Id) : ISignal;

public sealed record DgDerived(int Id) : DgBase(Id);

public sealed partial class DynGateMachine
{
  public List<string> Unhandled { get; } = [];

  public static StateMachineDefinition Definition() =>
    Machine.Named<DynGate, DynamicRefusalLog>("dyn-gate")
      .Initial(DynGate.Idle)
      .State(DynGate.Idle)
        .On<DgGo>().GoTo(DynGate.Busy).Done()
        .On<DgPoke>().When(static (log, _) => log.AllowPoke).Internal().Effect(static (log, _) => log.Entries.Add("poked")).Done()
        .Refuse<DgStop>(static log => $"task {log.TaskId} is not running")
        .Refuse<DgPoke>(PokeReason)
        .Refuse<DgBase>("base refused")
        .Refuse<DgDerived>(static log => $"derived refused for {log.TaskId}")
        .Done()
      .State(DynGate.Busy)
        .On<DgStop>().GoTo(DynGate.Idle).Done()
        .Done()
      .Build();

  private static string PokeReason(DynamicRefusalLog dynamicRefusalLog) => $"poke not allowed for {dynamicRefusalLog.TaskId}";

  partial void OnUnhandled(ISignal signal, DynGate dynGate) => Unhandled.Add($"{signal.GetType().Name} in {dynGate}");
}

public enum DynNest
{
  Outer,
  Mid,
  InnerA,
  InnerB,
  Away,
}

public sealed record DnGo : ISignal;

public sealed record DnNext : ISignal;

public sealed record DnShared : ISignal;

public sealed record DnHold : ISignal;

public sealed partial class DynNestMachine
{
  public List<string> Unhandled { get; } = [];

  public static StateMachineDefinition Definition() =>
    Machine.Named<DynNest, DynamicRefusalLog>("dyn-nest")
      .Initial(DynNest.Outer)
      .State(DynNest.Outer, outer => outer
        .On<DnGo>().GoTo(DynNest.Away).Done()
        .On<DnShared>().Internal().Effect(static (log, _) => log.Entries.Add("outer shared")).Done()
        .Defer<DnHold>()
        .Initial(DynNest.Mid)
        .State(DynNest.Mid, mid => mid
          .On<DnShared>().Internal().Effect(static (log, _) => log.Entries.Add("mid shared")).Done()
          .Initial(DynNest.InnerA)
          .State(DynNest.InnerA, s => s
            .On<DnNext>().GoTo(DynNest.InnerB).Done())
          .State(DynNest.InnerB, s => s
            .Refuse<DnGo>(static log => $"task {log.TaskId}: inner says no")
            .Refuse<DnHold>(static log => $"task {log.TaskId}: inner refuses hold"))))
      .State(DynNest.Away, s => s
        .On<DnNext>().GoTo(DynNest.Outer).Done())
      .Build();

  partial void OnUnhandled(ISignal signal, DynNest dynNest) => Unhandled.Add($"{signal.GetType().Name} in {dynNest}");
}

public enum DynOrtho
{
  Both,
  A1,
  A2,
  B1,
  Away,
}

public sealed record DyoGo : ISignal;

public sealed record DyoStop : ISignal;

public sealed record DyoLeave : ISignal;

public sealed record DyoReset : ISignal;

public sealed partial class DynOrthoMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<DynOrtho, DynamicRefusalLog>("dyn-ortho")
      .Initial(DynOrtho.Both)
      .State(DynOrtho.Both, both => both
        .On<DyoLeave>().GoTo(DynOrtho.Away).Done()
        .Region("a", a => a
          .Initial(DynOrtho.A1)
          .State(DynOrtho.A1, s => s
            .On<DyoGo>().GoTo(DynOrtho.A2).Done())
          .State(DynOrtho.A2, s => s
            .On<DyoReset>().GoTo(DynOrtho.A1).Done()
            .Refuse<DyoGo>(static log => $"a2 says no to {log.TaskId}")))
        .Region("b", b => b
          .Initial(DynOrtho.B1)
          .State(DynOrtho.B1, s => s
            .On<DyoReset>().GoTo(DynOrtho.B1).Done()
            .Refuse<DyoStop>(static log => $"b says stop is not legal for {log.TaskId}"))))
      .State(DynOrtho.Away, s => s
        .On<DyoLeave>().GoTo(DynOrtho.Both).Done())
      .Build();
}

public enum DynLamp
{
  Off,
  Lit,
}

public sealed record DlSwitch : ISignal;

public sealed record DlRepair : ISignal;

public sealed partial class DynLampMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<DynLamp, DynamicRefusalLog>("dyn-lamp")
      .Exhaustive()
      .Signals<DlSwitch, DlRepair>()
      .Initial(DynLamp.Off)
      .State(DynLamp.Off)
        .On<DlSwitch>().GoTo(DynLamp.Lit).Done()
        .Refuse<DlRepair>(static log => $"nothing to repair on {log.TaskId}")
        .Done()
      .State(DynLamp.Lit)
        .On<DlSwitch>().GoTo(DynLamp.Off).Done()
        .Refuse<DlRepair>(static log => $"lamp {log.TaskId} is lit")
        .Done()
      .Build();
}

public enum DynInner
{
  Ready,
  Done,
}

public enum DynHost
{
  Idle,
  Hosting,
  Other,
}

public sealed record DsEnter : ISignal;

public sealed record DsKnock : ISignal;

public sealed partial class DynInnerMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<DynInner, DynamicRefusalLog>("dyn-inner")
      .Initial(DynInner.Ready)
      .State(DynInner.Ready)
        .On<DsEnter>().GoTo(DynInner.Done).Done()
        .Refuse<DsKnock>(static log => $"inner refuses knock for {log.TaskId}")
        .Done()
      .State(DynInner.Done)
        .On<DsEnter>().GoTo(DynInner.Ready).Done()
        .Done()
      .Build();
}

public sealed partial class DynHostMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<DynHost, DynamicRefusalLog>("dyn-host")
      .Initial(DynHost.Idle)
      .State(DynHost.Idle, s => s
        .On<DsEnter>().GoTo(DynHost.Hosting).Done())
      .Submachine<DynInnerMachine>(DynHost.Hosting, sm => sm
        .On<DsKnock>().GoTo(DynHost.Other).Effect(static (log, _) => log.Entries.Add("host took knock")).Done())
      .State(DynHost.Other, s => s
        .On<DsEnter>().GoTo(DynHost.Hosting).Done())
      .Build();
}
