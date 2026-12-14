#region Purpose
// What a caller can choose when a package model is drawn: the title, the direction and extra stereotypes.
#endregion

#region Design
// ShowTitle:
// Gets a value indicating whether the title is drawn. Defaults to true.
//
// Title:
// Gets the title drawn when ShowTitle is true. Null draws the model name.
//
// Direction:
// Gets the direction the diagram runs in: `TB`, `BT`, `LR` or `RL`. Defaults to `TB`.
//
// Stereotypes:
// Gets the stereotype text drawn above a package's name, keyed by package name. Text without guillemets is
// wrapped in them by Pele. A package named here replaces the «isolated» stereotype the writer gives a parent
// whose children are isolated. Null or empty adds none.
#endregion

namespace TimeWarp.Ramani.Packages.Pele;

public sealed class PackageDiagramOptions
{
  public bool ShowTitle { get; init; } = true;

  public string? Title { get; init; }

  public string Direction { get; init; } = "TB";

  public IReadOnlyDictionary<string, string>? Stereotypes { get; init; }
}
