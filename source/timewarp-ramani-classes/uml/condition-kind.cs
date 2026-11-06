#region Purpose
// Whether an operation constraint is checked before the call or after it.
#endregion

namespace TimeWarp.Ramani.Classes.Uml;

/// <summary>
/// The role of an operation constraint (UML 2.5.1 9.6, Operation::precondition and Operation::postcondition).
/// </summary>
public enum ConditionKind
{
  /// <summary>A precondition. It must hold on the pre-state before the operation runs.</summary>
  Precondition,

  /// <summary>A postcondition. It must hold over the pre-state and the post-state after the operation runs.</summary>
  Postcondition,
}
