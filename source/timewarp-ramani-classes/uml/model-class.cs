#region Purpose
// One class in a built class model.
#endregion

#region Design
// IsAbstract:
// Gets whether the class is abstract.
//
// Attributes:
// Gets the attributes, in declaration order.
//
// Invariants:
// Gets the invariants, in declaration order.
//
// Operations:
// Gets the operations, in declaration order.
//
// Metaclass:
// Gets Metaclass.Class.
//
// Stereotypes:
// Gets the applied stereotypes, in the order Apply was called.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public sealed class ModelClass : IStereotypedElement
{
  internal ModelClass
  (
    string name,
    bool isAbstract,
    IReadOnlyList<ModelAttribute> attributes,
    IReadOnlyList<ClassInvariant> invariants,
    IReadOnlyList<ModelOperation> operations,
    IReadOnlyList<AppliedStereotype> stereotypes
  )
  {
    Name = name;
    IsAbstract = isAbstract;
    Attributes = attributes;
    Invariants = invariants;
    Operations = operations;
    Stereotypes = stereotypes;
  }

  public string Name { get; }

  public bool IsAbstract { get; }

  public IReadOnlyList<ModelAttribute> Attributes { get; }

  public IReadOnlyList<ClassInvariant> Invariants { get; }

  public IReadOnlyList<ModelOperation> Operations { get; }

  public Metaclass Metaclass => Metaclass.Class;

  public IReadOnlyList<AppliedStereotype> Stereotypes { get; }
}
