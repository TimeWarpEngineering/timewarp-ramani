#region Purpose
// The value a generated record returns when one of its invariants does not hold.
#endregion
#region Design
// The predicate lives in the generated record, because it names that record's members and the
// record does not exist when the chain is compiled. This type is the shared result so every
// generated model reports a violation the same way. Name is the name passed to Invariant.
#endregion

namespace TimeWarp.Ramani.Classes;

/// <summary>
/// One failed class invariant, named as declared on the class.
/// </summary>
/// <param name="Name">The invariant name passed to <c>Invariant</c>.</param>
public sealed record InvariantViolation(string Name);
