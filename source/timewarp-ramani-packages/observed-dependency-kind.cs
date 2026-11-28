#region Purpose
// Which kind of observed dependency PackageConformance is judging.
#endregion
#region Design
// Reference is a project or namespace use the allow-list can accept. SourcePackage is the edge
// a source-only package produces: the files compile into the consumer. Only a package merge
// makes that edge conform.
#endregion

namespace TimeWarp.Ramani.Packages;

/// <summary>
/// The kind of one observed dependency passed to <see cref="PackageConformance.Check"/>.
/// </summary>
public enum ObservedDependencyKind
{
  /// <summary>A reference the declared dependencies, imports, merges, and inherited allowances can accept.</summary>
  Reference,

  /// <summary>A source-only package edge. It conforms only where a package merge joins the two bound names.</summary>
  SourcePackage,
}
