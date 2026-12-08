#region Purpose
// What a caller can choose when an interaction is drawn: whether the name is the title.
#endregion

#region Design
// ShowTitle:
// Gets a value indicating whether the interaction name is drawn as the diagram title. Defaults to
// true.
#endregion

namespace TimeWarp.Ramani.Interactions.Pele;

public sealed class SequenceDiagramOptions
{
  public bool ShowTitle { get; init; } = true;
}
