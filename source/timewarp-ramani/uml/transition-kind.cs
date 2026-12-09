#region Purpose
// UML 2.5.1 TransitionKind enumeration (14.5.12).
#endregion
#region Design
// Literal order follows Figure 14.1 (internal, local, external). External is the UML default.
// Internal is produced by `.Internal()`; local by `.GoToLocal(state)`.
//
// Internal:
// A self-transition that never exits or re-enters the source state.
//
// Local:
// A transition that does not exit its containing composite state.
//
// External:
// A transition that exits its source vertex. The UML default.
#endregion

namespace TimeWarp.Ramani.Uml;

public enum TransitionKind
{
  Internal,

  Local,

  External,
}
