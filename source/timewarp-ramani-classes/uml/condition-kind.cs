#region Purpose
// Whether an operation constraint is checked before the call or after it.
#endregion

#region Design
// Precondition:
// A precondition. It must hold on the pre-state before the operation runs.
//
// Postcondition:
// A postcondition. It must hold over the pre-state and the post-state after the operation runs.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

public enum ConditionKind
{
  Precondition,

  Postcondition,
}
