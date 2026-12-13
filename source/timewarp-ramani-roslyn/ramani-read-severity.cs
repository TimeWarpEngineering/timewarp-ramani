#region Purpose
// How bad a reader diagnostic is.
#endregion
#region Design
// Error means the model could not be read or does not conform, so its reading has no definition to draw.
// Warning means part of the chain was skipped or drawn as written. Info is a note.
#endregion

namespace TimeWarp.Ramani.Roslyn;

public enum RamaniReadSeverity
{
  Info,

  Warning,

  Error,
}
