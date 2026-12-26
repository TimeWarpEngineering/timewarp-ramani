#region Purpose
// Draw a class diagram with the corresponding Ramani adapter.
#endregion

namespace TimeWarp.Ramani.Blazor;

public class ClassDiagram : DiagramBase<ClassModelDefinition, ClassDiagramOptions>
{
  protected override string DiagramClass => "ramani-class-diagram";
  protected override string DiagramName => Definition.Name;
  protected override RenderResult RenderDiagram() => RamaniClassDiagram.Render(Definition, Options, RenderOptions);
}
