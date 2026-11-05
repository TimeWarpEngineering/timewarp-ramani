#region Purpose
// In-process driver: runs RamaniGenerator over a source string and returns what it produced.
#endregion
#region Design
// Pattern from timewarp-nuru/tests/timewarp-nuru-tests/generator: parse the source, reference every
// trusted platform assembly plus TimeWarp.Ramani and TimeWarp.Builder, run a CSharpGeneratorDriver.
// The result keeps the generator run result (generated sources, generator diagnostics, exceptions)
// and the compiler diagnostics of the updated compilation, so a test can assert that the generated
// code compiles together with the author's code. OutputCompilation is the updated compilation, so a
// test can read a generated constant (Constant, 063-001).
// RunExample runs the generator over a committed example file (examples/task-phase-machine.cs by
// default, examples/task-transition-machine.cs for 060-004, examples/review-loop-machine.cs for
// 060-006, or examples/worktree-gc-machine.cs and examples/human-merge-machine.cs for 060-007), the same source the test project
// compiles, so the snapshot and the trace tests cover one machine.
#endregion

namespace RamaniGeneratorTests;

internal sealed record RamaniGeneratorRun
(
  GeneratorDriverRunResult RunResult,
  ImmutableArray<Diagnostic> GeneratorDiagnostics,
  ImmutableArray<Diagnostic> CompilationDiagnostics,
  Compilation OutputCompilation
)
{
  public ImmutableArray<GeneratedSourceResult> GeneratedSources => RunResult.Results.Single().GeneratedSources;

  public Exception? Exception => RunResult.Results.Single().Exception;

  public IEnumerable<Diagnostic> Errors => CompilationDiagnostics.Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);

  public string[] GeneratorDiagnosticIds => GeneratorDiagnostics.Select(static diagnostic => diagnostic.Id).ToArray();

  // 063-001: a generated string constant, read from the updated compilation (for example a machine's Mermaid).
  public string Constant(string metadataName, string member)
  {
    INamedTypeSymbol type = OutputCompilation.GetTypeByMetadataName(metadataName).ShouldNotBeNull();
    IFieldSymbol field = type.GetMembers(member).OfType<IFieldSymbol>().ShouldHaveSingleItem();
    return field.ConstantValue.ShouldBeOfType<string>();
  }

  public Diagnostic SingleDiagnostic(string id)
  {
    Diagnostic diagnostic = GeneratorDiagnostics.ShouldHaveSingleItem();
    diagnostic.Id.ShouldBe(id);
    return diagnostic;
  }
}

internal static class RamaniGeneratorDriver
{
  public const string ExampleRelativePath = "tests/timewarp-ramani-tests/examples/task-phase-machine.cs";

  public const string TransitionExampleRelativePath = "tests/timewarp-ramani-tests/examples/task-transition-machine.cs";

  public const string ReviewLoopExampleRelativePath = "tests/timewarp-ramani-tests/examples/review-loop-machine.cs";

  public const string WorktreeGcExampleRelativePath = "tests/timewarp-ramani-tests/examples/worktree-gc-machine.cs";

  public const string HumanMergeExampleRelativePath = "tests/timewarp-ramani-tests/examples/human-merge-machine.cs";

  public const string OracleRunExampleRelativePath = "tests/timewarp-ramani-tests/examples/oracle-run-machine.cs";

  public const string StackedTaskSetExampleRelativePath = "tests/timewarp-ramani-tests/examples/stacked-task-set-machine.cs";

  public const string TaskStoresExampleRelativePath = "tests/timewarp-ramani-tests/examples/task-stores-machine.cs";

  public static RamaniGeneratorRun RunExample(string relativePath = ExampleRelativePath)
  {
    // The example compiles in this project, which supplies implicit and project-wide global usings.
    const string ProjectGlobalUsings = """
      global using System;
      global using System.Collections.Generic;
      global using System.Linq;
      global using System.Threading;
      global using System.Threading.Tasks;
      global using TimeWarp.Ramani;
      """;
    string path = Path.Combine(FindRepoRoot(), relativePath);
    return Run(File.ReadAllText(path), path, ProjectGlobalUsings);
  }

  public static string FindRepoRoot()
  {
    foreach (string start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
    {
      for (DirectoryInfo? directory = new(start); directory is not null; directory = directory.Parent)
      {
        if (File.Exists(Path.Combine(directory.FullName, "timewarp-ramani.slnx")))
        {
          return directory.FullName;
        }
      }
    }

    throw new InvalidOperationException("Could not find timewarp-ramani.slnx above the test output or the working directory.");
  }

  public static RamaniGeneratorRun Run(string source, string filePath = "", string? globalUsings = null)
  {
    CSharpParseOptions parseOptions = new(LanguageVersion.Latest);
    SyntaxTree tree = CSharpSyntaxTree.ParseText(source, parseOptions, filePath);
    SyntaxTree[] trees = globalUsings is null ? [tree] : [tree, CSharpSyntaxTree.ParseText(globalUsings, parseOptions, "global-usings.cs")];

    HashSet<string> paths = new(StringComparer.Ordinal);
    string trustedAssemblies = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;
    foreach (string path in trustedAssemblies.Split(Path.PathSeparator))
    {
      paths.Add(path);
    }

    paths.Add(typeof(Machine).Assembly.Location);
    paths.Add(typeof(TimeWarp.Builder.IBuilder<>).Assembly.Location);

    CSharpCompilation compilation = CSharpCompilation.Create
    (
      assemblyName: "RamaniGeneratorTestInput",
      syntaxTrees: trees,
      references: paths.Select(static path => MetadataReference.CreateFromFile(path)),
      options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)
    );

    GeneratorDriver driver = CSharpGeneratorDriver.Create
    (
      generators: [new RamaniGenerator().AsSourceGenerator()],
      parseOptions: parseOptions
    );
    driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation output, out ImmutableArray<Diagnostic> generatorDiagnostics);
    return new RamaniGeneratorRun(driver.GetRunResult(), generatorDiagnostics, output.GetDiagnostics(), output);
  }
}
