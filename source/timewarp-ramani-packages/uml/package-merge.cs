#region Purpose
// One package merge: the receiving package receives the merged package.
#endregion
#region Design
// A source-only package compiles into each consumer. Merge is that relationship: the receiver
// may depend on the merged package, and the merged package's bound names also count as the
// receiver's. This type records the relationship. It does not compute merged contents. PK005
// includes this edge. It cannot be marked AllowCycle, so a cycle that contains a merge is an error.
//
// ReceivingPackage:
// Gets the package that receives the merged contents.
//
// MergedPackage:
// Gets the package whose contents are merged.
#endregion

namespace TimeWarp.Ramani.Packages.Uml;

public sealed class PackageMerge
{
  internal PackageMerge(string receivingPackage, string mergedPackage)
  {
    ReceivingPackage = receivingPackage;
    MergedPackage = mergedPackage;
  }

  public string ReceivingPackage { get; }

  public string MergedPackage { get; }
}
