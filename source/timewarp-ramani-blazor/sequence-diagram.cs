#region Purpose
// Draw a sequence diagram with the corresponding Ramani adapter.
#endregion

namespace TimeWarp.Ramani.Blazor;

public class SequenceDiagram : DiagramBase<InteractionDefinition, SequenceDiagramOptions>
{
  protected override string DiagramClass => "ramani-sequence-diagram";
  protected override string NameAttribute => "data-interaction";
  protected override string DiagramName => Definition.Name;
  protected override RenderResult RenderDiagram() => RamaniSequenceDiagram.Render(Definition, Options, RenderOptions);
}
