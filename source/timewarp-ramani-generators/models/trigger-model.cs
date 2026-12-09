#region Purpose
// Equatable model of one Trigger: a signal type the machine reacts to, with its dense id.
#endregion
#region Design
// One TriggerModel per distinct signal type in the machine, in order of first use. Id is dense
// (0..n-1) so `(state, signalId)` compiles to jump tables. ConstName is the emitted constant
// (`<SimpleName>SignalId`, or `Signal<Id>SignalId` when two signal types share a simple name).
//
// UML 2.5.1 14.2.3.9.2: "In case of Signal Events, any occurrence of the same or compatible type as
// specified in the Trigger will match." Signal types in one machine may be related (a record
// deriving from another, or a record implementing several listed signal interfaces), so one signal
// can match several listed types. Rank is the number of other listed signal types this type
// converts to. Specificity order is Rank descending, then Id: a listed subtype always has a higher
// Rank than its listed supertypes, so it comes first. SignalIdOf returns the first listed type the
// signal matches in that order.
//
// FallbackIds lists, in specificity order, the later triggers the same signal may also match: the
// listed supertypes of this type, and the incomparable listed types that can share a subtype with
// it (an interface and another interface or an unsealed class). When the active state has no row
// for the current id, dispatch tries the next fallback the signal actually matches, so every
// matching trigger is tried, most specific first (review 060-002 M1). Rejected: a single nearest
// supertype (BaseId), which lost the second of two unrelated interfaces, so declaration order
// decided whether a compatible signal fired.
//
// Two incomparable triggers that can share a subtype, both handled in one state, would leave the
// winner to arm order. That is SM003 (nondeterministic transition), reported by the interpreter.
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed record TriggerModel
(
  int Id,
  string SignalTypeName,
  string SimpleName,
  string ConstName,
  int Rank,
  EquatableArray<int> FallbackIdsEquatableArray
);
