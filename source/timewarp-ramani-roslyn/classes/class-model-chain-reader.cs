#region Purpose
// Reads one ClassModel.Named(...)...Build() chain with the class-model generator's own interpreter and resolver,
// and replays the result into a run-time ClassModelDefinition.
#endregion
#region Design
// The interpreter is the source the TimeWarp.Ramani.Classes.Generators.Sources package ships, linked into this
// assembly, so a chain reads here exactly as the generator reads it. The generator's locator needs a
// GeneratorSyntaxContext, which only a generator driver can make, so the same check (Named binds to
// TimeWarp.Ramani.Classes.ClassModel, Build to ClassModelBuilder or to nothing) is repeated here and the
// interpreter is called directly. A chain outside a type is read under a type key made from its file and
// position. ClassModelResolver validates the model (CM rules), and each DiagnosticInfo becomes a Roslyn
// Diagnostic through ClassModelDiagnostics.Create, so ids, severities and messages are the build's.
// The definition is null when the model has an error, or when the run-time builder refuses the replay.
#endregion

namespace TimeWarp.Ramani.Roslyn;

internal sealed record ClassModelChainResult
(
  string Name,
  ClassModelModel? ClassModelModel,
  ClassModelDefinition? ClassModelDefinition,
  IReadOnlyList<RamaniReadDiagnostic> Diagnostics
);

internal static class ClassModelChainReader
{
  public static ClassModelChainResult? Read(InvocationExpressionSyntax buildInvocationExpressionSyntax, SemanticModel semanticModel, CancellationToken cancellationToken)
  {
    SymbolInfo buildSymbolInfo = semanticModel.GetSymbolInfo(buildInvocationExpressionSyntax, cancellationToken);
    if (buildSymbolInfo.Symbol is IMethodSymbol buildMethodSymbol && !IsClassModelType(buildMethodSymbol.ContainingType, "ClassModelBuilder"))
    {
      return null;
    }

    if (ClassModelInterpreter.FindNamed(buildInvocationExpressionSyntax) is not InvocationExpressionSyntax namedInvocationExpressionSyntax
      || semanticModel.GetSymbolInfo(namedInvocationExpressionSyntax, cancellationToken).Symbol is not IMethodSymbol { Name: "Named" } namedMethodSymbol
      || !IsClassModelType(namedMethodSymbol.ContainingType, "ClassModel"))
    {
      return null;
    }

    string filePath = buildInvocationExpressionSyntax.SyntaxTree.FilePath;
    int position = buildInvocationExpressionSyntax.SpanStart;
    TypeDeclarationSyntax? containerTypeDeclarationSyntax = buildInvocationExpressionSyntax.FirstAncestorOrSelf<TypeDeclarationSyntax>();
    INamedTypeSymbol? containerNamedTypeSymbol = containerTypeDeclarationSyntax is null
      ? null
      : semanticModel.GetDeclaredSymbol(containerTypeDeclarationSyntax, cancellationToken) as INamedTypeSymbol;
    string typeKey = containerNamedTypeSymbol?.ToDisplayString() ?? filePath + ":" + position.ToString(CultureInfo.InvariantCulture);
    string namespaceName = containerNamedTypeSymbol?.ContainingNamespace is { IsGlobalNamespace: false } containingNamespaceSymbol
      ? containingNamespaceSymbol.ToDisplayString()
      : string.Empty;
    ClassModelExtraction classModelExtraction = ClassModelInterpreter.Read
    (
      buildInvocationExpressionSyntax,
      semanticModel,
      namespaceName,
      typeKey,
      filePath,
      position,
      TimeWarp.Ramani.Classes.Generators.LocationInfo.From(namedInvocationExpressionSyntax),
      cancellationToken
    );
    ClassModelResult classModelResult = ClassModelResolver.Resolve([classModelExtraction])[0];
    List<RamaniReadDiagnostic> diagnostics =
    [
      .. classModelResult.DiagnosticsEquatableArray.Select(diagnosticInfo => ReaderDiagnostics.FromRoslyn(ClassModelDiagnostics.Create(diagnosticInfo, semanticModel.Compilation))),
    ];
    ClassModelModel? classModelModel = classModelResult.ClassModelModel;
    string name = classModelExtraction.ClassModelModel?.Name ?? NameOf(namedInvocationExpressionSyntax);
    ClassModelDefinition? classModelDefinition = null;
    if (classModelModel is not null)
    {
      try
      {
        classModelDefinition = ClassModelConversion.ToDefinition(classModelModel);
      }
      catch (InvalidOperationException invalidOperationException)
      {
        diagnostics.AddRange(ReaderDiagnostics.FromBuilder(invalidOperationException, RamaniSourceSpan.From(buildInvocationExpressionSyntax)));
      }
      catch (ArgumentException argumentException)
      {
        diagnostics.AddRange(ReaderDiagnostics.FromBuilder(argumentException, RamaniSourceSpan.From(buildInvocationExpressionSyntax)));
      }
    }

    return new ClassModelChainResult(name, classModelModel, classModelDefinition, diagnostics);
  }

  private static string NameOf(InvocationExpressionSyntax namedInvocationExpressionSyntax) =>
    namedInvocationExpressionSyntax.ArgumentList.Arguments.Count > 0 ? namedInvocationExpressionSyntax.ArgumentList.Arguments[0].Expression.ToString() : "?";

  private static bool IsClassModelType(INamedTypeSymbol? namedTypeSymbol, string name) =>
    namedTypeSymbol is not null
    && namedTypeSymbol.Name == name
    && namedTypeSymbol.ContainingNamespace.ToDisplayString() == "TimeWarp.Ramani.Classes";
}
