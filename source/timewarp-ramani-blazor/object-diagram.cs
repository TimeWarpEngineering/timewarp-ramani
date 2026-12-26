#region Purpose
// Draw an object diagram with the corresponding Ramani adapter.
#endregion

namespace TimeWarp.Ramani.Blazor;

public class ObjectDiagram : DiagramBase<ObjectModelDefinition, ObjectDiagramOptions>
{
  protected override string DiagramClass => "ramani-object-diagram";
  protected override string DiagramName => Definition.ClassModelDefinition.Name;
  protected override RenderResult RenderDiagram() => RamaniObjectDiagram.Render(Definition, Options, RenderOptions);
}
