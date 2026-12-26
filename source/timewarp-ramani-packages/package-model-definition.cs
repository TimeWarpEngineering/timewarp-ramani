#region Purpose
// The built package model: packages, relationships, and isolation rules.
#endregion
#region Design
// Ends are names rather than object references so an ill-formed model can still be handed to
// DefinitionValidator. Build copies every list. The definition does not share the builder's storage.
//
// Name:
// Gets the model name given to PackageModel.Named.
//
// Packages:
// Gets the packages, in declaration order.
//
// Imports:
// Gets the package imports, in declaration order.
//
// Merges:
// Gets the package merges, in declaration order.
//
// Dependencies:
// Gets the dependencies, in declaration order.
//
// IsolatedParents:
// Gets the packages whose children are isolated, in declaration order.
//
// FindPackageByBoundName:
// Finds the package that declares a bound name.
#endregion

namespace TimeWarp.Ramani.Packages;

public sealed class PackageModelDefinition
{
  internal PackageModelDefinition
  (
    string name,
    IReadOnlyList<Package> packages,
    IReadOnlyList<PackageImport> imports,
    IReadOnlyList<PackageMerge> merges,
    IReadOnlyList<Dependency> dependencies,
    IReadOnlyList<string> isolatedParents
  )
  {
    Name = name;
    Packages = packages;
    Imports = imports;
    Merges = merges;
    Dependencies = dependencies;
    IsolatedParents = isolatedParents;
  }

  public string Name { get; }

  public IReadOnlyList<Package> Packages { get; }

  public IReadOnlyList<PackageImport> Imports { get; }

  public IReadOnlyList<PackageMerge> Merges { get; }

  public IReadOnlyList<Dependency> Dependencies { get; }

  public IReadOnlyList<string> IsolatedParents { get; }

  public Package? FindPackage(string name)
  {
    foreach (Package package in Packages)
    {
      if (package.Name == name)
      {
        return package;
      }
    }

    return null;
  }

  public Package? FindPackageByBoundName(string boundName)
  {
    foreach (Package package in Packages)
    {
      if (package.BoundName == boundName)
      {
        return package;
      }
    }

    return null;
  }
}
