#region Purpose
// Draw a package diagram with the corresponding Ramani adapter.
#endregion

namespace TimeWarp.Ramani.Blazor;

public class PackageDiagram : DiagramBase<PackageModelDefinition, PackageDiagramOptions>
{
  protected override string DiagramClass => "ramani-package-diagram";
  protected override string DiagramName => Definition.Name;
  protected override RenderResult RenderDiagram() => RamaniPackageDiagram.Render(Definition, Options, RenderOptions);
}
