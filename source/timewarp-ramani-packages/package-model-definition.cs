#region Purpose
// The built package model: packages, relationships, isolation rules, and conformance findings.
#endregion
#region Design
// Ends are names rather than object references so an ill-formed model can still be handed to
// DefinitionValidator. Build copies every list. The definition does not share the builder's storage.
#endregion

namespace TimeWarp.Ramani.Packages;

/// <summary>
/// A built package model (UML 2.5.1 clause 12). It is the source of which dependencies are allowed.
/// </summary>
public sealed class PackageModelDefinition
{
  internal PackageModelDefinition
  (
    string name,
    IReadOnlyList<Package> packages,
    IReadOnlyList<PackageImport> imports,
    IReadOnlyList<PackageMerge> merges,
    IReadOnlyList<Dependency> dependencies,
    IReadOnlyList<string> isolatedParents,
    IReadOnlyList<ConformanceDiagnostic> diagnostics
  )
  {
    Name = name;
    Packages = packages;
    Imports = imports;
    Merges = merges;
    Dependencies = dependencies;
    IsolatedParents = isolatedParents;
    Diagnostics = diagnostics;
  }

  /// <summary>Gets the model name given to <see cref="PackageModel.Named"/>.</summary>
  public string Name { get; }

  /// <summary>Gets the packages, in declaration order.</summary>
  public IReadOnlyList<Package> Packages { get; }

  /// <summary>Gets the package imports, in declaration order.</summary>
  public IReadOnlyList<PackageImport> Imports { get; }

  /// <summary>Gets the package merges, in declaration order.</summary>
  public IReadOnlyList<PackageMerge> Merges { get; }

  /// <summary>Gets the dependencies, in declaration order.</summary>
  public IReadOnlyList<Dependency> Dependencies { get; }

  /// <summary>Gets the packages whose children are isolated, in declaration order.</summary>
  public IReadOnlyList<string> IsolatedParents { get; }

  /// <summary>Gets the conformance findings. Errors never appear here: <see cref="PackageModelBuilder.Build"/> throws first.</summary>
  public IReadOnlyList<ConformanceDiagnostic> Diagnostics { get; }

  /// <summary>
  /// Finds a package by name.
  /// </summary>
  /// <param name="name">The package name.</param>
  /// <returns>The package, or null when no package has that name.</returns>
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

  /// <summary>
  /// Finds the package that declares a bound name.
  /// </summary>
  /// <param name="boundName">The C# namespace or assembly name.</param>
  /// <returns>The declaring package, or null when no package declares that name.</returns>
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
