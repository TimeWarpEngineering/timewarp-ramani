#region Purpose
// Top-level fluent builder: `PackageModel.Named(name) ... .Build()`.
#endregion
#region Design
// Implements TimeWarp.Builder IBuilder<PackageModelDefinition>. Package names share one space, so
// a second declaration throws here. A package name is an identifier. A bound name is a namespace
// or an assembly name and may contain dots; uniqueness of bound names is PK003, so a test can
// build the duplicate and read the rule. Relationship ends are not resolved here.
// DefinitionValidator reports an unresolved name (PK001). Build copies the lists. The definition
// does not share the builder's storage. Build throws on the first error.
//
// Package:
// Starts a package. Call PackageBuilder.Done to add it to the model.
//
// Depends:
// Declares that client may depend on supplier.
//
// IsolateChildren:
// States that the children of parent do not depend on each other.
//
// Build:
// Builds the definition and checks it with DefinitionValidator.
#endregion

namespace TimeWarp.Ramani.Packages;

public sealed class PackageModelBuilder : IBuilder<PackageModelDefinition>
{
  private readonly string Name;
  private readonly List<Package> Packages = [];
  private readonly List<PackageImport> Imports = [];
  private readonly List<PackageMerge> Merges = [];
  private readonly List<Dependency> Dependencies = [];
  private readonly List<string> IsolatedParents = [];
  private readonly HashSet<string> PackageNames = new(StringComparer.Ordinal);
  private readonly HashSet<string> IsolatedParentNames = new(StringComparer.Ordinal);

  internal PackageModelBuilder(string name)
  {
    Name = name;
  }

  public PackageBuilder Package(string name)
  {
    RequireIdentifier(name, "package");
    if (!PackageNames.Add(name))
    {
      throw new InvalidOperationException($"The name '{name}' is already declared in package model '{Name}'.");
    }

    return new PackageBuilder(this, name);
  }

  public PackageModelBuilder Depends(string client, string supplier, bool allowCycle = false)
  {
    ArgumentException.ThrowIfNullOrEmpty(client);
    ArgumentException.ThrowIfNullOrEmpty(supplier);
    Dependencies.Add(new Dependency(client, supplier, allowCycle));
    return this;
  }

  public PackageModelBuilder Import
  (
    string importing,
    string imported,
    PackageImportVisibility packageImportVisibility = PackageImportVisibility.Public
  )
  {
    ArgumentException.ThrowIfNullOrEmpty(importing);
    ArgumentException.ThrowIfNullOrEmpty(imported);
    Imports.Add(new PackageImport(importing, imported, packageImportVisibility));
    return this;
  }

  public PackageModelBuilder Merge(string receiving, string merged)
  {
    ArgumentException.ThrowIfNullOrEmpty(receiving);
    ArgumentException.ThrowIfNullOrEmpty(merged);
    Merges.Add(new PackageMerge(receiving, merged));
    return this;
  }

  public PackageModelBuilder IsolateChildren(string parent)
  {
    ArgumentException.ThrowIfNullOrEmpty(parent);
    if (!IsolatedParentNames.Add(parent))
    {
      throw new InvalidOperationException($"The children of '{parent}' are already isolated in package model '{Name}'.");
    }

    IsolatedParents.Add(parent);
    return this;
  }

  public PackageModelDefinition Build()
  {
    Package[] packages = Packages.ToArray();
    PackageImport[] imports = Imports.ToArray();
    PackageMerge[] merges = Merges.ToArray();
    Dependency[] dependencies = Dependencies.ToArray();
    string[] isolatedParents = IsolatedParents.ToArray();
    PackageModelDefinition draftPackageModelDefinition = new(Name, packages, imports, merges, dependencies, isolatedParents, []);
    IReadOnlyList<ConformanceDiagnostic> diagnostics = DefinitionValidator.Validate(draftPackageModelDefinition);
    foreach (ConformanceDiagnostic conformanceDiagnostic in diagnostics)
    {
      if (conformanceDiagnostic.ConformanceSeverity == ConformanceSeverity.Error)
      {
        throw new InvalidOperationException(conformanceDiagnostic.Message);
      }
    }

    return new PackageModelDefinition
    (
      Name,
      packages,
      imports,
      merges,
      dependencies,
      isolatedParents,
      [.. diagnostics]
    );
  }

  internal void AddPackage(Package package) => Packages.Add(package);

  private static void RequireIdentifier(string name, string kind)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    if (!IsIdentifier(name))
    {
      throw new ArgumentException($"The {kind} name '{name}' is not an identifier (a letter or _, then letters, digits, or _).", nameof(name));
    }
  }

  private static bool IsIdentifier(string name)
  {
    if (!char.IsAsciiLetter(name[0]) && name[0] != '_')
    {
      return false;
    }

    for (int index = 1; index < name.Length; index++)
    {
      char character = name[index];
      if (!char.IsAsciiLetterOrDigit(character) && character != '_')
      {
        return false;
      }
    }

    return true;
  }
}
