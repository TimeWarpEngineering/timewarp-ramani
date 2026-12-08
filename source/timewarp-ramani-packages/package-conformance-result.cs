#region Purpose
// The violations and unclaimed names from one conformance check.
#endregion

#region Design
// Violations:
// Gets the refused edges, in the order the observed edges were given.
//
// UnclaimedNames:
// Gets the observed bound names no package claims, in first-seen order, once each.
//
// IsConforming:
// Gets whether every observed edge is allowed and every observed name is claimed.
#endregion

namespace TimeWarp.Ramani.Packages;

public sealed class PackageConformanceResult
{
  internal PackageConformanceResult(IReadOnlyList<PackageViolation> violations, IReadOnlyList<string> unclaimedNames)
  {
    Violations = violations;
    UnclaimedNames = unclaimedNames;
  }

  public IReadOnlyList<PackageViolation> Violations { get; }

  public IReadOnlyList<string> UnclaimedNames { get; }

  public bool IsConforming => Violations.Count == 0 && UnclaimedNames.Count == 0;
}
