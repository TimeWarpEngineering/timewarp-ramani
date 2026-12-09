#region Purpose
// The value a generated record returns when one of its invariants does not hold.
#endregion
#region Design
// The predicate lives in the generated record, because it names that record's members and the
// record does not exist when the chain is compiled. This type is the shared result so every
// generated model reports a violation the same way. Name is the name passed to Invariant.
#endregion

namespace TimeWarp.Ramani.Classes;

public sealed record InvariantViolation(string Name);
