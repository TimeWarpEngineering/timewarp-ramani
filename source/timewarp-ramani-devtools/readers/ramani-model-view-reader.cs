#region Purpose
// Draw each Model.Named view independently, using the linked machine when it is in this file.
#endregion
#region Design
// ReadUnified supplies the projected writers and view-local diagnostics. Partial resolution lets
// unrelated views draw even when a machine lives elsewhere. A missing contribution can hide all
// view declarations, in which case the root itself carries the error.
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
    foreach (UnifiedModelReading unifiedModelReading in RamaniModelReader.ReadUnified(cSharpCompilation).Models)
    {
      if (unifiedModelReading.Views.Count == 0 && unifiedModelReading.HasErrors)
      {
        int line = unifiedModelReading.RamaniSourceSpan.StartLine;
        readings.Add(new ModelReading
        (
          DiagramKind, unifiedModelReading.Name, line, null, null,
          [.. unifiedModelReading.Diagnostics.Select(ramaniReadDiagnostic => ToDiagramDiagnostic(sourceFile, ramaniReadDiagnostic, line))],
          ImmutableDictionary<string, string>.Empty
        ));
      }

      foreach (ModelViewReading modelViewReading in unifiedModelReading.Views)
      {
        readings.Add(ToModelReading(sourceFile, modelViewReading, $"{unifiedModelReading.Name} — {modelViewReading.Name}"));
      }
    }

    return readings;
  }
}
