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
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public sealed class ModelClass
{
  internal ModelClass
  (
    string name,
    bool isAbstract,
    IReadOnlyList<ModelAttribute> attributes,
    IReadOnlyList<ClassInvariant> invariants,
    IReadOnlyList<ModelOperation> operations
  )
  {
    Name = name;
    IsAbstract = isAbstract;
    Attributes = attributes;
    Invariants = invariants;
    Operations = operations;
  }

  public string Name { get; }

  public bool IsAbstract { get; }

  public IReadOnlyList<ModelAttribute> Attributes { get; }

  public IReadOnlyList<ClassInvariant> Invariants { get; }

  public IReadOnlyList<ModelOperation> Operations { get; }
}
