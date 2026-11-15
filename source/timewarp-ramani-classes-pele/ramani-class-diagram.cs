#region Purpose
// The public entry point: a built class model in, a Pele drawing out.
#endregion
#region Design
// Fill a Pele ClassDb from the model (see ClassDiagramWriter) and call PeleRenderer.RenderClass, which
// Pele 1.0.0-beta.2 added (task 023; until then the model was drawn as state statements). The font is
// pinned to Arial, the family Pele's measurer describes. RamaniObjectDiagram still draws with RenderState
// and shares PinFont.
#endregion

namespace TimeWarp.Ramani.Classes.Pele;

/// <summary>
/// Draws a Ramani <see cref="ClassModelDefinition"/> as a UML class diagram with Pele.
/// </summary>
public static class RamaniClassDiagram
{
  /// <summary>
  /// The font family the diagram is drawn in. The widths match Pele's default text measurer.
  /// </summary>
  public const string FontFamily = "Arial, Liberation Sans, sans-serif";

  /// <summary>
  /// Maps <paramref name="definition"/> to a new Pele <see cref="ClassDb"/>.
  /// </summary>
  /// <param name="definition">The built class model.</param>
  /// <param name="options">Title and direction.</param>
  /// <returns>The diagram model, ready for <see cref="PeleRenderer.RenderClass"/>.</returns>
  public static ClassDb ToClassDb(ClassModelDefinition definition, ClassDiagramOptions? options = null)
  {
    ArgumentNullException.ThrowIfNull(definition);
    options ??= new ClassDiagramOptions();
    ClassDb db = new ClassDiagramWriter(definition).Write(options);
    if (options.ShowTitle)
    {
      db.Title = PeleStatements.Text(definition.Name);
    }

    return db;
  }

  /// <summary>
  /// Draws <paramref name="definition"/> as SVG.
  /// </summary>
  /// <param name="definition">The built class model.</param>
  /// <param name="options">Title and direction.</param>
  /// <param name="renderOptions">Pele's render options. The font family defaults to <see cref="FontFamily"/>.</param>
  /// <returns>The SVG, its size and its links.</returns>
  /// <exception cref="PeleException">The SVG is longer than the output limit.</exception>
  public static RenderResult Render
  (
    ClassModelDefinition definition,
    ClassDiagramOptions? options = null,
    RenderOptions? renderOptions = null
  )
  {
    ClassDb db = ToClassDb(definition, options);
    return PeleRenderer.RenderClass(db, PinFont(renderOptions));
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
