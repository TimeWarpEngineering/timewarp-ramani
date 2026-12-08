#region Purpose
// What a caller can choose when a use case model is drawn: the title and the direction.
#endregion

#region Design
// ShowTitle:
// Gets a value indicating whether the model name is drawn as the diagram title. Defaults to true.
//
// Direction:
// Gets the direction the diagram runs in: `TB`, `BT`, `LR` or `RL`. Defaults to `LR`.
#endregion

namespace TimeWarp.Ramani.UseCases.Pele;

public sealed class UseCaseDiagramOptions
{
  public bool ShowTitle { get; init; } = true;

  public string Direction { get; init; } = "LR";
}
