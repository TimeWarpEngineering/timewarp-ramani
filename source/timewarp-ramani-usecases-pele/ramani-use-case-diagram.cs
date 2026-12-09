#region Purpose
// The public entry point: a built use case model in, a Pele drawing out.
#endregion
#region Design
// Fill a Pele UseCaseModel from the definition (see UseCaseDiagramWriter) and call
// PeleRenderer.RenderUseCase, which Pele 1.0.0-beta.3 added. The font is pinned to Arial, the family
// Pele's measurer describes, the same pin RamaniClassDiagram uses. The definition is mapped directly.
// Mermaid text is not an intermediate. Pele's model type is written out in full because this namespace
// sits inside TimeWarp.Ramani.UseCases, whose static UseCaseModel would otherwise hide it.
//
// FontFamily:
// The font family the diagram is drawn in. The widths match Pele's default text measurer.
//
// ToUseCaseModel:
// Maps definition to a new Pele TimeWarp.Pele.Diagrams.UseCase.UseCaseModel.
#endregion

namespace TimeWarp.Ramani.UseCases.Pele;

public static class RamaniUseCaseDiagram
{
  public const string FontFamily = "Arial, Liberation Sans, sans-serif";

  public static TimeWarp.Pele.Diagrams.UseCase.UseCaseModel ToUseCaseModel(UseCaseModelDefinition useCaseModelDefinition, UseCaseDiagramOptions? useCaseDiagramOptions = null)
  {
    ArgumentNullException.ThrowIfNull(useCaseModelDefinition);
    useCaseDiagramOptions ??= new UseCaseDiagramOptions();
    return new UseCaseDiagramWriter(useCaseModelDefinition).Write(useCaseDiagramOptions);
  }

  public static RenderResult Render
  (
    UseCaseModelDefinition useCaseModelDefinition,
    UseCaseDiagramOptions? useCaseDiagramOptions = null,
    RenderOptions? renderOptions = null
  )
  {
    TimeWarp.Pele.Diagrams.UseCase.UseCaseModel useCaseModel = ToUseCaseModel(useCaseModelDefinition, useCaseDiagramOptions);
    return PeleRenderer.RenderUseCase(useCaseModel, PinFont(renderOptions));
  }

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
