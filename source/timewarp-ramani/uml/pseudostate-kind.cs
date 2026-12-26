#region Purpose
// UML 2.5.1 PseudostateKind enumeration (14.5.7).
#endregion
#region Design
// The literals follow spec order. The builder creates initial, choice, junction, deep and shallow
// history, entry point and exit point pseudostates.
//
// Initial:
// The default starting point of a region.
//
// DeepHistory:
// The most recent active configuration of the owning region.
//
// ShallowHistory:
// The most recent active direct substate of the owning region.
//
// Fork:
// Splits a transition into orthogonal regions.
//
// EntryPoint:
// A named way into a state machine or composite state.
//
// ExitPoint:
// A named way out of a state machine or composite state.
#endregion

namespace TimeWarp.Ramani.Uml;

public enum PseudostateKind
{
  Initial,

  DeepHistory,

  ShallowHistory,

  Join,

  Fork,

  Junction,

  Choice,

  EntryPoint,

  ExitPoint,

  Terminate,
}
