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
  public static StateDb ToStateDb(ObjectModelDefinition objectModelDefinition, ObjectDiagramOptions? objectDiagramOptions = null)
  {
    ArgumentNullException.ThrowIfNull(objectModelDefinition);
    objectDiagramOptions ??= new ObjectDiagramOptions();
    StateDb stateDb = new();
    stateDb.SetRootDoc(new ObjectDiagramWriter(objectModelDefinition).Write(objectDiagramOptions));
    if (objectDiagramOptions.ShowTitle)
    {
      stateDb.Title = PeleStatements.Text(objectDiagramOptions.Title ?? objectModelDefinition.ClassModelDefinition.Name + " objects");
    }

    return stateDb;
  }

  public static RenderResult Render
  (
    ObjectModelDefinition objectModelDefinition,
    ObjectDiagramOptions? objectDiagramOptions = null,
    RenderOptions? renderOptions = null
  )
  {
    StateDb stateDb = ToStateDb(objectModelDefinition, objectDiagramOptions);
    return PeleRenderer.RenderState(stateDb, RamaniClassDiagram.PinFont(renderOptions));
  }
}
