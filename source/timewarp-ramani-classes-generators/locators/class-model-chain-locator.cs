#region Purpose
// Finds `ClassModel.Named(...).Build()` chains and hands them to the interpreter.
#endregion
#region Design
// A cheap predicate on a zero-argument Build() call, then a symbol check that the call binds to
// ClassModelBuilder.Build and the chain starts at ClassModel.Named. Unrelated Build() calls produce
// nothing. Build may also bind to nothing: an operation condition lambda names the record this chain
// generates, which the generator's input compilation does not have yet, so Class(...) fails overload
// resolution there and every later call in the chain is unbound (task 004). Named still binds, because
// it is the receiver of everything else, so that check alone identifies the chain. A chain that is not one expression from Named to Build is a run-time definition; the
// generator ignores it.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal static class ClassModelChainLocator
{
  public static bool IsPotentialMatch(SyntaxNode syntaxNode, CancellationToken cancellationToken)
  {
    _ = cancellationToken;
    return syntaxNode is InvocationExpressionSyntax
    {
      Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Build" },
      ArgumentList.Arguments.Count: 0,
    };
  }

  public static ClassModelExtraction? Extract(GeneratorSyntaxContext generatorSyntaxContext, CancellationToken cancellationToken)
  {
    InvocationExpressionSyntax buildInvocationExpressionSyntax = (InvocationExpressionSyntax)generatorSyntaxContext.Node;
    SemanticModel semanticModel = generatorSyntaxContext.SemanticModel;
    SymbolInfo buildSymbolInfo = semanticModel.GetSymbolInfo(buildInvocationExpressionSyntax, cancellationToken);
    if (buildSymbolInfo.Symbol is IMethodSymbol buildMethodSymbol && !IsBuilderMethod(buildMethodSymbol, "Build"))
    {
      return null;
    }

    if (ClassModelInterpreter.FindNamed(buildInvocationExpressionSyntax) is not InvocationExpressionSyntax namedInvocationExpressionSyntax)
    {
      return null;
    }

    SymbolInfo namedSymbolInfo = semanticModel.GetSymbolInfo(namedInvocationExpressionSyntax, cancellationToken);
    if (namedSymbolInfo.Symbol is not IMethodSymbol namedMethodSymbol
      || namedMethodSymbol.Name != "Named"
      || namedMethodSymbol.ContainingType.Name != "ClassModel"
      || namedMethodSymbol.ContainingNamespace.ToDisplayString() != "TimeWarp.Ramani.Classes")
    {
      return null;
    }

    string filePath = buildInvocationExpressionSyntax.SyntaxTree.FilePath;
    int position = buildInvocationExpressionSyntax.SpanStart;
    LocationInfo locationInfo = LocationInfo.From(namedInvocationExpressionSyntax);
    TypeDeclarationSyntax? containerTypeDeclarationSyntax = buildInvocationExpressionSyntax.FirstAncestorOrSelf<TypeDeclarationSyntax>();
    if (containerTypeDeclarationSyntax is null || semanticModel.GetDeclaredSymbol(containerTypeDeclarationSyntax, cancellationToken) is not INamedTypeSymbol containerNamedTypeSymbol)
    {
      return new ClassModelExtraction
      (
        null,
        filePath,
        position,
        null,
        One(ClassModelDiagnostics.NotGeneratedDiagnosticDescriptor, locationInfo, "the chain is not inside a type")
      );
    }

    string typeKey = containerNamedTypeSymbol.ToDisplayString();
    string namespaceName = containerNamedTypeSymbol.ContainingNamespace is { IsGlobalNamespace: false } containingNamespaceSymbol
      ? containingNamespaceSymbol.ToDisplayString()
      : string.Empty;
    return ClassModelInterpreter.Read(buildInvocationExpressionSyntax, semanticModel, namespaceName, typeKey, filePath, position, locationInfo, cancellationToken);
  }

  private static bool IsBuilderMethod(IMethodSymbol methodSymbol, string name) =>
    methodSymbol.Name == name
    && methodSymbol.ContainingType.Name == "ClassModelBuilder"
    && methodSymbol.ContainingNamespace.ToDisplayString() == "TimeWarp.Ramani.Classes";

  private static EquatableArray<DiagnosticInfo> One(DiagnosticDescriptor diagnosticDescriptor, LocationInfo locationInfo, string message) =>
    new(ImmutableArray.Create(DiagnosticInfo.Create(diagnosticDescriptor, locationInfo, message)));
}
