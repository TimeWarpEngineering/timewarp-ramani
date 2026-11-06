#region Purpose
// UML 2.5.1 TransitionKind enumeration (14.5.12).
#endregion
#region Design
// Literal order follows Figure 14.1 (internal, local, external). External is the UML default.
// Internal is produced by `.Internal()` (060-004); local by `.GoToLocal(state)` (060-006).
#endregion

namespace TimeWarp.Ramani.Uml;

/// <summary>
/// How a <see cref="Transition"/> relates to its source (UML 2.5.1 TransitionKind, 14.2.3.8.1).
/// </summary>
public enum TransitionKind
{
  /// <summary>A self-transition that never exits or re-enters the source state.</summary>
  Internal,

  /// <summary>A transition that does not exit its containing composite state.</summary>
  Local,

  /// <summary>A transition that exits its source vertex. The UML default.</summary>
  External,
}
