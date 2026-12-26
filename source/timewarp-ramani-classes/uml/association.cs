#region Purpose
// A binary association, aggregation or composition in a built class model.
#endregion
#region Design
// End1 is the whole when AggregationKind is Shared or Composite. End2 is the part. A plain association has no whole.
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
//
// Metaclass:
// Gets Metaclass.Association.
//
// Stereotypes:
// Gets the applied stereotypes, in the order Apply was called.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public sealed class Association : IStereotypedElement
{
  internal Association(AggregationKind aggregationKind, AssociationEnd end1AssociationEnd, AssociationEnd end2AssociationEnd, IReadOnlyList<AppliedStereotype> stereotypes)
  {
    AggregationKind = aggregationKind;
    End1AssociationEnd = end1AssociationEnd;
    End2AssociationEnd = end2AssociationEnd;
    Stereotypes = stereotypes;
  }

  public AggregationKind AggregationKind { get; }

  public AssociationEnd End1AssociationEnd { get; }

  public AssociationEnd End2AssociationEnd { get; }

  public Metaclass Metaclass => Metaclass.Association;

  public IReadOnlyList<AppliedStereotype> Stereotypes { get; }
}
