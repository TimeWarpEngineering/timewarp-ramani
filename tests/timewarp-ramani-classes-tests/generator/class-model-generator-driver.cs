#region Purpose
// In-process driver: runs ClassModelGenerator over a source string and returns what it produced.
#endregion

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using TimeWarp.Ramani.Classes;
using TimeWarp.Ramani.Classes.Generators;

namespace TimeWarp.Ramani.Classes.Tests;

internal sealed record ClassModelGeneratorRun
(
  GeneratorDriverRunResult RunResult,
  ImmutableArray<Diagnostic> GeneratorDiagnostics,
  ImmutableArray<Diagnostic> CompilationDiagnostics
)
{
  public ImmutableArray<GeneratedSourceResult> GeneratedSources => RunResult.Results.Single().GeneratedSources;

  public Exception? Exception => RunResult.Results.Single().Exception;

  public string[] GeneratorDiagnosticIds => GeneratorDiagnostics.Select(static diagnostic => diagnostic.Id).ToArray();
}

internal static class ClassModelGeneratorDriver
{
  public const string ExampleRelativePath = "tests/timewarp-ramani-classes-tests/examples/ledger-model.cs";

  public static ClassModelGeneratorRun RunExample()
  {
    string path = Path.Combine(FindRepoRoot(), ExampleRelativePath);
    return Run(File.ReadAllText(path), path);
  }

  public static ClassModelGeneratorRun Run(string source, string filePath = "")
  {
    const string GlobalUsings = """
      global using System;
      global using TimeWarp.Ramani.Classes;
      """;
    CSharpParseOptions parseOptions = new(LanguageVersion.Latest);
    SyntaxTree tree = CSharpSyntaxTree.ParseText(source, parseOptions, filePath);
    SyntaxTree usings = CSharpSyntaxTree.ParseText(GlobalUsings, parseOptions, "global-usings.cs");

    HashSet<string> paths = new(StringComparer.Ordinal);
    string trustedAssemblies = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;
    foreach (string trusted in trustedAssemblies.Split(Path.PathSeparator))
    {
      paths.Add(trusted);
    }

    paths.Add(typeof(ClassModel).Assembly.Location);
    paths.Add(typeof(TimeWarp.Builder.IBuilder<>).Assembly.Location);

    CSharpCompilation compilation = CSharpCompilation.Create
    (
      assemblyName: "ClassModelGeneratorTestInput",
      syntaxTrees: [tree, usings],
      references: paths.Select(static path => MetadataReference.CreateFromFile(path)),
      options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)
    );

    GeneratorDriver driver = CSharpGeneratorDriver.Create
    (
      generators: [new ClassModelGenerator().AsSourceGenerator()],
      parseOptions: parseOptions
    );
    driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation output, out ImmutableArray<Diagnostic> generatorDiagnostics);
    return new ClassModelGeneratorRun(driver.GetRunResult(), generatorDiagnostics, output.GetDiagnostics());
  }

  private static string FindRepoRoot()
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
}
