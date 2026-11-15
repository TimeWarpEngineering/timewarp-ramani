#region Purpose
// Task 027 review round 1: machines for the TraceCoverage cases the example machines do not reach.
#endregion
#region Design
// GuardFallMachine (M1): Inner's only GfGo row is a `.When` guard with no Else; Outer, its container,
// takes GfGo unguarded. Both rows reach Away, so a step Inner + GfGo -> Away cannot tell which ran.
// SplitRefusalMachine (M2): region a's A1 (depth 1) and region b's B1 (depth 2, inside BWrap) both
// refuse SrPing. The runtime answers with region a's refusal (configuration order), not the deeper one.
// The SrTurn rows only keep A1 and B1 from being dead ends (SM010); no test sends SrTurn.
#endregion

namespace RamaniExamples;

public enum GuardFall
{
  Outer,
  Inner,
  Away,
}

public sealed record GfGo : ISignal;

public sealed record GfBack : ISignal;

public sealed class GuardFallContext
{
  public bool InnerAllowed { get; set; }
}

public sealed partial class GuardFallMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<GuardFall, GuardFallContext>("guard-fall")
      .Initial(GuardFall.Outer)
      .State(GuardFall.Outer, outer => outer
        .On<GfGo>().GoTo(GuardFall.Away).Done()
        .Initial(GuardFall.Inner)
        .State(GuardFall.Inner, s => s
          .On<GfGo>().When(static (context, _) => context.InnerAllowed).GoTo(GuardFall.Away).Done()))
      .State(GuardFall.Away, s => s
        .On<GfBack>().GoTo(GuardFall.Outer).Done())
      .Build();
}

public enum SplitRefusal
{
  Split,
  A1,
  BWrap,
  B1,
}

public sealed record SrPing : ISignal;

public sealed record SrTurn : ISignal;

public sealed partial class SplitRefusalMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<SplitRefusal, GuardFallContext>("split-refusal")
      .Initial(SplitRefusal.Split)
      .State(SplitRefusal.Split, split => split
        .Region("a", a => a
          .Initial(SplitRefusal.A1)
          .State(SplitRefusal.A1, s => s
            .On<SrTurn>().GoTo(SplitRefusal.A1).Done()
            .Refuse<SrPing>("a refuses ping")))
        .Region("b", b => b
          .Initial(SplitRefusal.BWrap)
          .State(SplitRefusal.BWrap, wrap => wrap
            .Initial(SplitRefusal.B1)
            .State(SplitRefusal.B1, s => s
              .On<SrTurn>().When(static (context, _) => context.InnerAllowed).GoTo(SplitRefusal.B1).Done()
              .Refuse<SrPing>("b refuses ping")))))
      .Build();
}
