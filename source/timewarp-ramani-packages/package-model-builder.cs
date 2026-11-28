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
#endregion

namespace TimeWarp.Ramani.Packages;

/// <summary>
/// Builds a <see cref="PackageModelDefinition"/> from a fluent chain.
/// </summary>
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

  /// <summary>
  /// Starts a package. Call <see cref="PackageBuilder.Done"/> to add it to the model.
  /// </summary>
  /// <param name="name">The package name, an identifier unique in the model.</param>
  /// <returns>The nested package builder.</returns>
  /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is empty or not an identifier.</exception>
  /// <exception cref="InvalidOperationException">Thrown when the name is already declared.</exception>
  public PackageBuilder Package(string name)
  {
    RequireIdentifier(name, "package");
    if (!PackageNames.Add(name))
    {
      throw new InvalidOperationException($"The name '{name}' is already declared in package model '{Name}'.");
    }

    return new PackageBuilder(this, name);
  }

  /// <summary>
  /// Declares that <paramref name="client"/> may depend on <paramref name="supplier"/>.
  /// </summary>
  /// <param name="client">The depending package.</param>
  /// <param name="supplier">The package the client may depend on.</param>
  /// <param name="allowCycle">Whether this edge may sit on a dependency cycle.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="ArgumentException">Thrown when a name is null or empty.</exception>
  public PackageModelBuilder Depends(string client, string supplier, bool allowCycle = false)
  {
    ArgumentException.ThrowIfNullOrEmpty(client);
    ArgumentException.ThrowIfNullOrEmpty(supplier);
    Dependencies.Add(new Dependency(client, supplier, allowCycle));
    return this;
  }

  /// <summary>
  /// Declares that <paramref name="importing"/> imports <paramref name="imported"/>.
  /// </summary>
  /// <param name="importing">The importing package.</param>
  /// <param name="imported">The imported package.</param>
  /// <param name="visibility">Whether the import is public or private.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="ArgumentException">Thrown when a name is null or empty.</exception>
  public PackageModelBuilder Import
  (
    string importing,
    string imported,
    PackageImportVisibility visibility = PackageImportVisibility.Public
  )
  {
    ArgumentException.ThrowIfNullOrEmpty(importing);
    ArgumentException.ThrowIfNullOrEmpty(imported);
    Imports.Add(new PackageImport(importing, imported, visibility));
    return this;
  }

  /// <summary>
  /// Declares that <paramref name="receiving"/> merges <paramref name="merged"/>.
  /// </summary>
  /// <param name="receiving">The package that receives the merged contents.</param>
  /// <param name="merged">The package whose contents are merged.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="ArgumentException">Thrown when a name is null or empty.</exception>
  public PackageModelBuilder Merge(string receiving, string merged)
  {
    ArgumentException.ThrowIfNullOrEmpty(receiving);
    ArgumentException.ThrowIfNullOrEmpty(merged);
    Merges.Add(new PackageMerge(receiving, merged));
    return this;
  }

  /// <summary>
  /// States that the children of <paramref name="parent"/> do not depend on each other.
  /// </summary>
  /// <param name="parent">The parent whose children are isolated.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="ArgumentException">Thrown when <paramref name="parent"/> is null or empty.</exception>
  /// <exception cref="InvalidOperationException">Thrown when that parent is already isolated.</exception>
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

  /// <summary>
  /// Builds the definition and checks it with <see cref="DefinitionValidator"/>.
  /// </summary>
  /// <returns>The built definition. Its diagnostics hold warnings only.</returns>
  /// <exception cref="InvalidOperationException">Thrown with the first error when the model breaks a rule.</exception>
  public PackageModelDefinition Build()
  {
    Package[] packages = Packages.ToArray();
    PackageImport[] imports = Imports.ToArray();
    PackageMerge[] merges = Merges.ToArray();
    Dependency[] dependencies = Dependencies.ToArray();
    string[] isolatedParents = IsolatedParents.ToArray();
    PackageModelDefinition draft = new(Name, packages, imports, merges, dependencies, isolatedParents, []);
    IReadOnlyList<ConformanceDiagnostic> diagnostics = DefinitionValidator.Validate(draft);
    foreach (ConformanceDiagnostic diagnostic in diagnostics)
    {
      if (diagnostic.Severity == ConformanceSeverity.Error)
      {
        throw new InvalidOperationException(diagnostic.Message);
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
