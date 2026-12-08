#region Purpose
// UML AggregationKind on an association: none, shared or composite.
#endregion

#region Design
// None:
// A plain association. Neither end is a whole.
//
// Shared:
// Shared aggregation. The first end is the whole and the part may be shared.
//
// Composite:
// Composite aggregation. The first end is the composite and the second end is the part.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public enum AggregationKind
{
  None,

  Shared,

  Composite,
}
