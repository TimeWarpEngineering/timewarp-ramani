#region Purpose
// What a caller can choose when an object model is drawn: the title and the direction.
#endregion

namespace TimeWarp.Ramani.Classes.Pele;

/// <summary>
/// Options for drawing a Ramani object model with <see cref="RamaniObjectDiagram"/>.
/// </summary>
public sealed class ObjectDiagramOptions
{
  /// <summary>
  /// Gets a value indicating whether a title is drawn. Defaults to true.
  /// </summary>
  public bool ShowTitle { get; init; } = true;

  /// <summary>
  /// Gets the title. Defaults to the class model name followed by <c>objects</c>.
  /// </summary>
  public string? Title { get; init; }

  /// <summary>
  /// Gets the direction the diagram runs in: <c>TB</c>, <c>BT</c>, <c>LR</c> or <c>RL</c>.
  /// Defaults to <c>LR</c>.
  /// </summary>
  public string Direction { get; init; } = "LR";
}
