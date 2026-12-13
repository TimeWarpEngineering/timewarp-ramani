#region Purpose
// The public entry point: a built package model in, a Pele drawing out.
#endregion
#region Design
// Fill a Pele PackageDiagram from the definition (see PackageDiagramWriter) and call PeleRenderer.RenderPackage,
// which Pele 1.0.0-beta.4 added. Same shape as RamaniUseCaseDiagram: ToPackageDiagram maps, Render maps and
// draws, and the font is pinned to Arial, the family Pele's measurer describes.
// The observed overloads overlay the dependencies a code scan found on the declared ones, styled Observed or
// Violation by PackageConformance.Check, so one drawing shows the rules and where the code breaks them.
//
// FontFamily:
// The font family the diagram is drawn in. The widths match Pele's default text measurer.
//
// ToPackageDiagram:
// Maps definition (and the observed edges, when given) to a new Pele PackageDiagram.
#endregion

namespace TimeWarp.Ramani.Packages.Pele;

public static class RamaniPackageDiagram
{
  public const string FontFamily = "Arial, Liberation Sans, sans-serif";

  public static PackageDiagram ToPackageDiagram(PackageModelDefinition packageModelDefinition, PackageDiagramOptions? packageDiagramOptions = null)
  {
    ArgumentNullException.ThrowIfNull(packageModelDefinition);
    return new PackageDiagramWriter(packageModelDefinition).Write(packageDiagramOptions ?? new PackageDiagramOptions(), observed: null);
  }

  public static PackageDiagram ToPackageDiagram
  (
    PackageModelDefinition packageModelDefinition,
    IReadOnlyList<ObservedDependency> observed,
    PackageDiagramOptions? packageDiagramOptions = null
  )
  {
    ArgumentNullException.ThrowIfNull(packageModelDefinition);
    ArgumentNullException.ThrowIfNull(observed);
    return new PackageDiagramWriter(packageModelDefinition).Write(packageDiagramOptions ?? new PackageDiagramOptions(), observed);
  }

  public static RenderResult Render
  (
    PackageModelDefinition packageModelDefinition,
    PackageDiagramOptions? packageDiagramOptions = null,
    RenderOptions? renderOptions = null
  ) =>
    PeleRenderer.RenderPackage(ToPackageDiagram(packageModelDefinition, packageDiagramOptions), PinFont(renderOptions));

  public static RenderResult Render
  (
    PackageModelDefinition packageModelDefinition,
    IReadOnlyList<ObservedDependency> observed,
    PackageDiagramOptions? packageDiagramOptions = null,
    RenderOptions? renderOptions = null
  ) =>
    PeleRenderer.RenderPackage(ToPackageDiagram(packageModelDefinition, observed, packageDiagramOptions), PinFont(renderOptions));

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

    return new RenderOptions
    {
      TextMeasurer = renderOptions.TextMeasurer,
      FontSize = renderOptions.FontSize,
      MaxWidth = renderOptions.MaxWidth,
      AutoDirection = renderOptions.AutoDirection,
      DirectionBreakpoint = renderOptions.DirectionBreakpoint,
      Padding = renderOptions.Padding,
      OutputLimit = renderOptions.OutputLimit,
      IconResolver = renderOptions.IconResolver,
      MathResolver = renderOptions.MathResolver,
      PeleConfig = renderOptions.PeleConfig,
      FontFamily = FontFamily,
      FontFamilyMono = renderOptions.FontFamilyMono,
      Monospace = renderOptions.Monospace,
      IdPrefix = renderOptions.IdPrefix,
      Responsive = renderOptions.Responsive,
      LinkSchemes = renderOptions.LinkSchemes,
      ImageSchemes = renderOptions.ImageSchemes,
      Links = renderOptions.Links,
      Images = renderOptions.Images,
      LinkRel = renderOptions.LinkRel,
    };
  }
}
