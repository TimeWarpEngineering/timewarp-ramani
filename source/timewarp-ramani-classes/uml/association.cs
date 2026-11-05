#region Purpose
// A binary association, aggregation or composition in a built class model.
#endregion
#region Design
// End1 is the whole when Kind is Shared or Composite. End2 is the part. A plain association has no whole.
// Binary only: n-ary associations are outside the spike.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

/// <summary>
/// A binary association (UML 2.5.1 Association).
/// </summary>
public sealed class Association
{
  internal Association(AggregationKind kind, AssociationEnd end1, AssociationEnd end2)
  {
    Kind = kind;
    End1 = end1;
    End2 = end2;
  }

  /// <summary>Gets whether the association is plain, shared or composite.</summary>
  public AggregationKind Kind { get; }

  /// <summary>Gets the first end. For aggregation and composition this is the whole.</summary>
  public AssociationEnd End1 { get; }

  /// <summary>Gets the second end. For composition this is the part.</summary>
  public AssociationEnd End2 { get; }
}
