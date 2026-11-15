#region Purpose
// The public entry point for object diagrams: a built object model in, a Pele drawing out.
#endregion
#region Design
// Map to Pele state statements, load a StateDb, call PeleRenderer.RenderState, with the font pinned to
// RamaniClassDiagram.FontFamily so both diagram kinds measure the same. The class diagram moved to
// RenderClass in task 023. This one stays on the state renderer.
#endregion

namespace TimeWarp.Ramani.Classes.Pele;

/// <summary>
/// Draws a Ramani <see cref="ObjectModelDefinition"/> as a UML object diagram with Pele.
/// </summary>
public static class RamaniObjectDiagram
{
  /// <summary>
  /// Maps <paramref name="definition"/> to Pele statements and loads them into a new <see cref="StateDb"/>.
  /// </summary>
  /// <param name="definition">The built object model.</param>
  /// <param name="options">Title and direction.</param>
  /// <returns>The diagram model, ready for <see cref="PeleRenderer.RenderState"/>.</returns>
  public static StateDb ToStateDb(ObjectModelDefinition definition, ObjectDiagramOptions? options = null)
  {
    ArgumentNullException.ThrowIfNull(definition);
    options ??= new ObjectDiagramOptions();
    StateDb db = new();
    db.SetRootDoc(new ObjectDiagramWriter(definition).Write(options));
    if (options.ShowTitle)
    {
      db.Title = PeleStatements.Text(options.Title ?? definition.ClassModel.Name + " objects");
    }

    return db;
  }

  /// <summary>
  /// Draws <paramref name="definition"/> as SVG.
  /// </summary>
  /// <param name="definition">The built object model.</param>
  /// <param name="options">Title and direction.</param>
  /// <param name="renderOptions">Pele's render options. The font family defaults to <see cref="RamaniClassDiagram.FontFamily"/>.</param>
  /// <returns>The SVG, its size and its links.</returns>
  /// <exception cref="PeleException">The SVG is longer than the output limit.</exception>
  public static RenderResult Render
  (
    ObjectModelDefinition definition,
    ObjectDiagramOptions? options = null,
    RenderOptions? renderOptions = null
  )
  {
    StateDb db = ToStateDb(definition, options);
    return PeleRenderer.RenderState(db, RamaniClassDiagram.PinFont(renderOptions));
  }
}
