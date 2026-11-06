#region Purpose
// The public entry point: a built class model in, a Pele drawing out.
#endregion
#region Design
// Matches RamaniStateDiagram.Render: map the model to Pele statements, load a StateDb, and call
// PeleRenderer.RenderState. The font is pinned to Arial, the family Pele's measurer describes.
// Pele has no class-diagram document. The statements use state compartments and edge labels so the
// SVG reads as a class diagram (see ClassDiagramWriter).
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
  /// Maps <paramref name="definition"/> to Pele statements and loads them into a new <see cref="StateDb"/>.
  /// </summary>
  /// <param name="definition">The built class model.</param>
  /// <param name="options">Title and direction.</param>
  /// <returns>The diagram model, ready for <see cref="PeleRenderer.RenderState"/>.</returns>
  public static StateDb ToStateDb(ClassModelDefinition definition, ClassDiagramOptions? options = null)
  {
    ArgumentNullException.ThrowIfNull(definition);
    options ??= new ClassDiagramOptions();
    StateDb db = new();
    db.SetRootDoc(new ClassDiagramWriter(definition).Write(options));
    if (options.ShowTitle)
    {
      db.Title = ClassDiagramWriter.Text(definition.Name);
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
    StateDb db = ToStateDb(definition, options);
    return PeleRenderer.RenderState(db, PinFont(renderOptions));
  }

  private static RenderOptions PinFont(RenderOptions? options)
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
