#region Purpose
// Machines for the adapter's mapping tests: awkward names and text, and the UML rows the example
// machines do not reach (shallow history, local transition, junction). The same chains as 063-001's Odd and
// Nest Mermaid tests, so the ids can be compared with odd-names-machine.verified.mmd and
// nest-keyword-machine.verified.mmd.
#endregion
#region Design
// Partial classes with a static Definition(), like the 060 examples, so the generator (an analyzer in this
// project) accepts the chains. Draw each generated diagram from the same source.
//
// Wide:
// A machine-wide RefuseOthers beside a state-level one, so the drawing shows one machine-level
// note and one state line, never a line per state.
#endregion

namespace RamaniPeleTests.Machines;

public enum Odd { State, Note, end, Écoute, Run_start, Class, Done }

public sealed record Go(string Text) : ISignal;

public sealed record Stop : ISignal;

public sealed class OddCtx { public string Last { get; set; } = ""; public int N { get; set; } }

public sealed partial class OddMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<Odd, OddCtx>("odd \"name\" #1: {x}")
      .Initial(Odd.State)
      .State(Odd.State)
        .Entry(OddBehaviors.Remember)
        .On<Go>().When(OddBehaviors.HasText).GoTo(Odd.Note).Effect(OddBehaviors.Count).Done()
        .On<Go>().Else().GoToJunction("j \"q\" #: {}").Done()
        .Done()
      .State(Odd.Note).On<Stop>().GoTo(Odd.end).Done().Done()
      .State(Odd.end).On<Stop>().GoTo(Odd.Écoute).Done().Done()
      .State(Odd.Écoute).On<Stop>().GoTo(Odd.Done).Done().Done()
      .State(Odd.Run_start).On<Stop>().GoTo(Odd.Done).Done().Done()
      .State(Odd.Class).On<Stop>().Internal().Effect(static (oddCtx, _) => oddCtx.N--).Done().Done()
      .Junction("j \"q\" #: {}")
        .When(OddBehaviors.Many, Odd.Run_start)
        .Else(Odd.Class)
        .Done()
      .Final(Odd.Done)
      .Build();
}

public static class OddBehaviors
{
  public static void Remember(OddCtx oddCtx) => oddCtx.Last = "remembered";

  public static bool HasText(OddCtx oddCtx, Go go) => go.Text.Length > 0;

  public static void Count(OddCtx oddCtx, Go go) => oddCtx.N++;

  public static bool Many(OddCtx oddCtx, ISignal signal) => oddCtx.N > 1;
}

public enum Nest { Style, Leaf, Other, Away }

public sealed record Enter : ISignal;

public sealed record Back : ISignal;

public sealed class NestCtx { public int N { get; set; } }

public sealed partial class NestMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<Nest, NestCtx>("nest")
      .Initial(Nest.Style)
      .State(Nest.Style, stateBuilder => stateBuilder
        .Initial(Nest.Leaf)
        .History(HistoryKind.Shallow, @default: Nest.Leaf)
        .Entry(static nestCtx => nestCtx.N++)
        .Exit(static nestCtx => nestCtx.N--)
        .On<Enter>().GoToLocal(Nest.Other).Done()
        .On<Back>().GoTo(Nest.Away).Done()
        .State(Nest.Leaf, leafStateBuilder => leafStateBuilder
          .Entry(static nestCtx => nestCtx.N += 2)
          .On<Back>().Internal().Done())
        .State(Nest.Other, static _ => { }))
      .State(Nest.Away, stateBuilder => stateBuilder
        .On<Enter>().GoToHistory(Nest.Style).Done())
      .Build();
}

public enum Wide { Open, Shut }

public sealed record Flip : ISignal;

public sealed class WideCtx;

public sealed partial class WideMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<Wide, WideCtx>("wide")
      .RefuseOthers(static (_, stateWide, _) => $"not in {stateWide}")
      .Initial(Wide.Open)
      .State(Wide.Open, stateBuilder => stateBuilder
        .On<Flip>().GoTo(Wide.Shut).Done())
      .State(Wide.Shut, stateBuilder => stateBuilder
        .On<Flip>().GoTo(Wide.Open).Done()
        .RefuseOthers(static (_, _) => "shut"))
      .Build();
}

public sealed partial class MarkupMachine
{
  public static StateMachineDefinition Definition() =>
    Machine.Named<Wide, OddCtx>("markup")
      .Initial(Wide.Open)
      .State(Wide.Open)
        .Entry(static oddCtx => oddCtx.Last = "<b>x</b> & *y* _d_")
        .Exit(static oddCtx => oddCtx.Last = "$$z$$ fa:fa-car \n ﬂ")
        .On<Flip>().GoTo(Wide.Shut).Done()
        .Done()
      .Final(Wide.Shut)
      .Build();
}
