#region Purpose
// Equatable model of one `.Refuse<TSignal>(reason)` row of a state (task 008).
#endregion
#region Design
// SignalTypeName is fully qualified (global::), so the emitted type pattern binds wherever the
// machine lives. Reason is the constant reason text, emitted as a literal. Rank is the number of the
// state's other refused types this type converts to: the emitter orders the type patterns by Rank,
// descending, so a subtype's refusal is tried before its supertype's (most specific wins; C# would
// also reject the subsumed arm). Declaration order is the model's order (Mermaid, hash).
// Reason is the constant text. ReasonFactory is set instead when the row is `.Refuse<T>(Func<TContext, string>)`
// (task 034). It is null for a constant row, so a machine that declares none compares and hashes as before.
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed record RefusalModel
(
  string SignalTypeName,
  string SimpleName,
  string? Reason,
  int Rank,
  LocationInfo LocationInfo,
  ActivityModel? ReasonFactoryActivityModel = null
);
