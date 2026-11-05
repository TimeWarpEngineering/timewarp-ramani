#region Purpose
// UML 2.5.1 FinalState metaclass: marks completion of its enclosing Region.
#endregion
#region Design
// 14.2.3.6 and 14.5.2. The 14.5.2.5 constraints are enforced by construction: the builder's
// `.Final(id)` takes no nested builder, so a FinalState can have no entry, exit or doActivity
// behavior, no regions, no submachine and no outgoing transitions. The base State is created
// with null behaviors.
#endregion

namespace TimeWarp.Ramani.Uml;

/// <summary>
/// A state whose entry completes the enclosing region (UML 2.5.1 FinalState, 14.2.3.6).
/// </summary>
public sealed class FinalState : State
{
  internal FinalState(Enum id)
    : base(id, entry: null, exit: null)
  {
  }
}
