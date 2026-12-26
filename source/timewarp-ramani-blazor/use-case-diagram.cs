#region Purpose
// Draw a use case diagram with the corresponding Ramani adapter.
#endregion

namespace TimeWarp.Ramani.Blazor;

public class UseCaseDiagram : DiagramBase<UseCaseModelDefinition, UseCaseDiagramOptions>
{
  protected override string DiagramClass => "ramani-use-case-diagram";
  protected override string DiagramName => Definition.Name;
  protected override RenderResult RenderDiagram() => RamaniUseCaseDiagram.Render(Definition, Options, RenderOptions);
}
