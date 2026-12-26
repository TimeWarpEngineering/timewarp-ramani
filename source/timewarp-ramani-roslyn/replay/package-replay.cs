#region Purpose
// Reads a PackageModel.Named(...)...Build() chain by replaying it into PackageModelBuilder.
#endregion
#region Design
// Dispatch maps each PackageModelBuilder and PackageBuilder call to the builder method of the same name. An
// enum argument (PackageImportVisibility) arrives as its underlying value and is cast back. Build runs the
// package DefinitionValidator, so PK001 to PK005 come from the run-time rules. BoundTo(x) with an x that is not a
// constant is skipped with RMR001, so the package is read without its bound name.
#endregion

namespace TimeWarp.Ramani.Roslyn;

internal static class PackageReplay
{
  public static PackageModelReading Read(ChainContext chainContext, IReadOnlyList<RamaniModelElement> elements)
  {
    (PackageModelDefinition? packageModelDefinition, string name, List<RamaniReadDiagnostic> diagnostics) = ChainReplayer.ReadModel<PackageModelBuilder, PackageModelDefinition>
    (
      chainContext,
      static name => PackageModel.Named(name),
      Dispatch,
      static packageModelBuilder => packageModelBuilder.Build(),
      packageModelDefinition => packageModelDefinition.Diagnostics.Select
      (
        conformanceDiagnostic => ReaderDiagnostics.FromConformance(conformanceDiagnostic.Id, conformanceDiagnostic.ConformanceSeverity == TimeWarp.Ramani.Packages.ConformanceSeverity.Error, conformanceDiagnostic.Message, chainContext.RamaniSourceSpan)
      )
    );
    return new PackageModelReading(name, chainContext.RamaniSourceSpan, elements, diagnostics, packageModelDefinition);
  }

  private static object? Dispatch(ChainReplayer chainReplayer, object receiver, ReplayCall replayCall) => receiver switch
  {
    PackageModelBuilder packageModelBuilder => replayCall.Name switch
    {
      "Package" => packageModelBuilder.Package(chainReplayer.String(replayCall, 0)),
      "Depends" => packageModelBuilder.Depends(chainReplayer.String(replayCall, 0), chainReplayer.String(replayCall, 1), chainReplayer.Bool(replayCall, 2), chainReplayer.OptionalString(replayCall, 3)),
      "Import" => packageModelBuilder.Import
      (
        chainReplayer.String(replayCall, 0),
        chainReplayer.String(replayCall, 1),
        (TimeWarp.Ramani.Packages.Uml.PackageImportVisibility)(chainReplayer.OptionalInt(replayCall, 2) ?? 0)
      ),
      "Merge" => packageModelBuilder.Merge(chainReplayer.String(replayCall, 0), chainReplayer.String(replayCall, 1)),
      "IsolateChildren" => packageModelBuilder.IsolateChildren(chainReplayer.String(replayCall, 0)),
      _ => null,
    },
    PackageBuilder packageBuilder => replayCall.Name switch
    {
      "In" => packageBuilder.In(chainReplayer.String(replayCall, 0)),
      "BoundTo" => packageBuilder.BoundTo(chainReplayer.String(replayCall, 0)),
      "Done" => packageBuilder.Done(),
      _ => null,
    },
    _ => null,
  };
}
