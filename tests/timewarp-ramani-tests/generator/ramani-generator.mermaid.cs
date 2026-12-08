#region Purpose
// Generator tests for the emitted Mermaid constant: committed snapshots of the example machines'
// diagrams, and the id and text escaping rules on machines with awkward names and guard text.
#endregion
#region Design
// Snapshots follow ramani-generator.emit.cs (Verify's file convention, no Verify adapter for Jaribu): the
// diagram is compared with generator/snapshots/<name>.verified.mmd; on a mismatch the test writes
// <name>.received.mmd beside it (git-ignored by *.received.*) and fails. To accept, review the diff and copy
// received over verified. `.mmd`, so GitHub renders the committed snapshot as a diagram.
// The example diagrams are read from the compiled examples (TaskPhaseMachine.Mermaid, ...), the constant the
// generated code really holds, so the verbatim literal round trip is covered too. One snapshot per phase
// feature: flat (task-phase), choice and internal transitions (task-transition), composite and deep history
// (review-loop), deferral, invariants and completion (worktree-gc), doActivity and faults (oracle-run), entry
// and exit points (task-work), submachine state (stacked-task-set), orthogonal regions (task-stores).
// Escaping tests run the in-process driver and read the constant from the updated compilation; Odd and
// Nest below are also parsed by Mermaid in ramani-generator.mermaid-parse.cs.
//
// OddSource:
// Mermaid keywords, a Unicode name and Mermaid's `_start` id suffix as state names; quotes, `#`, `:`,
// braces and the other escaped characters in the machine name, a junction name, guards and behaviors.
//
// NestSource:
// A composite named with a Mermaid keyword, shallow history, a local transition and compartment lines on
// a composite (a note) and on a simple state.
//
// ExampleConstant_Should_MatchTheDriverRun:
// The generated constant equals what the driver's compilation holds, so the snapshot covers the generator.
#endregion

namespace RamaniGeneratorTests;

