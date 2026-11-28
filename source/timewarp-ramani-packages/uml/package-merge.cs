#region Purpose
// One package merge: the receiving package receives the merged package.
#endregion
#region Design
// A source-only package compiles into each consumer. Merge is that relationship: the receiver
// may depend on the merged package, and the merged package's bound names also count as the
// receiver's. This type records the relationship. It does not compute merged contents. PK005
// includes this edge. It cannot be marked AllowCycle, so a cycle that contains a merge is an error.
#endregion

namespace TimeWarp.Ramani.Packages.Uml;

/// <summary>
/// A package merge (UML 2.5.1 PackageMerge). <see cref="ReceivingPackage"/> merges <see cref="MergedPackage"/>.
/// </summary>
public sealed class PackageMerge
{
  internal PackageMerge(string receivingPackage, string mergedPackage)
  {
    ReceivingPackage = receivingPackage;
    MergedPackage = mergedPackage;
  }

  /// <summary>Gets the package that receives the merged contents.</summary>
  public string ReceivingPackage { get; }

  /// <summary>Gets the package whose contents are merged.</summary>
  public string MergedPackage { get; }
}
