#region Purpose
// Which kind of observed dependency PackageConformance is judging.
#endregion
#region Design
// Reference is a project or namespace use the allow-list can accept. SourcePackage is the edge
// a source-only package produces: the files compile into the consumer. Only a package merge
// makes that edge conform.
//
// Reference:
// A reference the declared dependencies, imports, merges, and inherited allowances can accept.
//
// SourcePackage:
// A source-only package edge. It conforms only where a package merge joins the two bound names.
#endregion

namespace TimeWarp.Ramani.Packages;

public enum ObservedDependencyKind
{
  Reference,

  SourcePackage,
}
