#region Purpose
// One class in a built class model.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

/// <summary>
/// A class (UML 2.5.1 Class). <see cref="IsAbstract"/> is the isAbstract flag.
/// </summary>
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

  /// <summary>Gets the class name.</summary>
  public string Name { get; }

  /// <summary>Gets whether the class is abstract.</summary>
  public bool IsAbstract { get; }

  /// <summary>Gets the attributes, in declaration order.</summary>
  public IReadOnlyList<ModelAttribute> Attributes { get; }

  /// <summary>Gets the invariants, in declaration order.</summary>
  public IReadOnlyList<ClassInvariant> Invariants { get; }

  /// <summary>Gets the operations, in declaration order.</summary>
  public IReadOnlyList<ModelOperation> Operations { get; }
}
