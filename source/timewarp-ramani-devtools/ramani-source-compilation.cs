#region Purpose
// Builds the in-memory Compilation a Ramani reader needs from one DevTools SourceFile.
#endregion
#region Design
// The Diagrams contract hands a reader one file's syntax tree and nothing else: it never compiles or restores the
// repository. TimeWarp.Ramani.Roslyn finds a chain by binding its root call (`Machine.Named`), so the compilation
// holds that one tree plus the references a Ramani chain binds against: the framework and the Ramani assemblies
// this provider ships with. The repository's own other files are not in it.
//
// A state machine's TState must bind to an enum, and its signals to types, or the generator's locator cannot read
// the chain. A repository usually declares those in another file (the state enum next to the signals, in a
// contracts project). So when a type name inside a Machine.Named chain does not bind (CS0246, or CS0103 on the
// receiver of a member access such as `DoorState.Closed`; a missing method such as `NameOf()` is left alone), a third tree
// stubs it from syntax alone: a name used as a TState type argument becomes an enum whose members are every
// `Name.Member` the file writes, in order; any other missing name becomes an empty class that implements ISignal.
// The stubs are in the global namespace, so they bind from any namespace the file declares. Class, use case,
// interaction, package and object chains get no stubs: their readers already read through error types.
//
// A second tree adds the usings a net11.0 project with Ramani usually has (implicit usings and the Ramani
// namespaces), because a repository often puts them in a global usings file this compilation does not see.
//
// References are built once per process. The framework set is the trusted platform assemblies in the directory
// that holds System.Private.CoreLib. The Ramani set starts at the assembly of each model root (Machine,
// ClassModel, UseCaseModel, Interaction, PackageModel, Model) and follows their references outside the framework. An
// assembly with no file on disk (a single-file host) is skipped.
//
// Create:
// The compilation for sourceFile: its tree first, the usings tree second, and the stub tree when one is needed.
#endregion

namespace TimeWarp.Ramani.DevTools;

internal static class RamaniSourceCompilation
{
  private const string UsingsText =
    "global using System; global using System.Collections.Generic; global using System.Linq; " +
    "global using System.IO; global using System.Net.Http; global using System.Threading; global using System.Threading.Tasks; " +
    "global using TimeWarp.Ramani; global using TimeWarp.Ramani.Classes; global using TimeWarp.Ramani.UseCases; " +
    "global using TimeWarp.Ramani.Interactions; global using TimeWarp.Ramani.Packages; global using TimeWarp.Ramani.Models;";

  private static readonly Lazy<ImmutableArray<MetadataReference>> ReferencesLazy = new(LoadReferences);

