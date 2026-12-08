#region Purpose
// One generalization: actor to actor, or use case to use case.
#endregion
#region Design
// The ends are names. UC007 requires both ends to be actors or both to be use cases.
//
// Specific:
// Gets the more specific actor or use case.
//
// General:
// Gets the more general actor or use case.
#endregion

namespace TimeWarp.Ramani.UseCases.Uml;

public sealed class Generalization
{
  internal Generalization(string specific, string general)
  {
    Specific = specific;
    General = general;
  }

  public string Specific { get; }

  public string General { get; }
}
