#region Purpose
// UML AggregationKind on an association: none, shared or composite.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

/// <summary>
/// How an association aggregates (UML 2.5.1 AggregationKind).
/// </summary>
public enum AggregationKind
{
  /// <summary>A plain association. Neither end is a whole.</summary>
  None,

  /// <summary>Shared aggregation. The first end is the whole and the part may be shared.</summary>
  Shared,

  /// <summary>Composite aggregation. The first end is the composite and the second end is the part.</summary>
  Composite,
}
