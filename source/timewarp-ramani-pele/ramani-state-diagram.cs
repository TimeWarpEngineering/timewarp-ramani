#region Purpose
// The public entry point: a built Ramani machine in, a Pele StateDb or a rendered SVG out.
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
//
// FontFamily:
// The font family the diagram is drawn in: Arial, or the metric-compatible Liberation Sans, whose
// widths match Pele's default text measurer.
//
// ToStateDb:
// Maps definition to Pele statements and loads them into a new StateDb.
//
// Statements:
// The statements for definition; divider ids come from db.
//
// PinFont:
// Options with RenderOptions.FontFamily set to Arial when it is unset.
#endregion

namespace TimeWarp.Ramani.Pele;

public static class RamaniStateDiagram
{
  public const string FontFamily = "Arial, Liberation Sans, sans-serif";

  public static StateDb ToStateDb(TimeWarp.Ramani.StateMachineDefinition stateMachineDefinition, RamaniDiagramOptions? ramaniDiagramOptions = null)
  {
    ArgumentNullException.ThrowIfNull(stateMachineDefinition);
    ramaniDiagramOptions ??= new RamaniDiagramOptions();
    StateDb stateDb = new();
    List<Stmt> statements = Statements(stateMachineDefinition, stateDb, ramaniDiagramOptions);
    stateDb.SetRootDoc(statements);
    if (ramaniDiagramOptions.ShowTitle)
    {
      stateDb.Title = StatementWriter.Text(stateMachineDefinition.Name);
    }

    return stateDb;
  }

  public static RenderResult Render
  (
    TimeWarp.Ramani.StateMachineDefinition stateMachineDefinition,
    RamaniDiagramOptions? ramaniDiagramOptions = null,
    RenderOptions? renderOptions = null
  )
  {
    StateDb stateDb = ToStateDb(stateMachineDefinition, ramaniDiagramOptions);
    return PeleRenderer.RenderState(stateDb, PinFont(renderOptions));
  }

  internal static List<Stmt> Statements(TimeWarp.Ramani.StateMachineDefinition stateMachineDefinition, StateDb stateDb, RamaniDiagramOptions ramaniDiagramOptions) =>
    new StatementWriter(stateMachineDefinition, stateDb, ramaniDiagramOptions).Write();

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
