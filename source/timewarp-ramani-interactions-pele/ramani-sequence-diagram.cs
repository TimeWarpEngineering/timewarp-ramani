#region Purpose
// The public entry point: a built interaction in, a Pele sequence drawing out.
#endregion
#region Design
// Fill a Pele SequenceDb from the definition (see SequenceDiagramWriter) and call
// PeleRenderer.RenderSequence, which Pele 1.0.0-beta.3 added. The font is pinned to Arial, the family
// Pele's measurer describes, the same pin RamaniStateDiagram uses. The definition is mapped directly.
// Mermaid text is not an intermediate.
// RenderOptions has init-only properties and no copy method, so PinFont copies them one by one; a property
// added to RenderOptions must be added there.
#endregion

namespace TimeWarp.Ramani.Interactions.Pele;

/// <summary>
/// Draws a Ramani <see cref="InteractionDefinition"/> as a UML sequence diagram with Pele.
/// </summary>
public static class RamaniSequenceDiagram
{
  /// <summary>
  /// The font family the diagram is drawn in. The widths match Pele's default text measurer.
  /// </summary>
  public const string FontFamily = "Arial, Liberation Sans, sans-serif";

  /// <summary>
  /// Maps <paramref name="definition"/> to a new Pele <see cref="SequenceDb"/>.
  /// </summary>
  /// <param name="definition">The built interaction.</param>
  /// <param name="options">Title.</param>
  /// <returns>The diagram model, ready for <see cref="PeleRenderer.RenderSequence"/>.</returns>
  public static SequenceDb ToSequenceDb(InteractionDefinition definition, SequenceDiagramOptions? options = null)
  {
    ArgumentNullException.ThrowIfNull(definition);
    options ??= new SequenceDiagramOptions();
    return new SequenceDiagramWriter(definition).Write(options);
  }

  /// <summary>
  /// Draws <paramref name="definition"/> as SVG.
  /// </summary>
  /// <param name="definition">The built interaction.</param>
  /// <param name="options">Title.</param>
  /// <param name="renderOptions">Pele's render options. The font family defaults to <see cref="FontFamily"/>.</param>
  /// <returns>The SVG, its size and its links.</returns>
  /// <exception cref="PeleException">The SVG is longer than the output limit.</exception>
  public static RenderResult Render
  (
    InteractionDefinition definition,
    SequenceDiagramOptions? options = null,
    RenderOptions? renderOptions = null
  )
  {
    SequenceDb db = ToSequenceDb(definition, options);
    return PeleRenderer.RenderSequence(db, PinFont(renderOptions));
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
