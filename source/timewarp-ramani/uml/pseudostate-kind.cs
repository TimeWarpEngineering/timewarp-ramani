#region Purpose
// UML 2.5.1 PseudostateKind enumeration (14.5.7).
#endregion
#region Design
// All ten literals are listed in spec order so later children do not renumber. The builder
// produces Initial, Choice and Junction.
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
