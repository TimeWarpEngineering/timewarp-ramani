#region Purpose
// The values a demo page's diagram fragment reads from DiagramStage.
#endregion
#region Design
// The stage caches the definition and owns the output-limit flag. The fragment
// only draws. A new context instance per render is cheap; the definition reference
// stays the one the stage cached, so the diagram redraws only when that reference
// or the render options change.
//
// Definition:
// Gets the definition to draw. The same instance is passed until the name changes.
//
// RenderOptions:
// Gets Pele's render options, or null when the page should draw without a limit.
#endregion

using TimeWarp.Pele;

namespace RamaniBlazorDemo.Components;

public sealed class DiagramStageContext<TDefinition>
  where TDefinition : class
{
  public required TDefinition Definition { get; init; }

  public RenderOptions? RenderOptions { get; init; }
}