  public static CSharpCompilation Create(SourceFile sourceFile)
  {
    ArgumentNullException.ThrowIfNull(sourceFile);
    CSharpParseOptions cSharpParseOptions = (CSharpParseOptions)sourceFile.SyntaxTree.Options;
    SyntaxTree usingsSyntaxTree = CSharpSyntaxTree.ParseText(UsingsText, cSharpParseOptions, "ramani-devtools-usings.cs");
    CSharpCompilation cSharpCompilation = CSharpCompilation.Create
    (
      "RamaniDiagramSource",
      [sourceFile.SyntaxTree, usingsSyntaxTree],
      ReferencesLazy.Value,
      new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)
    );
    string stubText = MachineStubText(cSharpCompilation, sourceFile.SyntaxTree);
    return stubText.Length == 0
      ? cSharpCompilation
      : cSharpCompilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText(stubText, cSharpParseOptions, "ramani-devtools-stubs.cs"));
  }

  private static string MachineStubText(CSharpCompilation cSharpCompilation, SyntaxTree syntaxTree)
  {
    SyntaxNode rootSyntaxNode = syntaxTree.GetRoot();
    List<SyntaxNode> machineChainSyntaxNodes = [];
    HashSet<string> stateTypeNames = new(StringComparer.Ordinal);
    foreach (GenericNameSyntax genericNameSyntax in rootSyntaxNode.DescendantNodes().OfType<GenericNameSyntax>())
    {
      if (genericNameSyntax is not { Identifier.ValueText: "Named", TypeArgumentList.Arguments.Count: 2 }
        || genericNameSyntax.Parent is not MemberAccessExpressionSyntax { Expression: var receiverExpressionSyntax }
        || receiverExpressionSyntax is not (IdentifierNameSyntax { Identifier.ValueText: "Machine" } or MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Machine" }))
      {
        continue;
      }

      if (genericNameSyntax.TypeArgumentList.Arguments[0] is IdentifierNameSyntax stateIdentifierNameSyntax)
      {
        stateTypeNames.Add(stateIdentifierNameSyntax.Identifier.ValueText);
      }

      SyntaxNode chainSyntaxNode = genericNameSyntax.Parent;
      while (chainSyntaxNode.Parent is InvocationExpressionSyntax or MemberAccessExpressionSyntax)
      {
        chainSyntaxNode = chainSyntaxNode.Parent;
      }

      machineChainSyntaxNodes.Add(chainSyntaxNode);
    }

    if (machineChainSyntaxNodes.Count == 0)
    {
      return string.Empty;
    }

    List<string> missingNames = [];
    foreach (Diagnostic diagnostic in cSharpCompilation.GetSemanticModel(syntaxTree).GetDiagnostics())
    {
      if (diagnostic.Id is not ("CS0246" or "CS0103")
        || !machineChainSyntaxNodes.Any(chainSyntaxNode => chainSyntaxNode.Span.Contains(diagnostic.Location.SourceSpan)))
      {
        continue;
      }

      SyntaxToken nameSyntaxToken = rootSyntaxNode.FindToken(diagnostic.Location.SourceSpan.Start);
      bool isTypeName = diagnostic.Id == "CS0246"
        || (nameSyntaxToken.Parent is IdentifierNameSyntax identifierNameSyntax
          && identifierNameSyntax.Parent is MemberAccessExpressionSyntax memberAccessExpressionSyntax
          && memberAccessExpressionSyntax.Expression == identifierNameSyntax);
      string name = nameSyntaxToken.ValueText;
      if (isTypeName && SyntaxFacts.IsValidIdentifier(name) && !missingNames.Contains(name, StringComparer.Ordinal))
      {
        missingNames.Add(name);
      }
    }

    StringBuilder stubStringBuilder = new();
    foreach (string name in missingNames)
    {
      if (stateTypeNames.Contains(name))
      {
        IEnumerable<string> memberNames = rootSyntaxNode.DescendantNodes()
          .OfType<MemberAccessExpressionSyntax>()
          .Where(memberAccessExpressionSyntax => memberAccessExpressionSyntax.Expression is IdentifierNameSyntax identifierNameSyntax && identifierNameSyntax.Identifier.ValueText == name)
          .Select(static memberAccessExpressionSyntax => memberAccessExpressionSyntax.Name.Identifier.ValueText)
          .Distinct(StringComparer.Ordinal);
        stubStringBuilder.Append("public enum ").Append(name).Append(" { ").AppendJoin(", ", memberNames).AppendLine(" }");
      }
      else
      {
        stubStringBuilder.Append("public sealed class ").Append(name).AppendLine(" : global::TimeWarp.Ramani.ISignal { }");
      }
    }

    return stubStringBuilder.ToString();
  }

  private static ImmutableArray<MetadataReference> LoadReferences()
  {
    string frameworkDirectory = Path.GetDirectoryName(typeof(object).Assembly.Location) ?? string.Empty;
    Dictionary<string, string> trustedPaths = new(StringComparer.OrdinalIgnoreCase);
    string trustedPlatformAssemblies = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string ?? string.Empty;
    foreach (string path in trustedPlatformAssemblies.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
    {
      if (path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
      {
        trustedPaths.TryAdd(Path.GetFileNameWithoutExtension(path), path);
      }
    }

    HashSet<string> paths = new(StringComparer.OrdinalIgnoreCase);
    foreach (string path in trustedPaths.Values)
    {
      if (frameworkDirectory.Length > 0 && string.Equals(Path.GetDirectoryName(path), frameworkDirectory, StringComparison.OrdinalIgnoreCase))
      {
        paths.Add(path);
      }
    }

    HashSet<string> visited = new(StringComparer.OrdinalIgnoreCase);
    Queue<Assembly> pending = new
    (
      [
        typeof(TimeWarp.Ramani.Machine).Assembly,
        typeof(TimeWarp.Ramani.Classes.ClassModel).Assembly,
        typeof(TimeWarp.Ramani.UseCases.UseCaseModel).Assembly,
        typeof(TimeWarp.Ramani.Interactions.Interaction).Assembly,
        typeof(TimeWarp.Ramani.Packages.PackageModel).Assembly,
        typeof(TimeWarp.Ramani.Models.Model).Assembly,
      ]
    );
    while (pending.TryDequeue(out Assembly? assembly))
    {
      if (assembly.GetName().Name is not string name || !visited.Add(name))
      {
        continue;
      }

      string location = assembly.Location;
      if (location.Length == 0 && trustedPaths.TryGetValue(name, out string? trustedPath))
      {
        location = trustedPath;
      }

      if (location.Length == 0 || string.Equals(Path.GetDirectoryName(location), frameworkDirectory, StringComparison.OrdinalIgnoreCase))
      {
        continue;
      }

      paths.Add(location);
      foreach (AssemblyName referencedAssemblyName in assembly.GetReferencedAssemblies())
      {
        if (referencedAssemblyName.Name is string referencedName && !visited.Contains(referencedName) && trustedPaths.TryGetValue(referencedName, out string? referencedPath)
          && !string.Equals(Path.GetDirectoryName(referencedPath), frameworkDirectory, StringComparison.OrdinalIgnoreCase))
        {
          pending.Enqueue(Assembly.Load(referencedAssemblyName));
        }
      }
    }

    return [.. paths.Order(StringComparer.Ordinal).Select(static path => (MetadataReference)MetadataReference.CreateFromFile(path))];
  }
}
