#region Purpose
// The values a demo page's diagram fragment reads from DiagramStage.
#endregion
#region Design
// The stage caches the definition and owns the output-limit flag. The fragment
// only draws. A new context instance per render is cheap; the definition reference
// stays the one the stage cached, so the diagram redraws only when that reference
// or the render options change.
#endregion

using TimeWarp.Pele;

namespace RamaniBlazorDemo.Components;

/// <summary>The definition and render options for one turn of <see cref="DiagramStage{TDefinition}"/>.</summary>
/// <typeparam name="TDefinition">The diagram definition the page builds.</typeparam>
public sealed class DiagramStageContext<TDefinition>
  where TDefinition : class
{
  /// <summary>Gets the definition to draw. The same instance is passed until the name changes.</summary>
  public required TDefinition Definition { get; init; }

  /// <summary>Gets Pele's render options, or null when the page should draw without a limit.</summary>
  public RenderOptions? RenderOptions { get; init; }
}
