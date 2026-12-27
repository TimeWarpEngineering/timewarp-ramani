#region Purpose
// The public entry point: a built package model in, a Pele drawing out.
#endregion
#region Design
// Fill a Pele PackageDiagram from the definition (see PackageDiagramWriter) and call PeleRenderer.RenderPackage,
// which Pele 1.0.0-beta.4 added. Same shape as RamaniUseCaseDiagram: ToPackageDiagram maps, Render maps and
// draws, and the font is pinned to Arial, the family Pele's measurer describes.
//
// FontFamily:
// The font family the diagram is drawn in. The widths match Pele's default text measurer.
//
// ToPackageDiagram:
// Maps definition to a new Pele PackageDiagram.
#endregion

namespace TimeWarp.Ramani.Packages.Pele;

public static class RamaniPackageDiagram
{
  public const string FontFamily = "Arial, Liberation Sans, sans-serif";

  public static PackageDiagram ToPackageDiagram(PackageModelDefinition packageModelDefinition, PackageDiagramOptions? packageDiagramOptions = null)
  {
    ArgumentNullException.ThrowIfNull(packageModelDefinition);
    return new PackageDiagramWriter(packageModelDefinition).Write(packageDiagramOptions ?? new PackageDiagramOptions());
  }

  public static RenderResult Render
  (
    PackageModelDefinition packageModelDefinition,
    PackageDiagramOptions? packageDiagramOptions = null,
    RenderOptions? renderOptions = null
  ) =>
    PeleRenderer.RenderPackage(ToPackageDiagram(packageModelDefinition, packageDiagramOptions), PinFont(renderOptions));

  internal static RenderOptions PinFont(RenderOptions? renderOptions)
  {
    if (renderOptions is null)
    {
      return new RenderOptions { FontFamily = FontFamily };
    }

    if (renderOptions.FontFamily is not null)
    {
      return renderOptions;
    }

    return renderOptions with { FontFamily = FontFamily };
  }
}
