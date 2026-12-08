#region Purpose
// In-process driver: runs ClassModelGenerator over a source string and returns what it produced.
#endregion

#region Design
// ExamplePartialRelativePath:
// The hand-written PostCore body of the ledger's Post() operation (task 004).
//
// LoadedAssemblies:
// The default context refuses a second LoadFromStream of the same assembly name.
//
// Run:
// Runs the generator over source and any hand-written partials, such as an operation's NameCore
// body.
#endregion

using System.Collections.Immutable;
using System.Reflection;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using TimeWarp.Ramani.Classes;
using TimeWarp.Ramani.Classes.Generators;

namespace TimeWarp.Ramani.Classes.Tests;

internal sealed record ClassModelGeneratorRun
(
  GeneratorDriverRunResult GeneratorDriverRunResult,
  ImmutableArray<Diagnostic> GeneratorDiagnostics,
  ImmutableArray<Diagnostic> CompilationDiagnostics,
  Compilation Compilation
)
{
  public ImmutableArray<GeneratedSourceResult> GeneratedSources => GeneratorDriverRunResult.Results.Single().GeneratedSources;

  public Exception? Exception => GeneratorDriverRunResult.Results.Single().Exception;

  public string[] GeneratorDiagnosticIds => GeneratorDiagnostics.Select(static diagnostic => diagnostic.Id).ToArray();
}

internal static class ClassModelGeneratorDriver
{
  public const string ExampleRelativePath = "tests/timewarp-ramani-classes-tests/examples/ledger-model.cs";

  public const string ExamplePartialRelativePath = "tests/timewarp-ramani-classes-tests/examples/journal-entry.cs";

  private static readonly Dictionary<Compilation, Assembly> LoadedAssemblies = [];

  public static ClassModelGeneratorRun RunExample()
  {
    string root = FindRepoRoot();
    string path = Path.Combine(root, ExampleRelativePath);
    string partialPath = Path.Combine(root, ExamplePartialRelativePath);
    return Run(File.ReadAllText(path), path, File.ReadAllText(partialPath));
  }

  public static ClassModelGeneratorRun Run(string source, string filePath = "", params string[] partials)
  {
    const string GlobalUsings = """
      global using System;
      global using TimeWarp.Ramani.Classes;
      """;
    CSharpParseOptions cSharpParseOptions = new(LanguageVersion.Latest);
    SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source, cSharpParseOptions, filePath);
    SyntaxTree usingsSyntaxTree = CSharpSyntaxTree.ParseText(GlobalUsings, cSharpParseOptions, "global-usings.cs");
    IEnumerable<SyntaxTree> partialTrees = partials.Select
    (
      (partial, index) => CSharpSyntaxTree.ParseText(partial, cSharpParseOptions, "partial-" + index.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".cs")
    );

    HashSet<string> paths = new(StringComparer.Ordinal);
    string trustedAssemblies = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;
    foreach (string trusted in trustedAssemblies.Split(Path.PathSeparator))
    {
      paths.Add(trusted);
    }

    paths.Add(typeof(ClassModel).Assembly.Location);
    paths.Add(typeof(TimeWarp.Builder.IBuilder<>).Assembly.Location);

    CSharpCompilation cSharpCompilation = CSharpCompilation.Create
    (
      assemblyName: "ClassModelGeneratorTestInput_" + Guid.NewGuid().ToString("N"),
      syntaxTrees: [syntaxTree, usingsSyntaxTree, .. partialTrees],
      references: paths.Select(static path => MetadataReference.CreateFromFile(path)),
      options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)
    );

    GeneratorDriver generatorDriver = CSharpGeneratorDriver.Create
    (
      generators: [new ClassModelGenerator().AsSourceGenerator()],
      parseOptions: cSharpParseOptions
    );
    generatorDriver = generatorDriver.RunGeneratorsAndUpdateCompilation(cSharpCompilation, out Compilation outputCompilation, out ImmutableArray<Diagnostic> generatorDiagnostics);
    return new ClassModelGeneratorRun(generatorDriver.GetRunResult(), generatorDiagnostics, outputCompilation.GetDiagnostics(), outputCompilation);
  }

  public static int Invoke(ClassModelGeneratorRun classModelGeneratorRun, string typeName, string methodName)
  {
    if (!LoadedAssemblies.TryGetValue(classModelGeneratorRun.Compilation, out Assembly? assembly))
    {
      using MemoryStream peMemoryStream = new();
      EmitResult emitResult = classModelGeneratorRun.Compilation.Emit(peMemoryStream);
      if (!emitResult.Success)
      {
        throw new InvalidOperationException(string.Join('\n', emitResult.Diagnostics));
      }

      peMemoryStream.Position = 0;
      assembly = AssemblyLoadContext.Default.LoadFromStream(peMemoryStream);
      LoadedAssemblies[classModelGeneratorRun.Compilation] = assembly;
    }

    Type type = assembly.GetType(typeName) ?? throw new InvalidOperationException("Missing type '" + typeName + "'.");
    MethodInfo methodInfo = type.GetMethod(methodName) ?? throw new InvalidOperationException("Missing method '" + methodName + "'.");
    object? result = methodInfo.Invoke(null, null);
    return (int)result!;
  }

  private static string FindRepoRoot()
  {
    foreach (string start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
    {
      for (DirectoryInfo? directoryInfo = new(start); directoryInfo is not null; directoryInfo = directoryInfo.Parent)
      {
        if (File.Exists(Path.Combine(directoryInfo.FullName, "timewarp-ramani.slnx")))
        {
          return directoryInfo.FullName;
        }
      }
    }

    throw new InvalidOperationException("Could not find timewarp-ramani.slnx above the test output or the working directory.");
  }
}
