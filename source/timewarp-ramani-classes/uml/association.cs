#region Purpose
// A binary association, aggregation or composition in a built class model.
#endregion
#region Design
// End1 is the whole when Kind is Shared or Composite. End2 is the part. A plain association has no whole.
// Binary only: n-ary associations are outside the spike.
//
// Kind:
// Gets whether the association is plain, shared or composite.
//
// End1:
// Gets the first end. For aggregation and composition this is the whole.
//
// End2:
// Gets the second end. For composition this is the part.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public sealed class Association
{
  internal Association(AggregationKind kind, AssociationEnd end1, AssociationEnd end2)
  {
    Kind = kind;
    End1 = end1;
    End2 = end2;
  }

  public AggregationKind Kind { get; }

  public AssociationEnd End1 { get; }

  public AssociationEnd End2 { get; }
}
