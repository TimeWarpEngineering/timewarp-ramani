#region Purpose
// Whether a package import is visible outside the importing package.
#endregion

#region Design
// Public:
// The imported names are visible to further importers of the importing package. Conformance does
// not treat that as a dependency allowance.
//
// Private:
// The imported names stay in the importing package.
#endregion

namespace TimeWarp.Ramani.Packages.Uml;

public enum PackageImportVisibility
{
  Public,

  Private,
}
