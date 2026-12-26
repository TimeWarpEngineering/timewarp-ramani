#region Purpose
// Built output of StateBuilder, handed to StateMachineBuilder by Done() or by the configure lambda
// of `.State(id, s => ...)`.
#endregion
#region Design
// Generic records keep the author's TState and Action<TContext> typed until Build lowers them into
// the non-generic UML model. Internal: not part of the authoring surface.
// Substates and Initial describe an implicit region. Named regions each have their own initial
// target and states. Build rejects a mix of the two forms and checks history defaults.
// Entries holds the entry references of a submachine state. Its exit bindings are in Transitions,
// where ViaExitName identifies the exit point they leave.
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
