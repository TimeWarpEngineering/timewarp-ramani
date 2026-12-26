#region Purpose
// Exercise the runtime builder and generator with the same chains, and track per-machine emission.
#endregion
#region Design
// Compile the same syntax trees without generated code to exercise Build independently.
// In AliasTarget, Build compares enum values while the interpreter looks up the target by spelling.
// History on a leaf exercises SM007. A top-level History call cannot compile against the runtime builder.
// Track the source output directly. Diagnostic reporting also consumes the current compilation.
#endregion

namespace RamaniGeneratorTests;

[TestTag("Generator")]
public class MachineRules_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<MachineRules_Given_>();

  private static SyntaxTree MachineTree(string name, string chain) => CSharpSyntaxTree.ParseText
  (
    $$"""
    using TimeWarp.Ramani;
    namespace {{name}};
    public enum S { A, B, C, Alias = B }
    public sealed record Go : ISignal;
    public sealed class Ctx { }
    public sealed partial class M
    {
      public static StateMachineDefinition Definition() =>
        Machine.Named<S, Ctx>("m"){{chain}}.Build();
    }
    """,
    path: name + ".cs"
  );

  public static async Task IllFormedChains_Should_FailInBothReadersExceptKnownAlias()
  {
    (string Name, string Chain, string Id, string Message, Type? Failure)[] cases =
    [
      ("MissingInitialTarget", ".Initial(S.B).State(S.A).Done()", "SM023", "initial pseudostate targets 'B', which is not a declared state", typeof(InvalidOperationException)),
      ("DuplicateState", ".Initial(S.A).State(S.A).Done().State(S.A).Done()", "SM023", "state 'A' is declared twice", typeof(InvalidOperationException)),
      ("MissingTarget", ".Initial(S.A).State(S.A).On<Go>().Done().Done()", "SM023", "has no target", typeof(InvalidOperationException)),
      ("TwoTargets", ".Initial(S.A).State(S.A).On<Go>().Internal().GoTo(S.A).Done().Done()", "SM023", "is internal", typeof(InvalidOperationException)),
      ("UndeclaredTarget", ".Initial(S.A).State(S.A).On<Go>().GoTo(S.B).Done().Done()", "SM023", "targets 'B', which is not a declared state", typeof(InvalidOperationException)),
      ("MissingHistory", ".Initial(S.A).State(S.A).On<Go>().GoToHistory(S.A).Done().Done()", "SM023", "targets the history of 'A'", typeof(InvalidOperationException)),
      ("LocalOutside", ".Initial(S.A).State(S.A).On<Go>().GoToLocal(S.B).Done().Done().Final(S.B)", "SM023", "which is not a state inside 'A'", typeof(InvalidOperationException)),
      ("WrongRegion", ".Initial(S.A).State(S.A, s => s.Initial(S.A).State(S.B, b => { }))", "SM023", "not a direct substate", typeof(InvalidOperationException)),
      ("MissingChoice", ".Initial(S.A).State(S.A).On<Go>().GoToChoice(\"pick\").Done().Done()", "SM023", "not a declared choice", typeof(InvalidOperationException)),
      ("DisconnectedChoice", ".Initial(S.A).State(S.A).Done().Choice(\"pick\").Else(S.A).Done()", "SM023", "needs at least one incoming", typeof(InvalidOperationException)),
      ("MissingExit", ".Initial(S.A).State(S.A).On<Go>().ExitVia(\"out\").Done().Done()", "SM023", "not a declared exit point", typeof(InvalidOperationException)),
      ("DuplicatePoint", ".Initial(S.A).State(S.A).Done().ExitPoint(\"out\").ExitPoint(\"out\")", "SM023", "connection point 'out' is declared twice", typeof(InvalidOperationException)),
      ("BadPointName", ".Initial(S.A).State(S.A).Done().ExitPoint(\"1bad\")", "SM023", "must start with a letter", typeof(ArgumentException)),
      ("SecondTopInitial", ".Initial(S.A).Initial(S.A).State(S.A).Done()", "SM023", "the region already has an initial pseudostate", typeof(InvalidOperationException)),
      ("SecondCompositeInitial", ".Initial(S.A).State(S.A).Initial(S.B).Initial(S.B).Final(S.B).Done()", "SM023", "region of state 'A' already has an initial pseudostate", typeof(InvalidOperationException)),
      ("SecondRegionInitial", ".Initial(S.A).State(S.A).Region(\"r\", r => r.Initial(S.B).Initial(S.B).Final(S.B)).Done()", "SM023", "region 'r' of state 'A' already has an initial pseudostate", typeof(InvalidOperationException)),
      ("DuplicateRegion", ".Initial(S.A).State(S.A).Region(\"r\", r => r.Initial(S.B).Final(S.B)).Region(\"r\", r => { }).Done()", "SM023", "declares region 'r' twice", typeof(InvalidOperationException)),
      ("SecondHistory", ".Initial(S.A).State(S.A).Initial(S.B).Final(S.B).History(HistoryKind.Shallow, S.B).History(HistoryKind.Deep, S.B).Done()", "SM023", "already has a history pseudostate", typeof(InvalidOperationException)),
      ("RegionsWithSubstates", ".Initial(S.A).State(S.A).Final(S.C).Region(\"r\", r => r.Initial(S.B).Final(S.B)).Done()", "SM023", "declares named regions and also substates", typeof(InvalidOperationException)),
      ("RegionsWithInitial", ".Initial(S.A).State(S.A).Initial(S.B).Region(\"r\", r => r.Initial(S.B).Final(S.B)).Done()", "SM023", "declares named regions and also substates", typeof(InvalidOperationException)),
      ("RegionsWithHistory", ".Initial(S.A).State(S.A).Region(\"r\", r => r.Initial(S.B).Final(S.B)).History(HistoryKind.Shallow, S.B).Done()", "SM023", "declares named regions and a history pseudostate", typeof(InvalidOperationException)),
      ("InitialWithoutSubstates", ".Initial(S.A).State(S.A).Initial(S.B).Done()", "SM023", "targeting 'B' but has no substates", typeof(InvalidOperationException)),
      ("HistoryOutsideComposite", ".Initial(S.A).State(S.A).History(HistoryKind.Shallow).Done()", "SM007", "history pseudostate is declared in state 'A'", typeof(InvalidOperationException)),
      ("HistoryDefaultOutside", ".Initial(S.A).State(S.A).Initial(S.B).Final(S.B).History(HistoryKind.Shallow, S.A).Done()", "SM023", "default history transition of 'A' targets 'A', which is not a state inside it", typeof(InvalidOperationException)),
      ("UnfinishedTransition", ".Initial(S.A).State(S.A, s => s.On<Go>().Internal())", "SM023", "is not completed with .Done()", typeof(InvalidOperationException)),
      ("DoneInLambda", ".Initial(S.A).State(S.A, s => s.Done())", "SM023", "is configured by a lambda", typeof(InvalidOperationException)),
      ("SecondGuard", ".Initial(S.A).State(S.A).On<Go>().When(static (_, _) => true).When(static (_, _) => true).Internal().Done().Done()", "SM023", "already has a guard", typeof(InvalidOperationException)),
      ("SecondEffect", ".Initial(S.A).State(S.A).On<Go>().Effect(static (_, _) => { }).Effect(static (_, _) => { }).Internal().Done().Done()", "SM023", "already has an effect", typeof(InvalidOperationException)),
      ("SecondEntry", ".Initial(S.A).State(S.A).Entry(static _ => { }).Entry(static _ => { }).Done()", "SM023", "already has an entry behavior", typeof(InvalidOperationException)),
      ("SecondExit", ".Initial(S.A).State(S.A).Exit(static _ => { }).Exit(static _ => { }).Done()", "SM023", "already has an exit behavior", typeof(InvalidOperationException)),
      ("SecondDoActivity", ".Initial(S.A).State(S.A).Do(static (_, _) => System.Threading.Tasks.Task.CompletedTask).Do(static (_, _) => System.Threading.Tasks.Task.CompletedTask).Done()", "SM023", "already has a doActivity", typeof(InvalidOperationException)),
      ("SecondChoiceElse", ".Initial(S.A).State(S.A).On<Go>().GoToChoice(\"pick\").Done().Done().Choice(\"pick\").Else(S.A).Else(S.A).Done()", "SM023", "already has an else transition", typeof(InvalidOperationException)),
      ("DuplicateRefuse", ".Initial(S.A).State(S.A).Refuse<Go>(\"busy\").Refuse<Go>(\"busy\").Done()", "SM023", "already refuses Go", typeof(InvalidOperationException)),
      ("DuplicateRefuseOthers", ".Initial(S.A).State(S.A).RefuseOthers(static (_, _) => \"busy\").RefuseOthers(static (_, _) => \"busy\").Done()", "SM023", "already declares RefuseOthers", typeof(InvalidOperationException)),
      ("DuplicateMachineRefuseOthers", ".Initial(S.A).State(S.A).Done().RefuseOthers(static (_, _, _) => \"busy\").RefuseOthers(static (_, _, _) => \"busy\")", "SM023", "already declares a machine-wide RefuseOthers", typeof(InvalidOperationException)),
      ("DuplicateDefer", ".Initial(S.A).State(S.A).Defer<Go>().Defer<Go>().Done()", "SM023", "already defers Go", typeof(InvalidOperationException)),
      ("RefuseThenDefer", ".Initial(S.A).State(S.A).Refuse<Go>(\"busy\").Defer<Go>().Done()", "SM023", "cannot also defer it", typeof(InvalidOperationException)),
      ("DeferThenRefuse", ".Initial(S.A).State(S.A).Defer<Go>().Refuse<Go>(\"busy\").Done()", "SM023", "cannot also refuse it", typeof(InvalidOperationException)),
      ("DuplicateInvariant", ".Initial(S.A).State(S.A).Invariant(static _ => true, \"ok\").Invariant(static _ => true, \"ok\").Done()", "SM023", "already has an invariant named 'ok'", typeof(InvalidOperationException)),
      ("OnDoActivityFaulted", ".Initial(S.A).State(S.A).On<DoActivityFaulted>().Internal().Done().Done()", "SM023", "declares .On<DoActivityFaulted>()", typeof(InvalidOperationException)),
      ("OnDoActivityCompleted", ".Initial(S.A).State(S.A).On<DoActivityCompleted>().Internal().Done().Done()", "SM023", "declares .On<DoActivityCompleted>()", typeof(InvalidOperationException)),
      ("FaultElse", ".Initial(S.A).State(S.A).OnFault().Else().Internal().Done().Done()", "SM023", "on Exception uses .Else()", typeof(InvalidOperationException)),
      ("ViolationExit", ".Initial(S.A).State(S.A).OnViolation().ExitVia(\"out\").Done().Done().ExitPoint(\"out\")", "SM023", "violation transition of state 'A' cannot target an exit point", typeof(InvalidOperationException)),
      ("FaultExit", ".Initial(S.A).State(S.A).OnFault().ExitVia(\"out\").Done().Done().ExitPoint(\"out\")", "SM023", "fault transition of state 'A' cannot target an exit point", typeof(InvalidOperationException)),
      ("InternalViolation", ".Initial(S.A).State(S.A).On<InvariantViolated>().Internal().Done().Done()", "SM023", "violation transition of state 'A' must leave it", typeof(InvalidOperationException)),
      ("PlainViaEntry", ".Initial(S.A).State(S.A).ViaEntry(\"in\").Done()", "SM023", "is not a submachine state", typeof(InvalidOperationException)),
      ("PlainViaExit", ".Initial(S.A).State(S.A).ViaExit(\"out\", x => x.GoTo(S.A)).Done()", "SM023", "is not a submachine state", typeof(InvalidOperationException)),
      ("AliasTarget", ".Initial(S.A).State(S.A).On<Go>().GoTo(S.Alias).Done().Done().Final(S.B)", "SM023", "targets 'Alias', which is not a declared state", null)
    ];

    CSharpCompilation cSharpCompilation = RamaniGeneratorDriver.CreateCompilation
    (
      cases.Select(static row => MachineTree(row.Name, row.Chain)).ToArray()
    );
    GeneratorDriverRunResult generatorDriverRunResult = CSharpGeneratorDriver.Create(new RamaniGenerator()).RunGenerators(cSharpCompilation).GetRunResult();
    generatorDriverRunResult.Results.Single().Exception.ShouldBeNull();

    using MemoryStream memoryStream = new();
    Microsoft.CodeAnalysis.Emit.EmitResult emitResult = cSharpCompilation.Emit(memoryStream);
    emitResult.Success.ShouldBeTrue(string.Join(Environment.NewLine, emitResult.Diagnostics));
    System.Reflection.Assembly assembly = System.Reflection.Assembly.Load(memoryStream.ToArray());
    foreach ((string name, string chain, string id, string message, Type? failureType) in cases)
    {
      generatorDriverRunResult.Diagnostics.ShouldContain(diagnostic =>
        diagnostic.Location.SourceTree!.FilePath == name + ".cs" && diagnostic.Id == id &&
        diagnostic.Severity == DiagnosticSeverity.Error && diagnostic.GetMessage().Contains(message, StringComparison.Ordinal),
        $"{name} expected {id} containing '{message}' for {chain}");
      Func<StateMachineDefinition> build = assembly.GetType(name + ".M")!.GetMethod("Definition")!.CreateDelegate<Func<StateMachineDefinition>>();
      if (failureType is null)
      {
        build().ShouldNotBeNull();
      }
      else
      {
        Should.Throw<Exception>(() => build(), chain).GetType().ShouldBe(failureType, chain);
      }
    }

    await Task.CompletedTask;
  }

  public static async Task EditingOneChain_Should_CacheTheOtherSourceOutput()
  {
    const string Chain = ".Initial(S.A).State(S.A).On<Go>().GoTo(S.B).Done().Done().Final(S.B)";
    SyntaxTree firstSyntaxTree = MachineTree("First", Chain);
    CSharpCompilation cSharpCompilation = RamaniGeneratorDriver.CreateCompilation(firstSyntaxTree, MachineTree("Second", Chain));
    GeneratorDriver generatorDriver = CSharpGeneratorDriver.Create
    (
      generators: [new RamaniGenerator().AsSourceGenerator()],
      driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true)
    ).RunGenerators(cSharpCompilation);
    generatorDriver.GetRunResult().Results.Single().GeneratedSources.Length.ShouldBe(2);

    SyntaxTree editedSyntaxTree = MachineTree("First", Chain.Replace(".GoTo(S.B)", ".Internal()", StringComparison.Ordinal));
    GeneratorRunResult generatorRunResult = generatorDriver.RunGenerators(cSharpCompilation.ReplaceSyntaxTree(firstSyntaxTree, editedSyntaxTree)).GetRunResult().Results.Single();
    generatorRunResult.Exception.ShouldBeNull();
    generatorRunResult.GeneratedSources.Length.ShouldBe(2);
    IncrementalStepRunReason[] reasons = generatorRunResult.TrackedOutputSteps.Values
      .SelectMany(static steps => steps)
      .Where(static incrementalGeneratorRunStep => incrementalGeneratorRunStep.Inputs.Any(static input => input.Source.Name == "MachineResult"))
      .SelectMany(static incrementalGeneratorRunStep => incrementalGeneratorRunStep.Outputs)
      .Select(static output => output.Reason)
      .ToArray();
    reasons.ShouldBe(new[] { IncrementalStepRunReason.Modified, IncrementalStepRunReason.Cached });
    await Task.CompletedTask;
  }
}
