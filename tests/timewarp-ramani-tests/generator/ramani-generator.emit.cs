#region Purpose
// Generator tests for emitted machine code: the committed snapshot of the example's dispatch,
// no-reflection, behavior forms, containers, and chains the generator must ignore.
#endregion
#region Design
// Snapshots (task-phase-machine from then, task-transition-machine from then, review-loop-machine
// from then, worktree-gc-machine from then, oracle-run-machine from then, task-work-submachine and
// stacked-task-set-machine from then, task-stores-machine from then): the task asks for Verify snapshot tests. Verify needs a test-framework adapter and there
// is none for Jaribu, so this follows Verify's file convention with the repo's own committed-file
// pattern (routine-ir-mermaid.emit.cs compares committed routine .mmd text): the emitted source is compared with
// generator/snapshots/task-phase-machine.verified.txt; on a mismatch the test writes
// task-phase-machine.received.txt beside it (git-ignored) and fails. To accept a change, review the
// diff and copy received over verified. `.txt`, not `.cs`, so the snapshot is not compiled.
//
// TaskTransitionExample_Should_MatchVerifiedSnapshot:
// Pins the emitted guard groups (Fire methods), internal and refusal rows, and the choice.
//
// ReviewLoopExample_Should_MatchVerifiedSnapshot:
// Pins the parent table, the precomputed exit and entry paths, and the history slot.
//
// WorktreeGcExample_Should_MatchVerifiedSnapshot:
// Pins the phase-4 pump: deque event pool, deferred queue and release, completion pool,
// invariant checks on entry and per step, and the violation dispatch (active and on-entry forms).
//
// OracleRunExample_Should_MatchVerifiedSnapshot:
// Pins the doActivity plumbing and the event pump: activation ids, start in Enter_, abort
// before the exit behavior, the activity wrapper that only posts, the stale-end check, the result
// behavior and completion event, the fault dispatch (most specific type first) and Send/SendAsync
// through MachineMailbox.
//
// StackedTaskSetExample_Should_MatchVerifiedSnapshots:
// Pins the submachine protocol (SubmachineResult, EnterVia_, DispatchAsSubmachine,
// ExitAsSubmachine, RestoreAsSubmachine, ExitVia rows) on the child, and the containing side
// (submachine field, entry selection, dispatch to the submachine first, exit point bindings through the
// completion pool, submachine slots in Configuration and Restore) on the parent.
//
// TaskStoresExample_Should_MatchVerifiedSnapshot:
// Pins the orthogonal emitter: region ids and slots, the per-region plan with the conflict rule,
// FireRow by row index, entry of the other regions by default, and Restore reading every region.
//
// ReviewLoopExample_Should_EmitParentTableAndPrecomputedPaths:
// Requirement: a parent table, and per transition a precomputed exit path (innermost first
// up to the LCA) and entry path (outermost first down to the target). Classify -> ParkedExhausted
// leaves the whole composite (LCA = top region); Classify -> FixPass stops below Reviewing.
//
// MatchSnapshot:
// An example file with a machine and its submachine generates one source per machine; each
// is pinned by its own snapshot (isOnlySource false).
//
// EmittedCode_Should_UseNoReflection:
// Parent acceptance: "Emitted code has no Activator, MethodInfo or Enum.Parse".
//
// ParenthesizedChain_Should_EmitTheSameDispatchAsTheUnwrappedChain:
// Parentheses and `!` do not change the receiver: the wrapped chain is the same machine
// (review 060-002 M2).
//
// BuildOnAVariable_Should_EmitNothingAndReportNothing:
// A Build() on a variable is a run-time-only definition (tests, dynamic definitions): no code and
// no diagnostic.
#endregion

namespace RamaniGeneratorTests;

