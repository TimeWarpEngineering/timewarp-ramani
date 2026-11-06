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
  public static bool IsPotentialMatch(SyntaxNode node, CancellationToken cancellationToken)
  {
    _ = cancellationToken;
    return node is InvocationExpressionSyntax
    {
      Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Build" },
      ArgumentList.Arguments.Count: 0,
    };
  }

  public static ClassModelExtraction? Extract(GeneratorSyntaxContext context, CancellationToken cancellationToken)
  {
    InvocationExpressionSyntax build = (InvocationExpressionSyntax)context.Node;
    SemanticModel semanticModel = context.SemanticModel;
    SymbolInfo buildInfo = semanticModel.GetSymbolInfo(build, cancellationToken);
    if (buildInfo.Symbol is IMethodSymbol buildMethod && !IsBuilderMethod(buildMethod, "Build"))
    {
      return null;
    }

    if (ClassModelInterpreter.FindNamed(build) is not InvocationExpressionSyntax named)
    {
      return null;
    }

    SymbolInfo namedInfo = semanticModel.GetSymbolInfo(named, cancellationToken);
    if (namedInfo.Symbol is not IMethodSymbol namedMethod
      || namedMethod.Name != "Named"
      || namedMethod.ContainingType.Name != "ClassModel"
      || namedMethod.ContainingNamespace.ToDisplayString() != "TimeWarp.Ramani.Classes")
    {
      return null;
    }

    string filePath = build.SyntaxTree.FilePath;
    int position = build.SpanStart;
    LocationInfo location = LocationInfo.From(named);
    TypeDeclarationSyntax? container = build.FirstAncestorOrSelf<TypeDeclarationSyntax>();
    if (container is null || semanticModel.GetDeclaredSymbol(container, cancellationToken) is not INamedTypeSymbol containerSymbol)
    {
      return new ClassModelExtraction
      (
        null,
        filePath,
        position,
        null,
        One(ClassModelDiagnostics.NotGenerated, location, "the chain is not inside a type")
      );
    }

    string typeKey = containerSymbol.ToDisplayString();
    string namespaceName = containerSymbol.ContainingNamespace is { IsGlobalNamespace: false } containing
      ? containing.ToDisplayString()
      : string.Empty;
    return ClassModelInterpreter.Read(build, semanticModel, namespaceName, typeKey, filePath, position, location, cancellationToken);
  }

  private static bool IsBuilderMethod(IMethodSymbol method, string name) =>
    method.Name == name
    && method.ContainingType.Name == "ClassModelBuilder"
    && method.ContainingNamespace.ToDisplayString() == "TimeWarp.Ramani.Classes";

  private static EquatableArray<DiagnosticInfo> One(DiagnosticDescriptor descriptor, LocationInfo location, string message) =>
    new(ImmutableArray.Create(DiagnosticInfo.Create(descriptor, location, message)));
}
