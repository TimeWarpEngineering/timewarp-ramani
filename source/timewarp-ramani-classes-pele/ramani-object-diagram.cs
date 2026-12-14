#region Purpose
// The public entry point for object diagrams: a built object model, or its parts, in; a Pele drawing out.
#endregion
#region Design
// Map to Pele state statements, load a StateDb, call PeleRenderer.RenderState, with the font pinned to
// RamaniClassDiagram.FontFamily so both diagram kinds measure the same. The class diagram moved to
// RenderClass in task 023. This one stays on the state renderer.
// The part overloads (task 048) draw instances and links a host assembled itself, such as an object model read
// from source by TimeWarp.Ramani.Roslyn. A definition is mapped to the same parts first, so both look alike.
//
// ToStateDb:
// Maps definition (or modelName and its parts) to Pele statements and loads them into a new StateDb. The
// default title is the model name followed by "objects".
#endregion

namespace TimeWarp.Ramani.Classes.Pele;

public static class RamaniObjectDiagram
{
  public static StateDb ToStateDb(ObjectModelDefinition objectModelDefinition, ObjectDiagramOptions? objectDiagramOptions = null)
  {
    ArgumentNullException.ThrowIfNull(objectModelDefinition);
    (List<ObjectDiagramInstance> instances, List<ObjectDiagramLink> links) = ObjectDiagramWriter.Parts(objectModelDefinition);
    return ToStateDb(objectModelDefinition.ClassModelDefinition.Name, instances, links, objectDiagramOptions);
  }

  public static StateDb ToStateDb
  (
    string modelName,
    IReadOnlyList<ObjectDiagramInstance> instances,
    IReadOnlyList<ObjectDiagramLink> links,
    ObjectDiagramOptions? objectDiagramOptions = null
  )
  {
    ArgumentNullException.ThrowIfNull(modelName);
    ArgumentNullException.ThrowIfNull(instances);
    ArgumentNullException.ThrowIfNull(links);
    objectDiagramOptions ??= new ObjectDiagramOptions();
    StateDb stateDb = new();
    stateDb.SetRootDoc(new ObjectDiagramWriter(instances, links).Write(objectDiagramOptions));
    if (objectDiagramOptions.ShowTitle)
    {
      stateDb.Title = PeleStatements.Text(objectDiagramOptions.Title ?? modelName + " objects");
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

  public static RenderResult Render
  (
    string modelName,
    IReadOnlyList<ObjectDiagramInstance> instances,
    IReadOnlyList<ObjectDiagramLink> links,
    ObjectDiagramOptions? objectDiagramOptions = null,
    RenderOptions? renderOptions = null
  )
  {
    StateDb stateDb = ToStateDb(modelName, instances, links, objectDiagramOptions);
    return PeleRenderer.RenderState(stateDb, RamaniClassDiagram.PinFont(renderOptions));
  }
}
