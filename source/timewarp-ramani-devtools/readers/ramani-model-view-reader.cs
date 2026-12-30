#region Purpose
// Draw each Model.Named view independently, using the linked machine when it is in this file.
#endregion
#region Design
// ReadUnified supplies the projected writers and view-local diagnostics. Partial resolution lets
// unrelated views draw even when a machine lives elsewhere. A missing contribution can hide all
// view declarations. Keep the root whenever there are diagnostics but no views.
// A view span covers one call. Check the root once and also the enclosing fluent chain for a
// contributed view. Match UnifiedReplay.IsContribution when recovering unbound roots.
#endregion

namespace TimeWarp.Ramani.DevTools;

public sealed class RamaniModelViewReader : RamaniDiagramModelReader
{
  public RamaniModelViewReader() : base(RamaniModelKind.Model, RamaniDiagramKinds.ModelViewDiagramKind, "Model.Named")
  {
  }

  private protected override IEnumerable<ModelReading> ReadCompilation(SourceFile sourceFile, CSharpCompilation cSharpCompilation)
  {
    List<ModelReading> readings = [];
    SemanticModel semanticModel = cSharpCompilation.GetSemanticModel(sourceFile.SyntaxTree);
    IReadOnlyList<UnifiedModelReading> models = RamaniModelReader.ReadUnified(cSharpCompilation).Models;
    foreach (UnifiedModelReading unifiedModelReading in models)
    {
      SyntaxNode rootSyntaxNode = ChainNode(sourceFile, unifiedModelReading.RamaniSourceSpan);
      DiagramDiagnostic[] rootErrors = [.. sourceFile.SyntaxErrors(rootSyntaxNode)];
      if (unifiedModelReading.Views.Count == 0 && (rootErrors.Length > 0 || unifiedModelReading.Diagnostics.Count > 0))
      {
        int line = unifiedModelReading.RamaniSourceSpan.StartLine;
        readings.Add(new ModelReading
        (
          DiagramKind, unifiedModelReading.Name, line, null, null,
          [.. rootErrors, .. unifiedModelReading.Diagnostics.Select(ramaniReadDiagnostic => ToDiagramDiagnostic(sourceFile, ramaniReadDiagnostic, line))],
          ImmutableDictionary<string, string>.Empty
        ));
      }

      foreach (ModelViewReading modelViewReading in unifiedModelReading.Views)
      {
        SyntaxNode viewSyntaxNode = ChainNode(sourceFile, modelViewReading.RamaniSourceSpan);
        IEnumerable<DiagramDiagnostic> syntaxErrors = rootSyntaxNode.Span.Contains(viewSyntaxNode.Span)
          ? rootErrors
          : rootErrors.Union(sourceFile.SyntaxErrors(OuterChain(viewSyntaxNode)));
        readings.Add(ToModelReading(sourceFile, modelViewReading, $"{unifiedModelReading.Name} — {modelViewReading.Name}", syntaxErrors));
      }
    }

    return WithUnreadChains(sourceFile, semanticModel, readings, models.Select(unifiedModelReading => unifiedModelReading.RamaniSourceSpan.Start), IsInsideContribution);

    bool IsInsideContribution(InvocationExpressionSyntax invocationExpressionSyntax) =>
      invocationExpressionSyntax.Ancestors().Any(syntaxNode =>
        syntaxNode is MethodDeclarationSyntax or LocalFunctionStatementSyntax &&
        semanticModel.GetDeclaredSymbol(syntaxNode) is IMethodSymbol { IsStatic: true, Parameters: [{ RefKind: RefKind.None } parameterSymbol] } methodSymbol &&
        methodSymbol.ReturnType.ToDisplayString() == "TimeWarp.Ramani.Models.ModelBuilder" &&
        SymbolEqualityComparer.Default.Equals(methodSymbol.ReturnType, parameterSymbol.Type));
  }
}
