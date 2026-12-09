#region Purpose
// One package import: the importing package may use the imported package.
#endregion
#region Design
// Visibility is stored because UML PackageImport has it. Conformance treats public and private
// the same: the importer may depend on the imported package. A public import does not let a
// further package depend on the imported package. PK005 includes this edge. It cannot be marked
// AllowCycle, so a cycle that contains an import is an error.
//
// ImportingPackage:
// Gets the package that imports the other.
//
// PackageImportVisibility:
// Gets whether the import is public or private.
#endregion

namespace TimeWarp.Ramani.Packages.Uml;

public sealed class PackageImport
{
  internal PackageImport(string importingPackage, string importedPackage, PackageImportVisibility packageImportVisibility)
  {
    ImportingPackage = importingPackage;
    ImportedPackage = importedPackage;
    PackageImportVisibility = packageImportVisibility;
  }

  public string ImportingPackage { get; }

  public string ImportedPackage { get; }

  public PackageImportVisibility PackageImportVisibility { get; }
}
