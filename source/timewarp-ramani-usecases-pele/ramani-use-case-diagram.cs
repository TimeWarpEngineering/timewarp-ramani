#region Purpose
// The public entry point: a built use case model in, a Pele drawing out.
#endregion
#region Design
// Fill a Pele UseCaseModel from the definition (see UseCaseDiagramWriter) and call
// PeleRenderer.RenderUseCase, which Pele 1.0.0-beta.3 added. The font is pinned to Arial, the family
// Pele's measurer describes, the same pin RamaniClassDiagram uses. The definition is mapped directly.
// Mermaid text is not an intermediate. Pele's model type is written out in full because this namespace
// sits inside TimeWarp.Ramani.UseCases, whose static UseCaseModel would otherwise hide it.
#endregion

namespace TimeWarp.Ramani.UseCases.Pele;

/// <summary>
/// Draws a Ramani <see cref="UseCaseModelDefinition"/> as a UML use case diagram with Pele.
/// </summary>
public static class RamaniUseCaseDiagram
{
  /// <summary>
  /// The font family the diagram is drawn in. The widths match Pele's default text measurer.
  /// </summary>
  public const string FontFamily = "Arial, Liberation Sans, sans-serif";

  /// <summary>
  /// Maps <paramref name="definition"/> to a new Pele <see cref="TimeWarp.Pele.Diagrams.UseCase.UseCaseModel"/>.
  /// </summary>
  /// <param name="definition">The built use case model.</param>
  /// <param name="options">Title and direction.</param>
  /// <returns>The diagram model, ready for <see cref="PeleRenderer.RenderUseCase"/>.</returns>
  public static TimeWarp.Pele.Diagrams.UseCase.UseCaseModel ToUseCaseModel(UseCaseModelDefinition definition, UseCaseDiagramOptions? options = null)
  {
    ArgumentNullException.ThrowIfNull(definition);
    options ??= new UseCaseDiagramOptions();
    return new UseCaseDiagramWriter(definition).Write(options);
  }

  /// <summary>
  /// Draws <paramref name="definition"/> as SVG.
  /// </summary>
  /// <param name="definition">The built use case model.</param>
  /// <param name="options">Title and direction.</param>
  /// <param name="renderOptions">Pele's render options. The font family defaults to <see cref="FontFamily"/>.</param>
  /// <returns>The SVG, its size and its links.</returns>
  /// <exception cref="PeleException">The SVG is longer than the output limit.</exception>
  public static RenderResult Render
  (
    UseCaseModelDefinition definition,
    UseCaseDiagramOptions? options = null,
    RenderOptions? renderOptions = null
  )
  {
    TimeWarp.Pele.Diagrams.UseCase.UseCaseModel model = ToUseCaseModel(definition, options);
    return PeleRenderer.RenderUseCase(model, PinFont(renderOptions));
  }

  internal static RenderOptions PinFont(RenderOptions? options)
  {
    if (options is null)
    {
      return new RenderOptions { FontFamily = FontFamily };
    }

    if (options.FontFamily is not null)
    {
      return options;
    }

    return new RenderOptions
    {
      Measurer = options.Measurer,
      FontSize = options.FontSize,
      MaxWidth = options.MaxWidth,
      AutoDirection = options.AutoDirection,
      DirectionBreakpoint = options.DirectionBreakpoint,
      Padding = options.Padding,
      OutputLimit = options.OutputLimit,
      Icons = options.Icons,
      Math = options.Math,
      Config = options.Config,
      FontFamily = FontFamily,
      FontFamilyMono = options.FontFamilyMono,
      Monospace = options.Monospace,
      IdPrefix = options.IdPrefix,
      Responsive = options.Responsive,
      LinkSchemes = options.LinkSchemes,
      ImageSchemes = options.ImageSchemes,
      Links = options.Links,
      Images = options.Images,
      LinkRel = options.LinkRel,
    };
  }
}
