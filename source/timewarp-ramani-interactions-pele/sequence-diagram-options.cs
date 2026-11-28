#region Purpose
// What a caller can choose when an interaction is drawn: whether the name is the title.
#endregion

namespace TimeWarp.Ramani.Interactions.Pele;

/// <summary>
/// Options for drawing a Ramani interaction with <see cref="RamaniSequenceDiagram"/>.
/// </summary>
public sealed class SequenceDiagramOptions
{
  /// <summary>
  /// Gets a value indicating whether the interaction name is drawn as the diagram title. Defaults to true.
  /// </summary>
  public bool ShowTitle { get; init; } = true;
}
