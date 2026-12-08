#region Purpose
// One UML package: a name, an optional parent, and an optional bound name.
#endregion
#region Design
// The bound name is a C# namespace or an assembly name. Conformance matches observed edges by
// that name. A package with no bound name is a grouping (Features) and cannot be an observed end.
// Parent is a package name. PK001 resolves it and PK002 rejects a cycle. The package does not
// point at the parent object, so an ill-formed model can still be validated.
//
// Name:
// Gets the package name, unique in the model.
//
// Parent:
// Gets the parent package name, or null when this package is a root.
//
// BoundName:
// Gets the C# namespace or assembly name this package claims, or null.
#endregion

namespace TimeWarp.Ramani.Packages.Uml;

public sealed class Package
{
  internal Package(string name, string? parent, string? boundName)
  {
    Name = name;
    Parent = parent;
    BoundName = boundName;
  }

  public string Name { get; }

  public string? Parent { get; }

  public string? BoundName { get; }
}
