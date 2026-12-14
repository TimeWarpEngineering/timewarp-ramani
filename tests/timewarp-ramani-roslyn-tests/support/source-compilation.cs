#region Purpose
// Builds the in-memory compilations the reader tests read: example files from the repository, or inline source.
#endregion
#region Design
// ReferencesLazy are the test host's trusted platform assemblies, which hold the framework and every Ramani runtime
// assembly this project references, so a chain binds as it does in a real build. Example files are read from the
// repository (found by walking up to timewarp-ramani.slnx), so the reader sees the same text the other test
// projects build. A file's path is kept on its syntax tree, so spans name it. Every source gets the implicit
// usings a net11.0 project has. The class-model generator does not run here, so a chain that names a generated
// record (Instance<T>, Operation<T>) binds with an error type, which is the case the static reader is for.
#endregion

namespace TimeWarp.Ramani.Roslyn.Tests;

internal static class SourceCompilation
{
  private const string ImplicitUsings = "global using System; global using System.Collections.Generic; global using System.Linq; global using System.Threading.Tasks;";

  private static readonly Lazy<IReadOnlyList<MetadataReference>> ReferencesLazy = new(LoadReferences);

  public static string RepositoryRoot { get; } = FindRepositoryRoot();

  public static string PathOf(string repositoryRelativePath) => Path.Combine(RepositoryRoot, repositoryRelativePath);

  public static CSharpCompilation FromFiles(params string[] repositoryRelativePaths) =>
    Create(repositoryRelativePaths.Select(static path => (PathOf(path), File.ReadAllText(PathOf(path)))));

  public static CSharpCompilation FromSource(string source, string filePath = "inline.cs") => Create([(filePath, source)]);

  public static IReadOnlyList<RamaniModelReading> Read(CSharpCompilation cSharpCompilation) => RamaniModelReader.Read(cSharpCompilation);

  public static int LineOf(string filePath, string text)
  {
    string[] lines = File.Exists(filePath) ? File.ReadAllLines(filePath) : [];
    return Array.FindIndex(lines, line => line.Contains(text, StringComparison.Ordinal)) + 1;
  }

  public static int LineOfSource(string source, string text)
  {
    string[] lines = source.Split('\n');
    return Array.FindIndex(lines, line => line.Contains(text, StringComparison.Ordinal)) + 1;
  }

  private static CSharpCompilation Create(IEnumerable<(string FilePath, string Text)> sources)
  {
    CSharpParseOptions cSharpParseOptions = new(LanguageVersion.Preview);
    List<SyntaxTree> syntaxTrees = [CSharpSyntaxTree.ParseText(ImplicitUsings, cSharpParseOptions, "implicit-usings.cs")];
    syntaxTrees.AddRange(sources.Select(source => CSharpSyntaxTree.ParseText(source.Text, cSharpParseOptions, source.FilePath)));
    return CSharpCompilation.Create
    (
      "ReaderTarget",
      syntaxTrees,
      ReferencesLazy.Value,
      new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)
    );
  }

  private static List<MetadataReference> LoadReferences()
  {
    string trustedPlatformAssemblies = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string ?? string.Empty;
    return
    [
      .. trustedPlatformAssemblies
        .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
        .Where(static path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
        .Select(static path => MetadataReference.CreateFromFile(path)),
    ];
  }

  private static string FindRepositoryRoot()
  {
    for (DirectoryInfo? directoryInfo = new(AppContext.BaseDirectory); directoryInfo is not null; directoryInfo = directoryInfo.Parent)
    {
      if (File.Exists(Path.Combine(directoryInfo.FullName, "timewarp-ramani.slnx")))
      {
        return directoryInfo.FullName;
      }
    }

    throw new InvalidOperationException("The repository root (timewarp-ramani.slnx) is not above " + AppContext.BaseDirectory);
  }
}
