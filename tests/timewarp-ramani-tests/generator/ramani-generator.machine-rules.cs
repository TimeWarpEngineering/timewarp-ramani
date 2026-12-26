#region Purpose
// Exercise the runtime builder and generator with the same chains, and track per-machine emission.
#endregion
#region Design
// Compile the same syntax trees without generated code to exercise Build independently.
// In AliasTarget, Build compares enum values while the interpreter looks up the target by spelling.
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
    public enum S { A, B, Alias = B }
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
    (string Name, string Chain, Type? Failure)[] cases =
    [
      ("MissingInitialTarget", ".Initial(S.B).State(S.A).Done()", typeof(InvalidOperationException)),
      ("DuplicateState", ".Initial(S.A).State(S.A).Done().State(S.A).Done()", typeof(InvalidOperationException)),
      ("MissingTarget", ".Initial(S.A).State(S.A).On<Go>().Done().Done()", typeof(InvalidOperationException)),
      ("TwoTargets", ".Initial(S.A).State(S.A).On<Go>().Internal().GoTo(S.A).Done().Done()", typeof(InvalidOperationException)),
      ("UndeclaredTarget", ".Initial(S.A).State(S.A).On<Go>().GoTo(S.B).Done().Done()", typeof(InvalidOperationException)),
      ("MissingHistory", ".Initial(S.A).State(S.A).On<Go>().GoToHistory(S.A).Done().Done()", typeof(InvalidOperationException)),
      ("LocalOutside", ".Initial(S.A).State(S.A).On<Go>().GoToLocal(S.B).Done().Done().Final(S.B)", typeof(InvalidOperationException)),
      ("WrongRegion", ".Initial(S.A).State(S.A, s => s.Initial(S.A).State(S.B, b => { }))", typeof(InvalidOperationException)),
      ("MissingChoice", ".Initial(S.A).State(S.A).On<Go>().GoToChoice(\"pick\").Done().Done()", typeof(InvalidOperationException)),
      ("DisconnectedChoice", ".Initial(S.A).State(S.A).Done().Choice(\"pick\").Else(S.A).Done()", typeof(InvalidOperationException)),
      ("MissingExit", ".Initial(S.A).State(S.A).On<Go>().ExitVia(\"out\").Done().Done()", typeof(InvalidOperationException)),
      ("DuplicatePoint", ".Initial(S.A).State(S.A).Done().ExitPoint(\"out\").ExitPoint(\"out\")", typeof(InvalidOperationException)),
      ("BadPointName", ".Initial(S.A).State(S.A).Done().ExitPoint(\"1bad\")", typeof(ArgumentException)),
      ("AliasTarget", ".Initial(S.A).State(S.A).On<Go>().GoTo(S.Alias).Done().Done().Final(S.B)", null)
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
    foreach ((string name, string chain, Type? failureType) in cases)
    {
      generatorDriverRunResult.Diagnostics.ShouldContain(diagnostic =>
        diagnostic.Location.SourceTree!.FilePath == name + ".cs" && diagnostic.Id == "SM023" && diagnostic.Severity == DiagnosticSeverity.Error, chain);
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
