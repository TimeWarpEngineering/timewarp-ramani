#region Purpose
// What a caller can choose when an object model is drawn: the title and the direction.
#endregion

#region Design
// ShowTitle:
// Gets a value indicating whether a title is drawn. Defaults to true.
//
// Title:
// Gets the title. Defaults to the class model name followed by `objects`.
//
// Direction:
// Gets the direction the diagram runs in: `TB`, `BT`, `LR` or `RL`. Defaults to `LR`.
#endregion

namespace TimeWarp.Ramani.Classes.Pele;

public sealed class ObjectDiagramOptions
{
  public bool ShowTitle { get; init; } = true;

  public string? Title { get; init; }

  public string Direction { get; init; } = "LR";
}
