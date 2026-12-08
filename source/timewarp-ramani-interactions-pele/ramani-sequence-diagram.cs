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
//
// FontFamily:
// The font family the diagram is drawn in. The widths match Pele's default text measurer.
//
// ToSequenceDb:
// Maps definition to a new Pele SequenceDb.
#endregion

namespace TimeWarp.Ramani.Interactions.Pele;

public static class RamaniSequenceDiagram
{
  public const string FontFamily = "Arial, Liberation Sans, sans-serif";

  public static SequenceDb ToSequenceDb(InteractionDefinition definition, SequenceDiagramOptions? options = null)
  {
    ArgumentNullException.ThrowIfNull(definition);
    options ??= new SequenceDiagramOptions();
    return new SequenceDiagramWriter(definition).Write(options);
  }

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
