#region Purpose
// Draw each Model.Named view independently, using the linked machine when it is in this file.
#endregion
#region Design
// ReadUnified supplies the projected writers and view-local diagnostics. Partial resolution lets
// unrelated views draw even when a machine lives elsewhere. A missing contribution can hide all
// view declarations. Keep the root whenever there are diagnostics but no views.
// Every view shares syntax errors from the root and all contributions followed in this file.
// Only views that use a linked machine inherit syntax errors from its local chain.
// ReadUnified deliberately omits bound roots inside contributions. Recover only unbound roots.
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
      DiagramDiagnostic[] syntaxErrors = [.. unifiedModelReading.ContributionSpans
        .Prepend(unifiedModelReading.RamaniSourceSpan)
        .Where(ramaniSourceSpan => ramaniSourceSpan.FilePath == sourceFile.SyntaxTree.FilePath)
        .SelectMany(ramaniSourceSpan => sourceFile.SyntaxErrors(ChainNode(sourceFile, ramaniSourceSpan)))
        .Distinct()];
      if (unifiedModelReading.Views.Count == 0 && (syntaxErrors.Length > 0 || unifiedModelReading.Diagnostics.Count > 0))
      {
        int line = unifiedModelReading.RamaniSourceSpan.StartLine;
        readings.Add(new ModelReading
        (
          DiagramKind, unifiedModelReading.Name, line, null, null,
          [.. syntaxErrors, .. unifiedModelReading.Diagnostics.Select(ramaniReadDiagnostic => ToDiagramDiagnostic(sourceFile, ramaniReadDiagnostic, line))],
          ImmutableDictionary<string, string>.Empty
        ));
      }

      foreach (ModelViewReading modelViewReading in unifiedModelReading.Views)
      {
        IEnumerable<DiagramDiagnostic> viewErrors = syntaxErrors;
        if (modelViewReading.LinkedMachineRamaniSourceSpan is { } machineRamaniSourceSpan && machineRamaniSourceSpan.FilePath == sourceFile.SyntaxTree.FilePath)
        {
          viewErrors = syntaxErrors.Union(sourceFile.SyntaxErrors(ChainNode(sourceFile, machineRamaniSourceSpan)));
        }

        readings.Add(ToModelReading(sourceFile, modelViewReading, $"{unifiedModelReading.Name} — {modelViewReading.Name}", viewErrors));
      }
    }

    return WithUnreadChains(sourceFile, semanticModel, readings, models.Select(unifiedModelReading => unifiedModelReading.RamaniSourceSpan.Start),
      rootInvocationExpressionSyntax => RamaniModelReader.IsModelRoot(rootInvocationExpressionSyntax, semanticModel));
  }
}
