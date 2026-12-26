#region Purpose
// The source TimeWarp.Ramani.Classes.Generators.Sources ships compiles on its own, as a consumer generator compiles it.
#endregion
#region Design
// The file set mirrors shared-reader.props: every .cs under the Sources project (bin and obj excluded) plus
// csharp-names.cs, class-members.cs and model-types.cs from the runtime project. The compilation references only the shared
// framework and Microsoft.CodeAnalysis, with no global usings of its own, so a file that leans on an emitter
// type or on a using the package does not ship fails here. ClassModelGenerator compiles the same files, but
// with the emitters beside them, so its build alone does not prove that. Warnings fail the test too, except
// CS1701 and CS1702 (reference version unification), which the .NET SDK suppresses in every project.
//
// SdkSuppressed:
// The ids the SDK's default NoWarn suppresses.
//
// Compile:
// Compiles the shipped files into a library the way a consumer generator would.
//
// ShippedFiles:
// The paths the package ships, from the repository root.
#endregion

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace TimeWarp.Ramani.Classes.Tests;

[TestTag("Generator")]
public class ClassModelReaderSources_Given_
{
  private static readonly Dictionary<string, ReportDiagnostic> SdkSuppressed = new(StringComparer.Ordinal)
  {
    ["CS1701"] = ReportDiagnostic.Suppress,
    ["CS1702"] = ReportDiagnostic.Suppress,
  };

  [ModuleInitializer]
  internal static void Register() => RegisterTests<ClassModelReaderSources_Given_>();

  public static async Task ShippedSource_Should_CompileWithoutTheGenerator()
  {
    CSharpCompilation cSharpCompilation = Compile();

    ImmutableArray<Diagnostic> diagnostics = cSharpCompilation.GetDiagnostics();
    diagnostics.Where(static diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning).ShouldBeEmpty();
    cSharpCompilation.GetTypeByMetadataName("TimeWarp.Ramani.Classes.Generators.ClassModelChainLocator").ShouldNotBeNull();
    cSharpCompilation.GetTypeByMetadataName("TimeWarp.Ramani.Classes.Generators.ClassModelResolver").ShouldNotBeNull();
    cSharpCompilation.GetTypeByMetadataName("TimeWarp.Ramani.Classes.Generators.ClassModelStereotype").ShouldNotBeNull();
    cSharpCompilation.GetTypeByMetadataName("TimeWarp.Ramani.Classes.Generators.ClassModelEmitter").ShouldBeNull();
    cSharpCompilation.GetTypeByMetadataName("TimeWarp.Ramani.Classes.Generators.ClassModelGenerator").ShouldBeNull();
    await Task.CompletedTask;
  }

  public static async Task ShippedTypes_Should_AllBeInternal()
  {
    CSharpCompilation cSharpCompilation = Compile();

    List<string> publicTypeNames = [];
    Stack<INamespaceOrTypeSymbol> pending = new();
    pending.Push(cSharpCompilation.Assembly.GlobalNamespace);
    while (pending.Count > 0)
    {
      foreach (ISymbol symbol in pending.Pop().GetMembers())
      {
        if (symbol is INamespaceSymbol namespaceSymbol)
        {
          pending.Push(namespaceSymbol);
        }
        else if (symbol is INamedTypeSymbol namedTypeSymbol && !namedTypeSymbol.IsImplicitlyDeclared)
        {
          if (namedTypeSymbol.DeclaredAccessibility == Accessibility.Public && namedTypeSymbol.ContainingType is null)
          {
            publicTypeNames.Add(namedTypeSymbol.ToDisplayString());
          }
        }
      }
    }

    publicTypeNames.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  private static CSharpCompilation Compile()
  {
    string root = ClassModelGeneratorDriver.FindRepoRoot();
    CSharpParseOptions cSharpParseOptions = new(LanguageVersion.Latest);
    IEnumerable<SyntaxTree> syntaxTrees = ShippedFiles(root)
      .Select(path => CSharpSyntaxTree.ParseText(File.ReadAllText(path), cSharpParseOptions, path));

    string frameworkDirectory = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
    HashSet<string> paths = new(StringComparer.Ordinal);
    string trustedAssemblies = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;
    foreach (string trusted in trustedAssemblies.Split(Path.PathSeparator))
    {
      if (string.Equals(Path.GetDirectoryName(trusted), frameworkDirectory, StringComparison.Ordinal))
      {
        paths.Add(trusted);
      }
    }

    paths.Add(typeof(Compilation).Assembly.Location);
    paths.Add(typeof(CSharpCompilation).Assembly.Location);

    return CSharpCompilation.Create
    (
      assemblyName: "ConsumerGenerator_" + Guid.NewGuid().ToString("N"),
      syntaxTrees: syntaxTrees,
      references: paths.Select(static path => MetadataReference.CreateFromFile(path)),
      options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)
        .WithSpecificDiagnosticOptions(SdkSuppressed)
    );
  }

  private static IEnumerable<string> ShippedFiles(string root)
  {
    string sourcesDirectory = Path.Combine(root, "source", "timewarp-ramani-classes-generators-sources");
    string binDirectory = Path.Combine(sourcesDirectory, "bin") + Path.DirectorySeparatorChar;
    string objDirectory = Path.Combine(sourcesDirectory, "obj") + Path.DirectorySeparatorChar;
    foreach (string path in Directory.GetFiles(sourcesDirectory, "*.cs", SearchOption.AllDirectories))
    {
      if (!path.StartsWith(binDirectory, StringComparison.Ordinal) && !path.StartsWith(objDirectory, StringComparison.Ordinal))
      {
        yield return path;
      }
    }

    yield return Path.Combine(root, "source", "timewarp-ramani-classes", "csharp-names.cs");
    yield return Path.Combine(root, "source", "timewarp-ramani-classes", "class-members.cs");
    yield return Path.Combine(root, "source", "timewarp-ramani-classes", "model-types.cs");
  }
}
