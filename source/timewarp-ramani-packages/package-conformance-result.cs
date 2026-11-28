#region Purpose
// The violations and unclaimed names from one conformance check.
#endregion

namespace TimeWarp.Ramani.Packages;

/// <summary>
/// The result of <see cref="PackageConformance.Check"/>.
/// </summary>
public sealed class PackageConformanceResult
{
  internal PackageConformanceResult(IReadOnlyList<PackageViolation> violations, IReadOnlyList<string> unclaimedNames)
  {
    Violations = violations;
    UnclaimedNames = unclaimedNames;
  }

  /// <summary>Gets the refused edges, in the order the observed edges were given.</summary>
  public IReadOnlyList<PackageViolation> Violations { get; }

  /// <summary>Gets the observed bound names no package claims, in first-seen order, once each.</summary>
  public IReadOnlyList<string> UnclaimedNames { get; }

  /// <summary>Gets whether every observed edge is allowed and every observed name is claimed.</summary>
  public bool IsConforming => Violations.Count == 0 && UnclaimedNames.Count == 0;
}