[TestTag("Generator")]
public class Mermaid_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Mermaid_Given_>();

  private const string SnapshotDirectory = "tests/timewarp-ramani-tests/generator/snapshots";

  internal const string OddSource = """
    using TimeWarp.Ramani;

    namespace Demo;

    public enum Odd { State, Note, end, Écoute, Run_start, Class, Done }
    public sealed record Go(string Text) : ISignal;
    public sealed record Stop : ISignal;
    public sealed class Ctx { public string Last { get; set; } = ""; public int N { get; set; } }

    public sealed partial class OddMachine
    {
      public static StateMachineDefinition Definition() =>
        Machine.Named<Odd, Ctx>("odd \"name\" #1: {x}")
          .Initial(Odd.State)
          .State(Odd.State)
            .Entry(static ctx => ctx.Last = "a: b; {c} <d> & e % f # g ` \\ h")
            .On<Go>().When(static (_, go) => go.Text is { Length: > 0 } && go.Text != "x:y").GoTo(Odd.Note)
              .Effect(static (ctx, go) =>
              {
                ctx.Last = $"{go.Text}";
                ctx.N++;
              }).Done()
            .On<Go>().Else().GoToJunction("j \"q\" #: {}").Done()
            .Done()
          .State(Odd.Note).On<Stop>().GoTo(Odd.end).Done().Done()
          .State(Odd.end).On<Stop>().GoTo(Odd.Écoute).Done().Done()
          .State(Odd.Écoute).On<Stop>().GoTo(Odd.Done).Done().Done()
          .State(Odd.Run_start).On<Stop>().GoTo(Odd.Done).Done().Done()
          .State(Odd.Class).On<Stop>().Internal().Effect(static (ctx, _) => ctx.N--).Done().Done()
          .Junction("j \"q\" #: {}")
            .When(static (ctx, _) => ctx.N > 1, Odd.Run_start)
            .Else(Odd.Class)
            .Done()
          .Final(Odd.Done)
          .Build();
    }
    """;

  internal const string NestSource = """
    using TimeWarp.Ramani;

    namespace Demo;

    public enum Nest { Style, Leaf, Other, Away }
    public sealed record Go : ISignal;
    public sealed record Back : ISignal;
    public sealed class Ctx { public int N { get; set; } }

    public sealed partial class NestMachine
    {
      public static StateMachineDefinition Definition() =>
        Machine.Named<Nest, Ctx>("nest")
          .Initial(Nest.Style)
          .State(Nest.Style, s => s
            .Initial(Nest.Leaf)
            .History(HistoryKind.Shallow, @default: Nest.Leaf)
            .Entry(static ctx => ctx.N++)
            .Exit(static ctx => ctx.N--)
            .On<Go>().GoToLocal(Nest.Other).Done()
            .On<Back>().GoTo(Nest.Away).Done()
            .State(Nest.Leaf, l => l
              .Entry(static ctx => ctx.N += 2)
              .On<Back>().Internal().Done())
            .State(Nest.Other, static _ => { }))
          .State(Nest.Away, a => a
            .On<Go>().GoToHistory(Nest.Style).Done())
          .Build();
    }
    """;

  public static async Task TaskPhaseExample_Should_MatchVerifiedMermaid() =>
    await MatchSnapshot(RamaniExamples.TaskPhaseMachine.Mermaid, "task-phase-machine");

  public static async Task TaskTransitionExample_Should_MatchVerifiedMermaid() =>
    await MatchSnapshot(RamaniExamples.TaskTransitionMachine.Mermaid, "task-transition-machine");

  public static async Task ReviewLoopExample_Should_MatchVerifiedMermaid() =>
    await MatchSnapshot(RamaniExamples.ReviewLoopMachine.Mermaid, "review-loop-machine");

  public static async Task WorktreeGcExample_Should_MatchVerifiedMermaid() =>
    await MatchSnapshot(RamaniExamples.WorktreeGcMachine.Mermaid, "worktree-gc-machine");

  public static async Task HumanMergeExample_Should_MatchVerifiedMermaid() =>
    await MatchSnapshot(RamaniExamples.HumanMergeMachine.Mermaid, "human-merge-machine");

  public static async Task OracleRunExample_Should_MatchVerifiedMermaid() =>
    await MatchSnapshot(RamaniExamples.OracleRunMachine.Mermaid, "oracle-run-machine");

  public static async Task TaskWorkExample_Should_MatchVerifiedMermaid() =>
    await MatchSnapshot(RamaniExamples.TaskWorkMachine.Mermaid, "task-work-submachine");

  public static async Task StackedTaskSetExample_Should_MatchVerifiedMermaid() =>
    await MatchSnapshot(RamaniExamples.StackedTaskSetMachine.Mermaid, "stacked-task-set-machine");

  public static async Task TaskStoresExample_Should_MatchVerifiedMermaid() =>
    await MatchSnapshot(RamaniExamples.TaskStores.TaskStoresMachine.Mermaid, "task-stores-machine");

  public static async Task ClaimExample_Should_MatchVerifiedMermaid() =>
    await MatchSnapshot(RamaniExamples.Claims.ClaimMachine.Mermaid, "claim-machine");

  public static async Task ExampleConstant_Should_MatchTheDriverRun()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.RunExample();
    ramaniGeneratorRun.Constant("RamaniExamples.TaskPhaseMachine", "Mermaid").ShouldBe(RamaniExamples.TaskPhaseMachine.Mermaid);
    await Task.CompletedTask;
  }

  public static async Task OddNames_Should_MatchVerifiedMermaid() =>
    await MatchSnapshot(OddMermaid(), "odd-names-machine");

  public static async Task NestedKeyword_Should_MatchVerifiedMermaid() =>
    await MatchSnapshot(NestMermaid(), "nest-keyword-machine");

  public static async Task KeywordAndUnicodeNames_Should_GetFreshIdsAndKeepTheirLabels()
  {
    string mermaid = OddMermaid();
    mermaid.ShouldContain("state \"State\" as State_2\n");
    mermaid.ShouldContain("state \"Note\" as Note_2\n");
    mermaid.ShouldContain("state \"end\" as end_2\n");
    mermaid.ShouldContain("state \"Écoute\" as _coute\n");
    mermaid.ShouldContain("state \"Run_start\" as Run_start_2\n");
    mermaid.ShouldContain("state \"Class\" as Class_2\n");
    mermaid.ShouldContain("[*] --> State_2\n");
    await Task.CompletedTask;
  }

  public static async Task SpecialText_Should_BeEntityEscaped()
  {
    string mermaid = OddMermaid();
    mermaid.ShouldContain("title: \"odd \\\"name\\\" #1: {x}\"\n");
    mermaid.ShouldContain("State_2 : entry / ctx.Last = \"a#58; b#59; #123;c#125; #lt;d#gt; #amp; e #37; f #35; g #96; #92;#92; h\"\n");
    mermaid.ShouldContain("State_2 --> Note_2 : Go [go.Text is #123; Length#58; #gt; 0 #125; #amp;#amp; go.Text != \"x#58;y\"] / #123; ctx.Last = $\"#123;go.Text#125;\"#59; ctx.N++#59; #125;\n");
    mermaid.ShouldContain("state \"j #quot;q#quot; #35;#58; #123;#125;\" as JQ\n");
    mermaid.ShouldContain("State_2 --> JQ : Go [else]\n");
    mermaid.ShouldContain("Class_2 : Stop / ctx.N--\n");
    await Task.CompletedTask;
  }

  public static async Task CompositeCompartment_Should_BeANoteAndHistoryAVertex()
  {
    string mermaid = NestMermaid();
    mermaid.ShouldContain("state \"Style\" as Style_2 {\n");
    mermaid.ShouldContain("state \"H\" as Style_H\n");
    mermaid.ShouldContain("note right of Style_2\n");
    mermaid.ShouldContain("Away --> Style_H : Go\n");
    mermaid.ShouldContain("Style_H --> Leaf\n");
    mermaid.ShouldContain("Style_2 --> Other : «local» Go\n");
    mermaid.ShouldContain("Leaf : Back\n");
    await Task.CompletedTask;
  }

  internal static string OddMermaid() => Generate(OddSource, "Demo.OddMachine");

  internal static string NestMermaid() => Generate(NestSource, "Demo.NestMachine");

  private static string Generate(string source, string metadataName)
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(source);
    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    return ramaniGeneratorRun.Constant(metadataName, "Mermaid");
  }

  private static async Task MatchSnapshot(string mermaid, string snapshotName)
  {
    string directory = Path.Combine(RamaniGeneratorDriver.FindRepoRoot(), SnapshotDirectory);
    string verifiedPath = Path.Combine(directory, $"{snapshotName}.verified.mmd");
    string receivedPath = Path.Combine(directory, $"{snapshotName}.received.mmd");
    string received = mermaid.Replace("\r\n", "\n", StringComparison.Ordinal);
    string verified = File.Exists(verifiedPath)
      ? File.ReadAllText(verifiedPath).Replace("\r\n", "\n", StringComparison.Ordinal)
      : string.Empty;

    if (received != verified)
    {
      Directory.CreateDirectory(directory);
      await File.WriteAllTextAsync(receivedPath, received);
    }
    else if (File.Exists(receivedPath))
    {
      File.Delete(receivedPath);
    }

    received.ShouldBe(verified, $"Emitted Mermaid differs from the snapshot. Review {receivedPath} and copy it over {verifiedPath} to accept.");
  }
}
