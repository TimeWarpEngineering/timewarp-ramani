#region Purpose
// One generalization: the specific class specializes the general class.
#endregion
#region Design
// Specific:
// Gets the specializing class.
//
// General:
// Gets the general class.
//
// Metaclass:
// Gets Metaclass.Generalization.
//
// Stereotypes:
// Gets the applied stereotypes, in the order Apply was called.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public sealed class Generalization : IStereotypedElement
{
  internal Generalization(string specific, string general, IReadOnlyList<AppliedStereotype> stereotypes)
  {
    Specific = specific;
    General = general;
    Stereotypes = stereotypes;
  }

  public string Specific { get; }

  public string General { get; }

  public Metaclass Metaclass => Metaclass.Generalization;

  public IReadOnlyList<AppliedStereotype> Stereotypes { get; }
}
