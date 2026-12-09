#region Purpose
// A binary association, aggregation or composition in a built class model.
#endregion
#region Design
// End1 is the whole when Kind is Shared or Composite. End2 is the part. A plain association has no whole.
// Binary only: n-ary associations are outside the spike.
//
// AggregationKind:
// Gets whether the association is plain, shared or composite.
//
// End1AssociationEnd:
// Gets the first end. For aggregation and composition this is the whole.
//
// End2AssociationEnd:
// Gets the second end. For composition this is the part.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public sealed class Association
{
  internal Association(AggregationKind aggregationKind, AssociationEnd end1AssociationEnd, AssociationEnd end2AssociationEnd)
  {
    AggregationKind = aggregationKind;
    End1AssociationEnd = end1AssociationEnd;
    End2AssociationEnd = end2AssociationEnd;
  }

  public AggregationKind AggregationKind { get; }

  public AssociationEnd End1AssociationEnd { get; }

  public AssociationEnd End2AssociationEnd { get; }
}
