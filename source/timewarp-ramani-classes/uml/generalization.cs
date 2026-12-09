#region Purpose
// One generalization: the specific class specializes the general class.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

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
