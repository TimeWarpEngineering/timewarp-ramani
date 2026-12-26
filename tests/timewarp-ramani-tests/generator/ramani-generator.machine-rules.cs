#region Purpose
// Exercise the runtime builder and generator with the same chains, and track per-machine emission.
#endregion
#region Design
// Compile the same syntax trees without generated code to exercise Build independently.
// In AliasTarget, Build compares enum values while the interpreter looks up the target by spelling.
// History on a leaf exercises SM007. A top-level History call cannot compile against the runtime builder.
// Reuse the diagnostic fragment for Build unless the builder words the rule differently.
// Submachine rows fail during configuration, before Build looks for a generated child machine.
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
    (string Name, string Chain, string Id, string Message, Type? Failure, string? BuilderMessage)[] cases =
    [
      ("MissingInitialTarget", ".Initial(S.B).State(S.A).Done()", "SM023", "initial pseudostate targets 'B', which is not a declared state", typeof(InvalidOperationException), null),
      ("DuplicateState", ".Initial(S.A).State(S.A).Done().State(S.A).Done()", "SM023", "state 'A' is declared twice", typeof(InvalidOperationException), null),
      ("MissingTarget", ".Initial(S.A).State(S.A).On<Go>().Done().Done()", "SM023", "has no target", typeof(InvalidOperationException), null),
      ("TwoTargets", ".Initial(S.A).State(S.A).On<Go>().Internal().GoTo(S.A).Done().Done()", "SM023", "is internal", typeof(InvalidOperationException), null),
      ("UndeclaredTarget", ".Initial(S.A).State(S.A).On<Go>().GoTo(S.B).Done().Done()", "SM023", "targets 'B', which is not a declared state", typeof(InvalidOperationException), null),
      ("MissingHistory", ".Initial(S.A).State(S.A).On<Go>().GoToHistory(S.A).Done().Done()", "SM023", "targets the history of 'A'", typeof(InvalidOperationException), null),
      ("LocalOutside", ".Initial(S.A).State(S.A).On<Go>().GoToLocal(S.B).Done().Done().Final(S.B)", "SM023", "which is not a state inside 'A'", typeof(InvalidOperationException), null),
      ("WrongRegion", ".Initial(S.A).State(S.A, s => s.Initial(S.A).State(S.B, b => { }))", "SM023", "not a direct substate", typeof(InvalidOperationException), null),
      ("MissingChoice", ".Initial(S.A).State(S.A).On<Go>().GoToChoice(\"pick\").Done().Done()", "SM023", "not a declared choice", typeof(InvalidOperationException), null),
      ("DisconnectedChoice", ".Initial(S.A).State(S.A).Done().Choice(\"pick\").Else(S.A).Done()", "SM023", "needs at least one incoming", typeof(InvalidOperationException), null),
      ("MissingExit", ".Initial(S.A).State(S.A).On<Go>().ExitVia(\"out\").Done().Done()", "SM023", "not a declared exit point", typeof(InvalidOperationException), null),
      ("DuplicatePoint", ".Initial(S.A).State(S.A).Done().ExitPoint(\"out\").ExitPoint(\"out\")", "SM023", "connection point 'out' is declared twice", typeof(InvalidOperationException), null),
      ("BadPointName", ".Initial(S.A).State(S.A).Done().ExitPoint(\"1bad\")", "SM023", "must start with a letter", typeof(ArgumentException), null),
      ("SecondTopInitial", ".Initial(S.A).Initial(S.A).State(S.A).Done()", "SM023", "the region already has an initial pseudostate", typeof(InvalidOperationException), null),
      ("SecondCompositeInitial", ".Initial(S.A).State(S.A).Initial(S.B).Initial(S.B).Final(S.B).Done()", "SM023", "region of state 'A' already has an initial pseudostate", typeof(InvalidOperationException), "the region already has an initial pseudostate"),
      ("SecondRegionInitial", ".Initial(S.A).State(S.A).Region(\"r\", r => r.Initial(S.B).Initial(S.B).Final(S.B)).Done()", "SM023", "region 'r' of state 'A' already has an initial pseudostate", typeof(InvalidOperationException), "the region already has an initial pseudostate"),
      ("DuplicateRegion", ".Initial(S.A).State(S.A).Region(\"r\", r => r.Initial(S.B).Final(S.B)).Region(\"r\", r => { }).Done()", "SM023", "declares region 'r' twice", typeof(InvalidOperationException), "region 'r' is declared twice"),
      ("SecondHistory", ".Initial(S.A).State(S.A).Initial(S.B).Final(S.B).History(HistoryKind.Shallow, S.B).History(HistoryKind.Deep, S.B).Done()", "SM023", "already has a history pseudostate", typeof(InvalidOperationException), "already has a Shallow history pseudostate"),
      ("RegionsWithSubstates", ".Initial(S.A).State(S.A).Final(S.C).Region(\"r\", r => r.Initial(S.B).Final(S.B)).Done()", "SM023", "declares named regions and also substates", typeof(InvalidOperationException), null),
      ("RegionsWithInitial", ".Initial(S.A).State(S.A).Initial(S.B).Region(\"r\", r => r.Initial(S.B).Final(S.B)).Done()", "SM023", "declares named regions and also substates", typeof(InvalidOperationException), null),
      ("RegionsWithHistory", ".Initial(S.A).State(S.A).Region(\"r\", r => r.Initial(S.B).Final(S.B)).History(HistoryKind.Shallow, S.B).Done()", "SM023", "declares named regions and a history pseudostate", typeof(InvalidOperationException), null),
      ("InitialWithoutSubstates", ".Initial(S.A).State(S.A).Initial(S.B).Done()", "SM023", "targeting 'B' but has no substates", typeof(InvalidOperationException), null),
      ("HistoryOutsideComposite", ".Initial(S.A).State(S.A).History(HistoryKind.Shallow).Done()", "SM007", "history pseudostate is declared in state 'A'", typeof(InvalidOperationException), "declares a history pseudostate but has no substates"),
      ("HistoryDefaultOutside", ".Initial(S.A).State(S.A).Initial(S.B).Final(S.B).History(HistoryKind.Shallow, S.A).Done()", "SM023", "default history transition of 'A' targets 'A', which is not a state inside it", typeof(InvalidOperationException), null),
      ("UnfinishedTransition", ".Initial(S.A).State(S.A, s => s.On<Go>().Internal())", "SM023", "is not completed with .Done()", typeof(InvalidOperationException), "has a transition that is not completed"),
      ("DoneInLambda", ".Initial(S.A).State(S.A, s => s.Done())", "SM023", "is configured by a lambda", typeof(InvalidOperationException), null),
      ("SecondGuard", ".Initial(S.A).State(S.A).On<Go>().When(static (_, _) => true).When(static (_, _) => true).Internal().Done().Done()", "SM023", "already has a guard", typeof(InvalidOperationException), null),
      ("SecondEffect", ".Initial(S.A).State(S.A).On<Go>().Effect(static (_, _) => { }).Effect(static (_, _) => { }).Internal().Done().Done()", "SM023", "already has an effect", typeof(InvalidOperationException), null),
      ("SecondEntry", ".Initial(S.A).State(S.A).Entry(static _ => { }).Entry(static _ => { }).Done()", "SM023", "already has an entry behavior", typeof(InvalidOperationException), null),
      ("SecondExit", ".Initial(S.A).State(S.A).Exit(static _ => { }).Exit(static _ => { }).Done()", "SM023", "already has an exit behavior", typeof(InvalidOperationException), null),
      ("SecondDoActivity", ".Initial(S.A).State(S.A).Do(static (_, _) => System.Threading.Tasks.Task.CompletedTask).Do(static (_, _) => System.Threading.Tasks.Task.CompletedTask).Done()", "SM023", "already has a doActivity", typeof(InvalidOperationException), null),
      ("SecondChoiceElse", ".Initial(S.A).State(S.A).On<Go>().GoToChoice(\"pick\").Done().Done().Choice(\"pick\").Else(S.A).Else(S.A).Done()", "SM023", "already has an else transition", typeof(InvalidOperationException), null),
      ("DuplicateRefuse", ".Initial(S.A).State(S.A).Refuse<Go>(\"busy\").Refuse<Go>(\"busy\").Done()", "SM023", "already refuses Go", typeof(InvalidOperationException), null),
      ("DuplicateRefuseOthers", ".Initial(S.A).State(S.A).RefuseOthers(static (_, _) => \"busy\").RefuseOthers(static (_, _) => \"busy\").Done()", "SM023", "already declares RefuseOthers", typeof(InvalidOperationException), null),
      ("DuplicateMachineRefuseOthers", ".Initial(S.A).State(S.A).Done().RefuseOthers(static (_, _, _) => \"busy\").RefuseOthers(static (_, _, _) => \"busy\")", "SM023", "already declares a machine-wide RefuseOthers", typeof(InvalidOperationException), null),
      ("DuplicateDefer", ".Initial(S.A).State(S.A).Defer<Go>().Defer<Go>().Done()", "SM023", "already defers Go", typeof(InvalidOperationException), null),
      ("RefuseThenDefer", ".Initial(S.A).State(S.A).Refuse<Go>(\"busy\").Defer<Go>().Done()", "SM023", "cannot also defer it", typeof(InvalidOperationException), null),
      ("DeferThenRefuse", ".Initial(S.A).State(S.A).Defer<Go>().Refuse<Go>(\"busy\").Done()", "SM023", "cannot also refuse it", typeof(InvalidOperationException), null),
      ("DuplicateInvariant", ".Initial(S.A).State(S.A).Invariant(static _ => true, \"ok\").Invariant(static _ => true, \"ok\").Done()", "SM023", "already has an invariant named 'ok'", typeof(InvalidOperationException), null),
      ("OnDoActivityFaulted", ".Initial(S.A).State(S.A).On<DoActivityFaulted>().Internal().Done().Done()", "SM023", "declares .On<DoActivityFaulted>()", typeof(InvalidOperationException), ".On<DoActivityFaulted>() takes"),
      ("OnDoActivityCompleted", ".Initial(S.A).State(S.A).On<DoActivityCompleted>().Internal().Done().Done()", "SM023", "declares .On<DoActivityCompleted>()", typeof(InvalidOperationException), ".On<DoActivityCompleted>() takes"),
      ("FaultElse", ".Initial(S.A).State(S.A).OnFault().Else().Internal().Done().Done()", "SM023", "on Exception uses .Else()", typeof(InvalidOperationException), "cannot use .Else()"),
      ("ViolationExit", ".Initial(S.A).State(S.A).OnViolation().ExitVia(\"out\").Done().Done().ExitPoint(\"out\")", "SM023", "violation transition of state 'A' cannot target an exit point", typeof(InvalidOperationException), "violation transition cannot target an exit point"),
      ("FaultExit", ".Initial(S.A).State(S.A).OnFault().ExitVia(\"out\").Done().Done().ExitPoint(\"out\")", "SM023", "fault transition of state 'A' cannot target an exit point", typeof(InvalidOperationException), "fault transition cannot target an exit point"),
      ("InternalViolation", ".Initial(S.A).State(S.A).On<InvariantViolated>().Internal().Done().Done()", "SM023", "violation transition of state 'A' must leave it", typeof(InvalidOperationException), "leaves the violated state"),
      ("PlainViaEntry", ".Initial(S.A).State(S.A).ViaEntry(\"in\").Done()", "SM023", "is not a submachine state", typeof(InvalidOperationException), null),
      ("PlainViaExit", ".Initial(S.A).State(S.A).ViaExit(\"out\", x => x.GoTo(S.A)).Done()", "SM023", "is not a submachine state", typeof(InvalidOperationException), null),
      ("DuplicateVertex", ".Initial(S.A).State(S.A).Done().Choice(\"pick\").Else(S.A).Done().Junction(\"pick\").Else(S.A).Done()", "SM023", "vertex name 'pick' is declared twice", typeof(InvalidOperationException), null),
      ("StateVertexCollision", ".Initial(S.A).State(S.A).Done().Choice(\"A\").Else(S.A).Done()", "SM023", "vertex name 'A' is declared twice", typeof(InvalidOperationException), null),
      ("ChoiceMissingTarget", ".Initial(S.A).State(S.A).On<Go>().GoToChoice(\"pick\").Done().Done().Choice(\"pick\").Else(S.B).Done()", "SM023", "Choice 'pick' targets 'B', which is not a declared state", typeof(InvalidOperationException), null),
      ("JunctionMissingTarget", ".Initial(S.A).State(S.A).On<Go>().GoToJunction(\"pick\").Done().Done().Junction(\"pick\").Else(S.B).Done()", "SM023", "Junction 'pick' targets 'B', which is not a declared state", typeof(InvalidOperationException), null),
      ("MissingEntryTarget", ".Initial(S.A).State(S.A).Done().EntryPoint(\"in\", S.B)", "SM023", "entry point 'in' targets 'B', which is not a declared state", typeof(InvalidOperationException), null),
      ("TopInitialSubstate", ".Initial(S.B).State(S.A).Initial(S.B).Final(S.B).Done()", "SM023", "not a state of the top region", typeof(InvalidOperationException), null),
      ("NoMachineInitial", ".State(S.A).Done()", "SM004", "the region has no initial pseudostate", typeof(InvalidOperationException), null),
      ("NoCompositeInitial", ".Initial(S.A).State(S.A).Final(S.B).Done()", "SM004", "region of composite state 'A' has no initial pseudostate", typeof(InvalidOperationException), null),
      ("NoRegionInitial", ".Initial(S.A).State(S.A).Region(\"r\", r => r.Final(S.B)).Done()", "SM004", "region 'r' of state 'A' has no initial pseudostate", typeof(InvalidOperationException), "region 'r' of 'A' has no initial pseudostate"),
      ("CrossRegion", ".Initial(S.A).State(S.A).Region(\"left\", r => r.Initial(S.B).State(S.B, b => b.On<Go>().GoTo(S.C).Done())).Region(\"right\", r => r.Initial(S.C).Final(S.C)).Done()", "SM011", "transition into another orthogonal region needs a fork", typeof(InvalidOperationException), null),
      ("CompletionWithoutTarget", ".Initial(S.A).State(S.A).OnCompletion().Done().Done()", "SM023", "on completion has no target", typeof(InvalidOperationException), "completion transition has no target"),
      ("LocalViolation", ".Initial(S.A).State(S.A).OnViolation().GoToLocal(S.B).Done().Done()", "SM023", "violation transition of state 'A' must leave it", typeof(InvalidOperationException), "leaves the violated state"),
      ("ChoiceViolation", ".Initial(S.A).State(S.A).OnViolation().GoToChoice(\"pick\").Done().Done()", "SM023", "violation transition of state 'A' must leave it", typeof(InvalidOperationException), "leaves the violated state"),
      ("JunctionViolation", ".Initial(S.A).State(S.A).OnViolation().GoToJunction(\"pick\").Done().Done()", "SM023", "violation transition of state 'A' must leave it", typeof(InvalidOperationException), "leaves the violated state"),
      ("SubmachineWithState", ".Initial(S.A).Submachine<M>(S.A, s => s.State(S.B, b => { }))", "SM023", "cannot declare a substate", typeof(InvalidOperationException), null),
      ("SubmachineWithSubmachine", ".Initial(S.A).Submachine<M>(S.A, s => s.Submachine<M>(S.B, b => { }))", "SM023", "cannot declare a substate", typeof(InvalidOperationException), null),
      ("SubmachineWithInitial", ".Initial(S.A).Submachine<M>(S.A, s => s.Initial(S.B))", "SM023", "cannot declare an initial pseudostate", typeof(InvalidOperationException), null),
      ("SubmachineWithFinal", ".Initial(S.A).Submachine<M>(S.A, s => s.Final(S.B))", "SM023", "cannot declare a final substate", typeof(InvalidOperationException), null),
      ("SubmachineWithHistory", ".Initial(S.A).Submachine<M>(S.A, s => s.History(HistoryKind.Shallow))", "SM023", "cannot declare a history pseudostate", typeof(InvalidOperationException), null),
      ("SubmachineWithRegion", ".Initial(S.A).Submachine<M>(S.A, s => s.Region(\"r\", r => r.Initial(S.B).Final(S.B)))", "SM023", "cannot declare a region", typeof(InvalidOperationException), null),
      ("SubmachineWithDo", ".Initial(S.A).Submachine<M>(S.A, s => s.Do(static (_, _) => System.Threading.Tasks.Task.CompletedTask))", "SM023", "cannot declare a doActivity", typeof(InvalidOperationException), null),
      ("SubmachineWithOnFault", ".Initial(S.A).Submachine<M>(S.A, s => s.OnFault().Internal().Done())", "SM023", "cannot declare a fault transition", typeof(InvalidOperationException), null),
      ("SubmachineWithOnViolation", ".Initial(S.A).Submachine<M>(S.A, s => s.OnViolation().GoTo(S.A).Done())", "SM023", "cannot declare a violation transition", typeof(InvalidOperationException), null),
      ("SubmachineWithDefer", ".Initial(S.A).Submachine<M>(S.A, s => s.Defer<Go>())", "SM023", "cannot declare a deferrable trigger", typeof(InvalidOperationException), null),
      ("SubmachineWithInvariant", ".Initial(S.A).Submachine<M>(S.A, s => s.Invariant(static _ => true, \"ok\"))", "SM023", "cannot declare a state invariant", typeof(InvalidOperationException), null),
      ("RepeatedEntryReference", ".Initial(S.A).Submachine<M>(S.A, s => s.ViaEntry(\"in\", static _ => true).ViaEntry(\"in\", static _ => false))", "SM023", "already references entry point 'in'", typeof(InvalidOperationException), null),
      ("OverlappingEntryReferences", ".Initial(S.A).Submachine<M>(S.A, s => s.ViaEntry(\"in\").ViaEntry(\"other\"))", "SM023", "already has the unguarded entry reference 'in'", typeof(InvalidOperationException), null),
      ("ViaExitWithoutTarget", ".Initial(S.A).Submachine<M>(S.A, s => s.ViaExit(\"out\", x => x.When(static _ => true)))", "SM023", "exit point 'out' has no target", typeof(InvalidOperationException), null),
      ("AliasTarget", ".Initial(S.A).State(S.A).On<Go>().GoTo(S.Alias).Done().Done().Final(S.B)", "SM023", "targets 'Alias', which is not a declared state", null, null)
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
    foreach ((string name, string chain, string id, string message, Type? failureType, string? builderMessage) in cases)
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
        Exception exception = Should.Throw<Exception>(() => build(), chain);
        exception.GetType().ShouldBe(failureType, chain);
        exception.Message.ShouldContain(builderMessage ?? message, customMessage: name);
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
