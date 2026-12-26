#region Purpose
// Identifies one fired row within a machine definition.
#endregion
#region Design
// State rows use the state name and zero-based declaration order, including ViaExit bindings.
// Choice and junction rows use the pseudostate name and branch ordinal. An initial row uses
// its target state name and a history default uses its composite's name. Both have ordinal zero.
#endregion

namespace TimeWarp.Ramani;

public readonly record struct FiredTransition(string Source, int Ordinal, PseudostateKind? PseudostateKind = null);
