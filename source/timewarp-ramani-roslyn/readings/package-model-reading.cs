#region Purpose
// A PackageModel.Named(...)...Build() chain read from source, its definition, and its package diagram.
#endregion
#region Design
// The chain is replayed into the run-time PackageModelBuilder (PackageReplay), so Build runs the package
// DefinitionValidator (PK001 to PK005). PK010 to PK012 judge observed dependencies, which source alone does not
// have: Check runs PackageConformance against the edges a host observed, and ToPackageDiagram overlays them.
//
// ToPackageDiagram:
// The definition as a Pele PackageDiagram, through RamaniPackageDiagram, with or without observed edges.
//
// Check:
// PackageConformance.Check of the definition against observed.
#endregion

namespace TimeWarp.Ramani.Roslyn;

public sealed class PackageModelReading : RamaniModelReading
{
  internal PackageModelReading
  (
    string name,
    RamaniSourceSpan ramaniSourceSpan,
    IReadOnlyList<RamaniModelElement> elements,
    IReadOnlyList<RamaniReadDiagnostic> diagnostics,
    PackageModelDefinition? packageModelDefinition
  ) : base(RamaniModelKind.PackageModel, name, ramaniSourceSpan, elements, diagnostics)
  {
    PackageModelDefinition = packageModelDefinition;
  }

  public PackageModelDefinition? PackageModelDefinition { get; }

  public override bool CanRender => PackageModelDefinition is not null;

  public TimeWarp.Pele.Diagrams.Package.PackageDiagram ToPackageDiagram(PackageDiagramOptions? packageDiagramOptions = null)
  {
    RequireModel();
    return RamaniPackageDiagram.ToPackageDiagram(PackageModelDefinition!, packageDiagramOptions);
  }

  public TimeWarp.Pele.Diagrams.Package.PackageDiagram ToPackageDiagram(IReadOnlyList<ObservedDependency> observed, PackageDiagramOptions? packageDiagramOptions = null)
  {
    RequireModel();
    return RamaniPackageDiagram.ToPackageDiagram(PackageModelDefinition!, observed, packageDiagramOptions);
  }

  public PackageConformanceResult Check(IReadOnlyList<ObservedDependency> observed)
  {
    RequireModel();
    return PackageConformance.Check(PackageModelDefinition!, observed);
  }

  public RenderResult Render(PackageDiagramOptions? packageDiagramOptions, RenderOptions? renderOptions = null)
  {
    RequireModel();
    return RamaniPackageDiagram.Render(PackageModelDefinition!, packageDiagramOptions, renderOptions);
  }

  private protected override RenderResult RenderModel(RenderOptions? renderOptions) =>
    RamaniPackageDiagram.Render(PackageModelDefinition!, packageDiagramOptions: null, renderOptions);
}
