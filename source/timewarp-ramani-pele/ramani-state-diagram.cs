#region Purpose
// The public entry point: a built Ramani machine in, a Pele StateDb or a rendered SVG out (task 064-009).
#endregion
#region Design
// Seam (task 064 Results): Ramani maps a machine to Pele statements, the shape the Mermaid parser emits, and
// StateDb.SetRootDoc builds the graph. No Mermaid text is written or parsed. The mapping is 063-001's (see
// StatementWriter).
// Font (064 Results, section 4): Pele measures labels with its Arial advance table by default, the same on
// Blazor Server, prerender and WebAssembly. The table is exact only when the text is drawn in Arial or a
// metric-compatible font, so Render pins RenderOptions.FontFamily to Arial and Liberation Sans unless the
// caller names a family. A page can still override `--pele-font`; the Blazor component pins it too.
// RenderOptions has init-only properties and no copy method, so PinFont copies them one by one; a property
// added to RenderOptions must be added there (the test RenderOptions_Given_ checks every property).
#endregion

namespace TimeWarp.Ramani.Pele;

/// <summary>
/// Draws a Ramani <see cref="TimeWarp.Ramani.StateMachineDefinition"/> as a UML state diagram with the C# Pele port.
/// </summary>
public static class RamaniStateDiagram
{
  /// <summary>
  /// The font family the diagram is drawn in: Arial, or the metric-compatible Liberation Sans, whose widths
  /// match Pele's default text measurer.
  /// </summary>
  public const string FontFamily = "Arial, Liberation Sans, sans-serif";

  /// <summary>
  /// Maps <paramref name="definition"/> to Pele statements and loads them into a new <see cref="StateDb"/>.
  /// </summary>
  /// <param name="definition">The built machine.</param>
  /// <param name="options">Labels, title and direction.</param>
  /// <returns>The state diagram model, ready for <see cref="PeleRenderer.RenderState"/>.</returns>
  public static StateDb ToStateDb(TimeWarp.Ramani.StateMachineDefinition definition, RamaniDiagramOptions? options = null)
  {
    ArgumentNullException.ThrowIfNull(definition);
    options ??= new RamaniDiagramOptions();
    StateDb db = new();
    List<Stmt> statements = Statements(definition, db, options);
    db.SetRootDoc(statements);
    if (options.ShowTitle)
    {
      db.Title = StatementWriter.Text(definition.Name);
    }

    return db;
  }

  /// <summary>
  /// Draws <paramref name="definition"/> as SVG.
  /// </summary>
  /// <param name="definition">The built machine.</param>
  /// <param name="options">Labels, title and direction.</param>
  /// <param name="renderOptions">Pele's render options. The font family defaults to <see cref="FontFamily"/>.</param>
  /// <returns>The SVG, its size and its links.</returns>
  /// <exception cref="PeleException">The SVG is longer than the output limit.</exception>
  public static RenderResult Render
  (
    TimeWarp.Ramani.StateMachineDefinition definition,
    RamaniDiagramOptions? options = null,
    RenderOptions? renderOptions = null
  )
  {
    StateDb db = ToStateDb(definition, options);
    return PeleRenderer.RenderState(db, PinFont(renderOptions));
  }

  /// <summary>The statements for <paramref name="definition"/>; divider ids come from <paramref name="db"/>.</summary>
  internal static List<Stmt> Statements(TimeWarp.Ramani.StateMachineDefinition definition, StateDb db, RamaniDiagramOptions options) =>
    new StatementWriter(definition, db, options).Write();

  /// <summary><paramref name="options"/> with <see cref="RenderOptions.FontFamily"/> set to Arial when it is unset.</summary>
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
