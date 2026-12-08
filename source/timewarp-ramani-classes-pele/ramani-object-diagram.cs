#region Purpose
// The public entry point for object diagrams: a built object model in, a Pele drawing out.
#endregion
#region Design
// Map to Pele state statements, load a StateDb, call PeleRenderer.RenderState, with the font pinned to
// RamaniClassDiagram.FontFamily so both diagram kinds measure the same. The class diagram moved to
// RenderClass in task 023. This one stays on the state renderer.
//
// ToStateDb:
// Maps definition to Pele statements and loads them into a new StateDb.
#endregion

namespace TimeWarp.Ramani.Classes.Pele;

public static class RamaniObjectDiagram
{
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
