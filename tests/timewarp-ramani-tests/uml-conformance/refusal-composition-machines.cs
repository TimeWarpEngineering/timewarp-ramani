#region Purpose
// Machines for the task 008 review round 1 tests (refusal-composition.cs): refusals combined with
// deferral (hierarchical and orthogonal, M1 and M2) and a refusal inside a submachine (M3).
#endregion
#region Design
// RefusalDeferMachine: Outer defers RdHold and its substate Inner refuses it (inner/outer pair, M2);
// Inner defers RdBase and refuses RdDerived, a subtype (derived/base pair, M2). RdBase fills the
// deferred queue. RefusalOrthoDeferMachine is an orthogonal machine with both `.Defer<T>()` and
// `.Refuse<T>()`: before the M1 fix its generated WouldDefer did not compile. RsInnerMachine refuses
// RsKnock and RsTap; RsHostMachine holds it in the submachine state Hosting, which has its own RsKnock
// transition and no RsTap row (M3). SM028 is off for the test project (tests/Directory.Build.props).
#endregion

namespace RamaniExamples;

public enum RefusalDefer
{
  Outer,
  Inner,
  Away,
}

public sealed record RdGo : ISignal;

public sealed record RdHold : ISignal;

public record RdBase(int Id) : ISignal;

public sealed record RdDerived(int Id) : RdBase(Id);

public sealed partial class RefusalDeferMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<RefusalDefer, RefusalLog>("refusal-defer")
      .Initial(RefusalDefer.Outer)
      .State(RefusalDefer.Outer, outerStateBuilder => outerStateBuilder
        .On<RdGo>().GoTo(RefusalDefer.Away).Done()
        .Defer<RdHold>()
        .Initial(RefusalDefer.Inner)
        .State(RefusalDefer.Inner, stateBuilder => stateBuilder
          .Refuse<RdHold>("inner refuses hold")
          .Defer<RdBase>()
          .Refuse<RdDerived>("derived refused")))
      .State(RefusalDefer.Away, stateBuilder => stateBuilder
        .On<RdGo>().GoTo(RefusalDefer.Outer).Done())
      .Build();
}

public enum RefusalOrthoDefer
{
  Both,
  A1,
  A2,
  B1,
}

public sealed record OdGo : ISignal;

public sealed record OdHold(int Id) : ISignal;

public sealed record OdStop : ISignal;

public sealed partial class RefusalOrthoDeferMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<RefusalOrthoDefer, RefusalLog>("refusal-ortho-defer")
      .Initial(RefusalOrthoDefer.Both)
      .State(RefusalOrthoDefer.Both, bothStateBuilder => bothStateBuilder
        .Region("a", regionBuilder => regionBuilder
          .Initial(RefusalOrthoDefer.A1)
          .State(RefusalOrthoDefer.A1, stateBuilder => stateBuilder
            .On<OdGo>().GoTo(RefusalOrthoDefer.A2).Done()
            .Defer<OdHold>())
          .State(RefusalOrthoDefer.A2, stateBuilder => stateBuilder
            .On<OdGo>().GoTo(RefusalOrthoDefer.A1).Done()))
        .Region("b", regionBuilder => regionBuilder
          .Initial(RefusalOrthoDefer.B1)
          .State(RefusalOrthoDefer.B1, stateBuilder => stateBuilder
            .On<OdGo>().Internal().Done()
            .Refuse<OdStop>("b says stop is not legal"))))
      .Build();
}

public enum RsInner
{
  Ready,
  Done,
}

public enum RsHost
{
  Idle,
  Hosting,
  Other,
}

public sealed record RsEnter : ISignal;

public sealed record RsKnock : ISignal;

public sealed record RsTap : ISignal;

public sealed record RsPing : ISignal;

public sealed partial class RsInnerMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<RsInner, RefusalLog>("rs-inner")
      .Initial(RsInner.Ready)
      .State(RsInner.Ready)
        .On<RsEnter>().GoTo(RsInner.Done).Done()
        .Refuse<RsKnock>("inner refuses knock")
        .Refuse<RsTap>("inner refuses tap")
        .Done()
      .State(RsInner.Done)
        .On<RsEnter>().GoTo(RsInner.Ready).Done()
        .Done()
      .Build();
}

public sealed partial class RsHostMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<RsHost, RefusalLog>("rs-host")
      .Initial(RsHost.Idle)
      .State(RsHost.Idle, stateBuilder => stateBuilder
        .On<RsEnter>().GoTo(RsHost.Hosting).Done())
      .Submachine<RsInnerMachine>(RsHost.Hosting, stateBuilder => stateBuilder
        .On<RsKnock>().GoTo(RsHost.Other).Effect(static (refusalLog, _) => refusalLog.Entries.Add("host took knock")).Done())
      .State(RsHost.Other, stateBuilder => stateBuilder
        .On<RsEnter>().GoTo(RsHost.Hosting).Done())
      .Build();
}
