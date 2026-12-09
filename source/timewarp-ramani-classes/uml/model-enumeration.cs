#region Purpose
// One enumeration in a built class model.
#endregion

#region Design
// Literals:
// Gets the literal names, in declaration order.
//
// Metaclass:
// Gets Metaclass.Enumeration.
//
// Stereotypes:
// Gets the applied stereotypes, in the order Apply was called.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public sealed class ModelEnumeration : IStereotypedElement
{
  internal ModelEnumeration(string name, IReadOnlyList<string> literals, IReadOnlyList<AppliedStereotype> stereotypes)
  {
    Name = name;
    Literals = literals;
    Stereotypes = stereotypes;
  }

  public string Name { get; }

  public IReadOnlyList<string> Literals { get; }

  public Metaclass Metaclass => Metaclass.Enumeration;

  public IReadOnlyList<AppliedStereotype> Stereotypes { get; }
}
