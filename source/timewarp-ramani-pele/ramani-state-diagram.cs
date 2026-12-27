#region Purpose
// Draw the machine generator's labeled state diagram with Pele.
#endregion
#region Design
// A generated factory builds a fresh document for each StateDb. This preserves the source text of
// guards and behaviors without inspecting delegates or loading Roslyn in the browser or AOT host.
// Pin the default family to match Pele's Arial metrics unless the caller supplies a font.
#endregion

namespace TimeWarp.Ramani.Pele;

public static class RamaniStateDiagram
{
  public const string FontFamily = "Arial, Liberation Sans, sans-serif";

  public static StateDb ToStateDb(StateDiagramDefinition stateDiagramDefinition, RamaniDiagramOptions? ramaniDiagramOptions = null)
  {
    ArgumentNullException.ThrowIfNull(stateDiagramDefinition);
    StateDb stateDb = new();
    List<Stmt> statements = stateDiagramDefinition.CreateStatements(stateDb);
    if (ramaniDiagramOptions?.Direction is string direction)
    {
      statements.Insert(0, new DirectionStmt(Enum.Parse<TimeWarp.Pele.Direction>(direction, ignoreCase: true)));
    }

    stateDb.SetRootDoc(statements);
    if (ramaniDiagramOptions?.ShowTitle != false)
    {
      stateDb.Title = stateDiagramDefinition.Title;
    }

    return stateDb;
  }

  public static RenderResult Render
  (
    StateDiagramDefinition stateDiagramDefinition,
    RamaniDiagramOptions? ramaniDiagramOptions = null,
    RenderOptions? renderOptions = null
  ) => PeleRenderer.RenderState(ToStateDb(stateDiagramDefinition, ramaniDiagramOptions), PinFont(renderOptions));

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
