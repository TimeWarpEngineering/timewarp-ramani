#region Purpose
// Which history pseudostate `.History(kind, @default)` declares in a composite state's region.
#endregion
#region Design
// UML 2.5.1 14.2.3.7 and 14.5.7: shallowHistory remembers the most recent active direct substate of
// its Region; deepHistory remembers the most recent active state configuration of its Region, all
// levels down. The two literals map to PseudostateKind.ShallowHistory and PseudostateKind.DeepHistory
// in the built model. A separate authoring enum keeps the builder from accepting the eight other
// PseudostateKind literals, which `.History(...)` cannot declare. 060-006.
//
// Shallow:
// Restores the most recent active direct substate, entered by default entry.
//
// Deep:
// Restores the most recent active state configuration, all levels down.
#endregion

namespace TimeWarp.Ramani;

public enum HistoryKind
{
  Shallow,

  Deep,
}
