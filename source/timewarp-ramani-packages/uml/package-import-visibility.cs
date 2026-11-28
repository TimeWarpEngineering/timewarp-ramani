#region Purpose
// Whether a package import is visible outside the importing package.
#endregion

namespace TimeWarp.Ramani.Packages.Uml;

/// <summary>
/// The visibility of a <see cref="PackageImport"/> (UML 2.5.1).
/// </summary>
public enum PackageImportVisibility
{
  /// <summary>The imported names are visible to further importers of the importing package. Conformance does not treat that as a dependency allowance.</summary>
  Public,

  /// <summary>The imported names stay in the importing package.</summary>
  Private,
}
