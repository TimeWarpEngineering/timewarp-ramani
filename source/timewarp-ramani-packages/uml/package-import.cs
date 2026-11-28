#region Purpose
// One package import: the importing package may use the imported package.
#endregion
#region Design
// Visibility is stored because UML PackageImport has it. Conformance treats public and private
// the same: the importer may depend on the imported package. A public import does not let a
// further package depend on the imported package. PK005 includes this edge. It cannot be marked
// AllowCycle, so a cycle that contains an import is an error.
#endregion

namespace TimeWarp.Ramani.Packages.Uml;

/// <summary>
/// A package import (UML 2.5.1 PackageImport). <see cref="ImportingPackage"/> imports <see cref="ImportedPackage"/>.
/// </summary>
public sealed class PackageImport
{
  internal PackageImport(string importingPackage, string importedPackage, PackageImportVisibility visibility)
  {
    ImportingPackage = importingPackage;
    ImportedPackage = importedPackage;
    Visibility = visibility;
  }

  /// <summary>Gets the package that imports the other.</summary>
  public string ImportingPackage { get; }

  /// <summary>Gets the imported package.</summary>
  public string ImportedPackage { get; }

  /// <summary>Gets whether the import is public or private.</summary>
  public PackageImportVisibility Visibility { get; }
}