[TestTag("Generator")]
public class Emit_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Emit_Given_>();

  private const string SnapshotDirectory = "tests/timewarp-ramani-tests/generator/snapshots";

  private const string Declarations = """
    public enum Power { Off, On }
    public sealed record Toggle : ISignal;
    public sealed class Lamp { public int Count { get; set; } }
    """;

  private const string OnOffChain = """
    Machine.Named<Power, Lamp>("power")
          .Initial(Power.Off)
          .State(Power.Off).On<Toggle>().GoTo(Power.On).Done().Done()
          .State(Power.On).On<Toggle>().GoTo(Power.Off).Done().Done()
          .Build();
    """;

  public static async Task TaskPhaseExample_Should_MatchVerifiedSnapshot() =>
    await MatchSnapshot(RamaniGeneratorDriver.RunExample(), "RamaniExamples.TaskPhaseMachine.Ramani.g.cs", "task-phase-machine");

  public static async Task TaskTransitionExample_Should_MatchVerifiedSnapshot() =>
    await MatchSnapshot
    (
      RamaniGeneratorDriver.RunExample(RamaniGeneratorDriver.TransitionExampleRelativePath),
      "RamaniExamples.TaskTransitionMachine.Ramani.g.cs",
      "task-transition-machine"
    );

  public static async Task ReviewLoopExample_Should_MatchVerifiedSnapshot() =>
    await MatchSnapshot
    (
      RamaniGeneratorDriver.RunExample(RamaniGeneratorDriver.ReviewLoopExampleRelativePath),
      "RamaniExamples.ReviewLoopMachine.Ramani.g.cs",
      "review-loop-machine"
    );

  public static async Task WorktreeGcExample_Should_MatchVerifiedSnapshot() =>
    await MatchSnapshot
    (
      RamaniGeneratorDriver.RunExample(RamaniGeneratorDriver.WorktreeGcExampleRelativePath),
      "RamaniExamples.WorktreeGcMachine.Ramani.g.cs",
      "worktree-gc-machine"
    );

  public static async Task OracleRunExample_Should_MatchVerifiedSnapshot() =>
    await MatchSnapshot
    (
      RamaniGeneratorDriver.RunExample(RamaniGeneratorDriver.OracleRunExampleRelativePath),
      "RamaniExamples.OracleRunMachine.Ramani.g.cs",
      "oracle-run-machine"
    );

  public static async Task StackedTaskSetExample_Should_MatchVerifiedSnapshots()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.RunExample(RamaniGeneratorDriver.StackedTaskSetExampleRelativePath);
    ramaniGeneratorRun.GeneratedSources.Select(static generatedSourceResult => generatedSourceResult.HintName).ShouldBe(["RamaniExamples.TaskWorkMachine.Ramani.g.cs", "RamaniExamples.StackedTaskSetMachine.Ramani.g.cs"]);
    await MatchSnapshot(ramaniGeneratorRun, "RamaniExamples.TaskWorkMachine.Ramani.g.cs", "task-work-submachine", isOnlySource: false);
    await MatchSnapshot(ramaniGeneratorRun, "RamaniExamples.StackedTaskSetMachine.Ramani.g.cs", "stacked-task-set-machine", isOnlySource: false);
  }

  public static async Task TaskStoresExample_Should_MatchVerifiedSnapshot() =>
    await MatchSnapshot
    (
      RamaniGeneratorDriver.RunExample(RamaniGeneratorDriver.TaskStoresExampleRelativePath),
      "RamaniExamples.TaskStores.TaskStoresMachine.Ramani.g.cs",
      "task-stores-machine"
    );

  public static async Task TaskStoresExample_Should_ReportNothing()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.RunExample(RamaniGeneratorDriver.TaskStoresExampleRelativePath);
    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task StackedTaskSetExample_Should_ReportNothing()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.RunExample(RamaniGeneratorDriver.StackedTaskSetExampleRelativePath);
    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task OracleRunExample_Should_ReportNothing()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.RunExample(RamaniGeneratorDriver.OracleRunExampleRelativePath);
    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task WorktreeGcExample_Should_ReportNothing()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.RunExample(RamaniGeneratorDriver.WorktreeGcExampleRelativePath);
    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task HumanMergeExample_Should_ReportNothing()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.RunExample(RamaniGeneratorDriver.HumanMergeExampleRelativePath);
    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task ReviewLoopExample_Should_ReportNothing()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.RunExample(RamaniGeneratorDriver.ReviewLoopExampleRelativePath);

    ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task ReviewLoopExample_Should_EmitParentTableAndPrecomputedPaths()
  {
    string text = RamaniGeneratorDriver.RunExample(RamaniGeneratorDriver.ReviewLoopExampleRelativePath).GeneratedSources.Single().SourceText.ToString();
    const string S = "global::RamaniExamples.ReviewState";

    text.ShouldContain($"private static {S}? ParentOf({S} state) => state switch");
    text.ShouldContain($"{S}.ReviewRound or {S}.FixPass => {S}.Reviewing,");
    text.ShouldContain($"{S}.Launch or {S}.Classify => {S}.ReviewRound,");
    text.ShouldContain($"{S}.FixLaunch or {S}.Land => {S}.FixPass,");
    text.ShouldContain
    (
      "Exit_Classify();\n" +
      "      Exit_ReviewRound();\n" +
      "      Exit_Reviewing(leaf);\n" +
      "      global::RamaniExamples.ReviewActions.CloseExhausted(MachineContext, signal);\n" +
      "      Enter_ParkedExhausted();"
    );
    text.ShouldContain
    (
      "Exit_Classify();\n" +
      "      Exit_ReviewRound();\n" +
      "      global::RamaniExamples.ReviewActions.CloseForFix(MachineContext, signal);\n" +
      "      Enter_FixPass();\n" +
      "      EnterInitial_FixPass();"
    );
    text.ShouldContain($"private void Exit_Reviewing({S} leaf)");
    text.ShouldContain("ReviewingHistory = leaf;");
    await Task.CompletedTask;
  }

  public static async Task TaskTransitionExample_Should_ReportNothing()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.RunExample(RamaniGeneratorDriver.TransitionExampleRelativePath);

    ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  private static async Task MatchSnapshot(RamaniGeneratorRun ramaniGeneratorRun, string hintName, string snapshotName, bool isOnlySource = true)
  {
    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    GeneratedSourceResult generatedSourceResult = isOnlySource
      ? ramaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem()
      : ramaniGeneratorRun.GeneratedSources.Single(sourceGeneratedSourceResult => sourceGeneratedSourceResult.HintName == hintName);
    generatedSourceResult.HintName.ShouldBe(hintName);

    string directory = Path.Combine(RamaniGeneratorDriver.FindRepoRoot(), SnapshotDirectory);
    string verifiedPath = Path.Combine(directory, $"{snapshotName}.verified.txt");
    string receivedPath = Path.Combine(directory, $"{snapshotName}.received.txt");
    string received = generatedSourceResult.SourceText.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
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

    received.ShouldBe(verified, $"Emitted code differs from the snapshot. Review {receivedPath} and copy it over {verifiedPath} to accept.");
  }

  public static async Task TaskPhaseExample_Should_ReportOnlyTheRestoreOnlyWarnings()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.RunExample();

    ramaniGeneratorRun.GeneratorDiagnostics.Select(static diagnostic => $"{diagnostic.Id} {diagnostic.Severity} {diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Split('\'')[3]}")
      .ShouldBe
      ([
        "SM001 Warning PrOpen",
        "SM001 Warning Merged",
        "SM001 Warning Done",
        "SM001 Warning Collected",
        "SM010 Warning Merged",
      ]);
    await Task.CompletedTask;
  }

  public static async Task EmittedCode_Should_UseNoReflection()
  {
    foreach (string example in new[] { RamaniGeneratorDriver.ExampleRelativePath, RamaniGeneratorDriver.TransitionExampleRelativePath, RamaniGeneratorDriver.ReviewLoopExampleRelativePath, RamaniGeneratorDriver.TaskStoresExampleRelativePath })
    {
      string text = RamaniGeneratorDriver.RunExample(example).GeneratedSources.Single().SourceText.ToString();
      foreach (string banned in new[] { "Activator", "MethodInfo", "Enum.Parse", "System.Reflection", "GetType(", "GetMethod", "Invoke(" })
      {
        text.ShouldNotContain(banned);
      }
    }

    await Task.CompletedTask;
  }

  public static async Task EmittedCode_Should_DispatchOnStateAndDenseSignalIds()
  {
    string text = RamaniGeneratorDriver.RunExample().GeneratedSources.Single().SourceText.ToString();

    text.ShouldContain("private const int MoveToDoSignalId = 0;");
    text.ShouldContain("private const int ArchiveSignalId = 2;");
    text.ShouldContain("switch (State, signalId)");
    text.ShouldContain("case (global::RamaniExamples.TaskPhase.Backlog, MoveToDoSignalId):");
    text.ShouldContain("partial void OnUnhandled(global::TimeWarp.Ramani.ISignal signal, global::RamaniExamples.TaskPhase taskPhase);");
    await Task.CompletedTask;
  }

  public static async Task MethodGroupAndLambdaBehaviors_Should_CompileWithCopiedUsings()
  {
    const string Source = """
      using TimeWarp.Ramani;
      using Demo.Effects;

      namespace Demo.Effects
      {
        public static class Audit
        {
          public static void Record(Demo.Lamp lamp) => lamp.Count += 10;
        }
      }

      namespace Demo
      {
        public enum Power { Off, On }
        public sealed record Toggle : ISignal;
        public sealed class Lamp { public int Count { get; set; } }

        public sealed partial class PowerMachine
        {
          public static StateMachineDefinition Definition() =>
            Machine.Named<Power, Lamp>("power")
              .Initial(Power.Off)
              .State(Power.Off)
                .Entry(Audit.Record)
                .On<Toggle>().GoTo(Power.On).Effect((lamp, toggle) => { lamp.Count += toggle is null ? 0 : 1; }).Done()
                .Done()
              .State(Power.On)
                .Exit(static lamp => Audit.Record(lamp))
                .On<Toggle>().GoTo(Power.Off).Done()
                .Done()
              .Build();
        }
      }
      """;

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source);

    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    string text = ramaniGeneratorRun.GeneratedSources.Single().SourceText.ToString();
    text.ShouldContain("using Demo.Effects;");
    text.ShouldContain("global::Demo.Effects.Audit.Record(MachineContext);");
    text.ShouldContain("private static void OffOnToggleEffect(global::Demo.Lamp lamp, global::Demo.Toggle toggle)");
    text.ShouldContain("private static void OnExitBehavior(global::Demo.Lamp lamp) => Audit.Record(lamp);");
    await Task.CompletedTask;
  }

  public static async Task NestedGenericContainer_Should_ReopenEveryContainingType()
  {
    string source = $$"""
      using TimeWarp.Ramani;

      {{Declarations}}

      public partial struct Outer
      {
        internal partial class Inner<T>
        {
          public static StateMachineDefinition Definition() =>
            {{OnOffChain}}
        }
      }
      """;

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(source);

    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    GeneratedSourceResult generatedSourceResult = ramaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem();
    generatedSourceResult.HintName.ShouldBe("Outer.Inner-1.Ramani.g.cs");
    string text = generatedSourceResult.SourceText.ToString();
    text.ShouldNotContain("namespace");
    text.ShouldContain("partial struct Outer");
    text.ShouldContain("partial class Inner<T>");
    await Task.CompletedTask;
  }

  public static async Task ParenthesizedChain_Should_EmitTheSameDispatchAsTheUnwrappedChain()
  {
    string wrapped = OnOffChain
      .Replace("Machine.Named<Power, Lamp>(\"power\")", "((Machine.Named<Power, Lamp>(\"power\"))!", StringComparison.Ordinal)
      .Replace(".Build();", ").Build();", StringComparison.Ordinal);

    string plainText = Generate(OnOffChain);
    string wrappedText = Generate(wrapped);

    wrappedText.ShouldBe(plainText);
    wrappedText.ShouldContain("switch (State, signalId)");
    await Task.CompletedTask;

    static string Generate(string chain)
    {
      string source = $$"""
        using TimeWarp.Ramani;

        namespace Demo;

        {{Declarations}}

        public sealed partial class PowerMachine
        {
          public static StateMachineDefinition Definition() =>
            {{chain}}
        }
        """;
      RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(source);
      ramaniGeneratorRun.Exception.ShouldBeNull();
      ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
      ramaniGeneratorRun.Errors.ShouldBeEmpty();
      return ramaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString();
    }
  }

  public static async Task UnrelatedBuildCall_Should_EmitNothing()
  {
    const string Source = """
      namespace Demo;

      public sealed class OtherBuilder
      {
        public OtherBuilder Named(string name) => this;
        public int Build() => 1;
      }

      public static partial class NotAMachine
      {
        public static int Value() => new OtherBuilder().Named("power").Build();
      }
      """;

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source);

    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task BuildOnAVariable_Should_EmitNothingAndReportNothing()
  {
    string source = $$"""
      using TimeWarp.Ramani;

      namespace Demo;

      {{Declarations}}

      public static class Definitions
      {
        public static StateMachineDefinition PowerDefinition()
        {
          var builder = Machine.Named<Power, Lamp>("power").Initial(Power.Off);
          builder.State(Power.Off).Done();
          return builder.Build();
        }
      }
      """;

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(source);

    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }
}
