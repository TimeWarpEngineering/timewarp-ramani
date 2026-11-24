#region Purpose
// One generalization: actor to actor, or use case to use case.
#endregion
#region Design
// The ends are names. UC007 requires both ends to be actors or both to be use cases.
#endregion

namespace TimeWarp.Ramani.UseCases.Uml;

/// <summary>
/// A generalization (UML 2.5.1 Generalization). <see cref="Specific"/> specializes <see cref="General"/>.
/// </summary>
public sealed class Generalization
{
  internal Generalization(string specific, string general)
  {
    Specific = specific;
    General = general;
  }

  /// <summary>Gets the more specific actor or use case.</summary>
  public string Specific { get; }

  /// <summary>Gets the more general actor or use case.</summary>
  public string General { get; }
}
