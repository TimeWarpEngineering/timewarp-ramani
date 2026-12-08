#region Purpose
// Equatable model of one state invariant: its declared name and its condition.
#endregion
#region Design
// 060-007, UML 2.5.1 14.5.9 stateInvariant. Name is the `.Invariant(condition, name)` constant, the
// name an InvariantViolated event and a MachineInvariantViolatedException carry. Condition is the
// pure Func<TContext, bool> read like a guard (static method group or non-capturing lambda; SM020
// otherwise). Location is the `.Invariant(...)` call. A state's invariants are checked in
// declaration order.
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed record InvariantModel(string Name, ActivityModel ConditionActivityModel, LocationInfo LocationInfo);
