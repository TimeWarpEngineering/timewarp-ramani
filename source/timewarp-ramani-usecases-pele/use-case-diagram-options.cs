#region Purpose
// What a caller can choose when a use case model is drawn: the title and the direction.
#endregion

namespace TimeWarp.Ramani.UseCases.Pele;

/// <summary>
/// Options for drawing a Ramani use case model with <see cref="RamaniUseCaseDiagram"/>.
/// </summary>
public sealed class UseCaseDiagramOptions
{
  /// <summary>
  /// Gets a value indicating whether the model name is drawn as the diagram title. Defaults to true.
  /// </summary>
  public bool ShowTitle { get; init; } = true;

  /// <summary>
  /// Gets the direction the diagram runs in: <c>TB</c>, <c>BT</c>, <c>LR</c> or <c>RL</c>.
  /// Defaults to <c>LR</c>.
  /// </summary>
  public string Direction { get; init; } = "LR";
}
