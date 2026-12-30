#region Purpose
// The built package model: packages, relationships, and isolation rules.
#endregion
#region Design
// Ends are names rather than object references so an ill-formed model can still be handed to
// DefinitionValidator. Build copies every list. The definition does not share the builder's storage.
//
// Project:
// Keeps visible packages and relations and clears references to hidden parents.
// The view filters a validated model without running DefinitionValidator again.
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

  public PackageModelDefinition Project(IReadOnlySet<string> names)
  {
    ArgumentNullException.ThrowIfNull(names);
    return new PackageModelDefinition
    (
      Name,
      Packages.Where(package => names.Contains(package.Name))
        .Select(package => package.Parent is null || names.Contains(package.Parent) ? package : new Package(package.Name, null, package.BoundName)).ToArray(),
      Imports.Where(packageImport => names.Contains(packageImport.ImportingPackage) && names.Contains(packageImport.ImportedPackage)).ToArray(),
      Merges.Where(packageMerge => names.Contains(packageMerge.ReceivingPackage) && names.Contains(packageMerge.MergedPackage)).ToArray(),
      Dependencies.Where(dependency => names.Contains(dependency.Client) && names.Contains(dependency.Supplier)).ToArray(),
      IsolatedParents.Where(names.Contains).ToArray()
    );
  }
}
