#region Purpose
// Draw a state machine diagram with the corresponding Ramani adapter.
#endregion

namespace TimeWarp.Ramani.Blazor;

public class StateMachineDiagram : DiagramBase<StateMachineDefinition, RamaniDiagramOptions>
{
  protected override string DiagramClass => "ramani-state-diagram";
  protected override string NameAttribute => "data-machine";
  protected override string DiagramName => Definition.Name;
  protected override RenderResult RenderDiagram() => RamaniStateDiagram.Render(Definition, Options, RenderOptions);
}
