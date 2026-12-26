#region Purpose
// Choose the title visibility and direction of a generated diagram.
#endregion
#region Design
// ShowTitle:
// Gets a value indicating whether the machine name is drawn as the diagram title. Defaults to
// true.
//
// Direction:
// Gets the direction the top level runs in: `TB`, `BT`, `LR` or `RL`. Null keeps Pele's default
// (top to bottom).
#endregion

namespace TimeWarp.Ramani.Pele;

public sealed class RamaniDiagramOptions
{
  public bool ShowTitle { get; init; } = true;

  public string? Direction { get; init; }
}
