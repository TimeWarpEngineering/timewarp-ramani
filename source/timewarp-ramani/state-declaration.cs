#region Purpose
// Built output of StateBuilder, handed to StateMachineBuilder by Done() or by the configure lambda
// of `.State(id, s => ...)`.
#endregion
#region Design
// Generic records keep the author's TState and Action<TContext> typed until Build lowers them into
// the non-generic UML model. Internal: not part of the authoring surface.
// 060-006: Substates are the states of the state's one region (a composite state has at least one).
// Initial is that region's initial target, History its history pseudostate (null when none) and
// HistoryDefault the target of the history's default transition (null when none). Build checks them
// together, because a state's region is only complete when its builder is.
// 060-007: Deferred is the state's deferrable triggers (signal types, declaration order) and
// Invariants its state invariants (declaration order); both empty for a FinalState.
// 060-008: DoActivity is the state's `.Do(...)` (null when none): the activity delegate, its result
// type (null for a Task-returning activity) and the result behavior that applies the result on the pump.
// 060-009: Submachine is the type of a submachine state's machine (null for any other state), Entries
// its `.ViaEntry(...)` references (name and optional guard, declaration order) and ExitBindings its
// `.ViaExit(...)` transitions, each a TransitionDeclaration with ViaExitName set.
// 060-010: Regions are the state's named regions (`.Region(name, r => ...)`, declaration order), each a
// RegionDeclaration with its own initial target and states. A state with named regions has no Substates
// or Initial of its own (Build refuses the mix); RegionsOf gives both forms as one list of regions, the
// implicit region named after its state.
//
// RegionsOf:
// The state's regions: its named regions, or its implicit region when it has substates.
#endregion

namespace TimeWarp.Ramani;

internal sealed record StateDeclaration<TState, TContext>
(
  TState Id,
  Action<TContext>? Entry,
  Action<TContext>? Exit,
  bool IsFinal,
  IReadOnlyList<TransitionDeclaration<TState>> Transitions
)
  where TState : struct, Enum
{
  public IReadOnlyList<StateDeclaration<TState, TContext>> Substates { get; init; } = [];

  public TState? Initial { get; init; }

  public HistoryKind? HistoryKind { get; init; }

  public TState? HistoryDefault { get; init; }

  public IReadOnlyList<Type> Deferred { get; init; } = [];

  public IReadOnlyList<StateRefusal> Refusals { get; init; } = [];

  public Func<TContext, ISignal, string>? RefuseOthers { get; init; }

  public IReadOnlyList<InvariantDeclaration<TContext>> Invariants { get; init; } = [];

  public DoActivityDeclaration? DoActivityDeclaration { get; init; }

  public Type? SubmachineType { get; init; }

  public IReadOnlyList<EntryReferenceDeclaration<TContext>> Entries { get; init; } = [];

  public IReadOnlyList<RegionDeclaration<TState, TContext>> Regions { get; init; } = [];

  public IReadOnlyList<RegionDeclaration<TState, TContext>> RegionsOf() =>
    Regions.Count > 0 ? Regions : Substates.Count > 0 ? [new RegionDeclaration<TState, TContext>(Id.ToString(), Initial, Substates)] : [];
}

internal sealed record RegionDeclaration<TState, TContext>
(
  string Name,
  TState? Initial,
  IReadOnlyList<StateDeclaration<TState, TContext>> Substates
)
  where TState : struct, Enum;

internal sealed record EntryReferenceDeclaration<TContext>(string Name, Func<TContext, bool>? Guard);

internal sealed record DoActivityDeclaration(Delegate ActivityDelegate, Type? ResultType, Delegate? ResultDelegate);

internal sealed record InvariantDeclaration<TContext>(string Name, Func<TContext, bool> Condition);
