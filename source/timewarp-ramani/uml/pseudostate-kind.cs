#region Purpose
// UML 2.5.1 PseudostateKind enumeration (14.5.7).
#endregion
#region Design
// All ten literals are listed in spec order so later children do not renumber. The builder
// produces Initial (060-001), Choice and Junction (060-004).
#endregion

namespace TimeWarp.Ramani.Uml;

/// <summary>
/// The kind of a <see cref="Pseudostate"/> (UML 2.5.1 PseudostateKind, 14.5.7).
/// </summary>
public enum PseudostateKind
{
  /// <summary>The default starting point of a region.</summary>
  Initial,

  /// <summary>The most recent active configuration of the owning region.</summary>
  DeepHistory,

  /// <summary>The most recent active direct substate of the owning region.</summary>
  ShallowHistory,

  /// <summary>Merges transitions from orthogonal regions.</summary>
  Join,

  /// <summary>Splits a transition into orthogonal regions.</summary>
  Fork,

  /// <summary>A static conditional branch.</summary>
  Junction,

  /// <summary>A dynamic conditional branch.</summary>
  Choice,

  /// <summary>A named way into a state machine or composite state.</summary>
  EntryPoint,

  /// <summary>A named way out of a state machine or composite state.</summary>
  ExitPoint,

  /// <summary>Terminates the state machine execution.</summary>
  Terminate,
}
