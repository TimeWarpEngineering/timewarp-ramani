#region Purpose
// One generalization: the specific class specializes the general class.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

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

  /// <summary>Gets the more specific class.</summary>
  public string Specific { get; }

  /// <summary>Gets the more general class.</summary>
  public string General { get; }
}
