#region Purpose
// Fluent builder for one named region of a state: `.Region("name", r => r.Initial(..).State(..).Final(..))`,
// so a state with two or more regions is an orthogonal state.
#endregion
#region Design
// UML 2.5.1 14.2.3.4.1: "A State that has more than one Region is an orthogonal State", and 14.2.3.2:
// each Region owns its own vertices, transitions and initial pseudostate. A region is declared on the
// owning state's builder, `.State(S.X, s => s.Region("a", r => ...).Region("b", r => ...))`, as the task
// asks. The lambda form matches the composite-state form of 060-006: the region is complete when the
// lambda returns and there is no `.Done()`.
// Surface: Initial, State (configure lambda) and Final, the verbs the implicit region of a composite
// state already has. Deliberately absent (decisions, with the generator's SM026 for the rest of the
// feature set):
// - History: a history pseudostate belongs to one region (14.5.8.6). Restoring an orthogonal state's
//   configuration from history needs one remembered configuration per region; no example needs it,
//   so a named region has none yet. A call does not bind.
// - Submachine states inside a region: 060-009's submachine plumbing runs one submachine per active
//   leaf; a later child combines the two.
// - The phase-1 `.State(id)...Done()` form: Done returns to the machine builder, which would add the
//   state at the top level.
// The region name is a non-empty string, unique among the regions of its state (7.8.10
// members_distinguishable); Build checks it. Names are kept as written: they appear in messages and in
// the definition hash, not in generated member names.
// A state uses either its implicit region (Initial/State/Final/History on its own builder) or
// named regions, never both: an implicit region beside named ones would be a region with no name whose
// order among the others the chain does not show. Build throws, and the generator reports SM023.
//
// Initial:
// Declares the region's initial pseudostate and the substate it enters on default entry (UML 2.5.1
// 14.2.3.4.5).
//
// State:
// Declares a state of this region, configured by configure. The state is complete when the lambda
// returns.
//
// Final:
// Declares a final state of this region. The region is complete when it is entered; the owning
// state completes when every one of its regions is complete (UML 2.5.1 14.2.3.6, 14.2.3.8.3).
#endregion

namespace TimeWarp.Ramani;

public sealed class RegionBuilder<TState, TContext>
  where TState : struct, Enum
{
  private readonly StateMachineBuilder<TState, TContext> MachineStateMachineBuilder;
  private readonly TState Owner;
  private readonly string Name;
  private readonly List<StateDeclaration<TState, TContext>> Substates = [];
  private TState? InitialTarget;

  internal RegionBuilder(StateMachineBuilder<TState, TContext> machineStateMachineBuilder, TState owner, string name)
  {
    MachineStateMachineBuilder = machineStateMachineBuilder;
    Owner = owner;
    Name = name;
  }

  public RegionBuilder<TState, TContext> Initial(TState target)
  {
    if (InitialTarget is not null)
    {
      throw new InvalidOperationException
      (
        $"State '{Owner}', region '{Name}': the region already has an initial pseudostate targeting '{InitialTarget}'. " +
        "A Region can have at most one initial Vertex (UML 2.5.1 14.5.8.6 initial_vertex)."
      );
    }

    InitialTarget = target;
    return this;
  }

  public RegionBuilder<TState, TContext> State(TState id, Action<StateBuilder<TState, TContext>> configure)
  {
    ArgumentNullException.ThrowIfNull(configure);
    StateBuilder<TState, TContext> stateBuilder = new(MachineStateMachineBuilder, id, isConfiguredByLambda: true);
    configure(stateBuilder);
    Add(stateBuilder.Complete());
    return this;
  }

  public RegionBuilder<TState, TContext> Final(TState id)
  {
    Add(new StateDeclaration<TState, TContext>(id, Entry: null, Exit: null, IsFinal: true, Transitions: []));
    return this;
  }

  internal RegionDeclaration<TState, TContext> Complete() => new(Name, InitialTarget, Substates.ToArray());

  private void Add(StateDeclaration<TState, TContext> stateDeclaration)
  {
    foreach (StateDeclaration<TState, TContext> existingStateDeclaration in Substates)
    {
      if (EqualityComparer<TState>.Default.Equals(existingStateDeclaration.Id, stateDeclaration.Id))
      {
        throw new InvalidOperationException
        (
          $"State '{Owner}', region '{Name}': state '{stateDeclaration.Id}' is declared twice. " +
          "All the members of a Namespace are distinguishable (UML 2.5.1 7.8.10 members_distinguishable)."
        );
      }
    }

    Substates.Add(stateDeclaration);
  }
}
