#region Purpose
// Top-level fluent builder: `Machine.Named<TState, TContext>(name) ... .Build()`.
#endregion
#region Design
// Implements TimeWarp.Builder IBuilder<StateMachineDefinition>. Nested builders (StateBuilder,
// TransitionBuilder) follow the Nuru pattern: `.Done()` builds the nested part, hands it to the
// parent and returns the parent. A state or transition that never reaches `.Done()` is not part of
// the machine; the chain types make that hard, since Build exists only on this builder.
//
// Surface: Initial, State (with Entry, Exit, On<TSignal>()...), Final (060-002); Choice and Junction
// (060-004); `State(id, s => ...)` for composite states (060-006); Build. Every later UML feature is
// added by the child that owns it. 060-007 adds Defer, Invariant, OnViolation and OnCompletion on the
// state builder (decisions in StateBuilder Design); Build lowers them into State.DeferrableTriggers,
// State.Invariants and trigger-less completion Transitions. 060-008 adds Do and OnFault (StateBuilder
// Design); Build lowers them into State.DoActivity and Transitions on DoActivityFaulted with a FaultType.
// 060-009 adds EntryPoint, ExitPoint and Submachine<TMachine> here, ExitVia on the transition builders,
// and ViaEntry and ViaExit on the state builder (decisions in StateBuilder Design). Build lowers them into
// StateMachineDefinition.ConnectionPoints (entry point pseudostates with their one outgoing transition,
// exit point pseudostates as transition targets), State.Submachine and State.Connections
// (ConnectionPointReferences), and ViaExit transitions whose source is the exit reference.
//
// Task 008 adds Exhaustive and Signals here (state-machine-builder.exhaustive.cs) and Refuse and
// RefuseOthers on the state builder (state-builder.refusals.cs); Build lowers them into
// StateMachineDefinition.IsExhaustive and DeclaredSignals, and State.Refusals and State.RefuseOthers.
// Task 012 adds the machine-wide RefuseOthers here (state-machine-builder.refusals.cs); Build lowers it
// into StateMachineDefinition.RefuseOthers.
//
// Build and the UML 2.5.1 rules it enforces are in state-machine-builder.build.cs; the checks and
// target resolution it calls are in state-machine-builder.resolve.cs.
//
// Phase 2 decisions (060-004; each also in the task's Results with the rejected options):
//
// Context ownership. The context object stays what 060-002 made it: one mutable object, bound by
// Start or Restore, passed to every behavior and guard. Only behaviors (entry, exit, effect) change
// it; guards only read it. It holds what the machine owns (ganda's claim record in the claim
// example). Rejected: an immutable snapshot record the host refreshes before each signal. It would
// make the host, not the machine, the owner of machine data, and a refreshed snapshot is a second
// source of truth that a journal (060-005) cannot replay.
//
// Impure facts (example.md questions 1 and 2). Ganda's guards read git, GitHub and the process
// table (merge proof, `IsDeadPidOnThisMachine`). In Ramani the host observes those facts before it
// sends the signal and puts them in the signal payload (`MoveDone(MergeProof Proof)`,
// `Claim(Identity, HostFacts)`). Guards are then pure functions of (context, signal): the same
// journaled signal against the same configuration gives the same transition on replay, and an
// optimistic-concurrency retry (ganda's CAS loop, question 4) can re-run a step safely. The retry
// loop belongs to the host, not the machine. Rejected: facts in the context snapshot (not
// journaled with the step, see above); live reads inside guards (not replayable, and they break the
// UML rule that guards have no side effects and may be evaluated more than once).
//
// Overlapping guards (14.2.3.9.3, 14.2.3.9.4). Transitions of one state on one trigger conflict, and
// UML gives them no priority: when several are enabled, one is chosen arbitrarily. Ramani requires
// them to be mutually exclusive instead, with an explicit `.Else()` for the fallback:
// - compile time: an unguarded transition beside any other on the same trigger is SM003 (it is
//   always enabled, so it provably overlaps); the same guard twice is SM002;
// - run time: the generated dispatch evaluates every sibling guard (they are pure) and throws when
//   more than one holds, before any exit behavior runs. Failing fast is a deliberate deviation from
//   the arbitrary choice, as the parent draft planned.
// Rejected: `.Priority(n)` and declaration order. Both encode the arbitrary choice as a hidden
// ordering the diagram cannot show (UML priority comes only from state nesting), and ganda's
// claim rows that rely on order (`IsHeldBySession` before `MayResume`) are clearer written as
// exclusive guards. Choice and junction branches follow the same rule.
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// Builds a <see cref="StateMachineDefinition"/> from a fluent chain.
/// </summary>
/// <typeparam name="TState">The enum whose members are the state ids.</typeparam>
/// <typeparam name="TContext">The type passed to the machine's behaviors.</typeparam>
public sealed partial class StateMachineBuilder<TState, TContext> : IBuilder<StateMachineDefinition>
  where TState : struct, Enum
{
  private readonly string Name;
  private readonly List<StateDeclaration<TState, TContext>> StateDeclarations = [];
  private readonly List<PseudostateDeclaration<TState>> PseudostateDeclarations = [];
  private readonly List<(string Name, TState? Target)> ConnectionPointDeclarations = [];
  private TState? InitialTarget;

  internal StateMachineBuilder(string name)
  {
    Name = name;
  }

  /// <summary>
  /// Declares the initial pseudostate of the top region and the state it enters.
  /// </summary>
  /// <param name="target">The state entered on default activation.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when an initial state is already declared.</exception>
  public StateMachineBuilder<TState, TContext> Initial(TState target)
  {
    if (InitialTarget is not null)
    {
      throw new InvalidOperationException
      (
        $"Machine '{Name}': the region already has an initial pseudostate targeting '{InitialTarget}'. " +
        "A Region can have at most one initial Vertex (UML 2.5.1 14.5.8.6 initial_vertex)."
      );
    }

    InitialTarget = target;
    return this;
  }

  /// <summary>
  /// Starts declaring a state. Call <see cref="StateBuilder{TState, TContext}.Done"/> to return here.
  /// </summary>
  /// <param name="id">The state id.</param>
  /// <returns>The nested state builder.</returns>
  public StateBuilder<TState, TContext> State(TState id) => new(this, id);

  /// <summary>
  /// Declares a state configured by <paramref name="configure"/>: behaviors, transitions, and, for a
  /// composite state, its region (Initial, State, Final, History). The state is complete when the
  /// lambda returns; do not call <see cref="StateBuilder{TState, TContext}.Done"/> inside it (060-006).
  /// </summary>
  /// <param name="id">The state id, unique in the machine.</param>
  /// <param name="configure">Configures the state.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the id is already declared, or a transition in the lambda is not completed.</exception>
  public StateMachineBuilder<TState, TContext> State(TState id, Action<StateBuilder<TState, TContext>> configure)
  {
    ArgumentNullException.ThrowIfNull(configure);
    StateBuilder<TState, TContext> state = new(this, id, isConfiguredByLambda: true);
    configure(state);
    AddState(state.Complete());
    return this;
  }

  /// <summary>
  /// Declares a submachine state (UML 2.5.1 14.2.3.4.7, 060-009): a state whose behavior is
  /// <typeparamref name="TMachine"/>, a generated Ramani machine that shares this machine's context type.
  /// <paramref name="configure"/> declares its entry and exit behaviors, its own transitions (taken when
  /// the submachine does not handle a signal), and its connection point references
  /// (<see cref="StateBuilder{TState, TContext}.ViaEntry(string)"/>, <see cref="StateBuilder{TState, TContext}.ViaExit"/>).
  /// </summary>
  /// <typeparam name="TMachine">The generated machine class used as the submachine.</typeparam>
  /// <param name="id">The submachine state id, unique in the machine.</param>
  /// <param name="configure">Configures the submachine state.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the id is already declared, or a transition in the lambda is not completed.</exception>
  public StateMachineBuilder<TState, TContext> Submachine<TMachine>(TState id, Action<StateBuilder<TState, TContext>> configure)
    where TMachine : class
  {
    ArgumentNullException.ThrowIfNull(configure);
    StateBuilder<TState, TContext> state = new(this, id, isConfiguredByLambda: true, typeof(TMachine));
    configure(state);
    AddState(state.Complete());
    return this;
  }

  /// <summary>
  /// Declares an entry point of this machine (UML 2.5.1 14.2.3.7 entryPoint, 060-009): a named way in for
  /// a containing submachine state's <c>.ViaEntry(name)</c>. Its one outgoing transition enters <paramref name="to"/>.
  /// </summary>
  /// <param name="name">The entry point name: letters, digits and underscores, starting with a letter.</param>
  /// <param name="to">The state entered through this entry point.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the name is already a connection point of this machine.</exception>
  public StateMachineBuilder<TState, TContext> EntryPoint(string name, TState to)
  {
    AddConnectionPoint(name, to);
    return this;
  }

  /// <summary>
  /// Declares an exit point of this machine (UML 2.5.1 14.2.3.7 exitPoint, 060-009): a named way out. A
  /// transition reaches it with <c>.ExitVia(name)</c>; the containing submachine state then takes the
  /// transition its <c>.ViaExit(name, ...)</c> binds.
  /// </summary>
  /// <param name="name">The exit point name: letters, digits and underscores, starting with a letter.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the name is already a connection point of this machine.</exception>
  public StateMachineBuilder<TState, TContext> ExitPoint(string name)
  {
    AddConnectionPoint(name, target: null);
    return this;
  }

  /// <summary>
  /// Declares a final state, which completes the top region when entered.
  /// </summary>
  /// <param name="id">The state id.</param>
  /// <returns>This builder.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the id is already declared.</exception>
  public StateMachineBuilder<TState, TContext> Final(TState id)
  {
    AddState(new StateDeclaration<TState, TContext>(id, Entry: null, Exit: null, IsFinal: true, Transitions: []));
    return this;
  }

  /// <summary>
  /// Starts declaring a choice pseudostate: a dynamic conditional branch whose guards are evaluated
  /// after the source state is exited and the incoming effect has run (UML 2.5.1 14.2.3.7).
  /// Reach it with <see cref="TransitionBuilder{TState, TContext, TSignal}.GoToChoice"/>.
  /// </summary>
  /// <param name="name">The choice name, unique among the machine's vertices.</param>
  /// <returns>The nested pseudostate builder.</returns>
  public PseudostateBuilder<TState, TContext> Choice(string name)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    return new(this, name, PseudostateKind.Choice);
  }

  /// <summary>
  /// Starts declaring a junction pseudostate: a static conditional branch whose guards are evaluated
  /// before the source state is exited (UML 2.5.1 14.2.3.7).
  /// Reach it with <see cref="TransitionBuilder{TState, TContext, TSignal}.GoToJunction"/>.
  /// </summary>
  /// <param name="name">The junction name, unique among the machine's vertices.</param>
  /// <returns>The nested pseudostate builder.</returns>
  public PseudostateBuilder<TState, TContext> Junction(string name)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    return new(this, name, PseudostateKind.Junction);
  }

  private void AddConnectionPoint(string name, TState? target)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    if (!IsConnectionPointName(name))
    {
      throw new ArgumentException
      (
        $"Machine '{Name}': the connection point name '{name}' must start with a letter and hold only letters, digits and underscores; " +
        "it names the generated EnterVia_ and ExitedVia_ members.",
        nameof(name)
      );
    }

    foreach ((string existing, _) in ConnectionPointDeclarations)
    {
      if (existing == name)
      {
        throw new InvalidOperationException
        (
          $"Machine '{Name}': the connection point '{name}' is declared twice. " +
          "All the members of a Namespace are distinguishable (UML 2.5.1 7.8.10 members_distinguishable)."
        );
      }
    }

    ConnectionPointDeclarations.Add((name, target));
  }

  internal static bool IsConnectionPointName(string name)
  {
    if (name.Length == 0 || !char.IsLetter(name[0]))
    {
      return false;
    }

    foreach (char c in name)
    {
      if (!char.IsLetterOrDigit(c) && c != '_')
      {
        return false;
      }
    }

    return true;
  }

  internal void AddPseudostate(PseudostateDeclaration<TState> declaration)
  {
    foreach (PseudostateDeclaration<TState> existing in PseudostateDeclarations)
    {
      if (existing.Name == declaration.Name)
      {
        throw DuplicateName(declaration.Name);
      }
    }

    foreach (StateDeclaration<TState, TContext> state in StateDeclarations)
    {
      if (state.Id.ToString() == declaration.Name)
      {
        throw DuplicateName(declaration.Name);
      }
    }

    PseudostateDeclarations.Add(declaration);
  }

  internal void AddState(StateDeclaration<TState, TContext> declaration)
  {
    foreach (StateDeclaration<TState, TContext> existing in StateDeclarations)
    {
      if (EqualityComparer<TState>.Default.Equals(existing.Id, declaration.Id))
      {
        throw new InvalidOperationException
        (
          $"Machine '{Name}': state '{declaration.Id}' is declared twice. " +
          "All the members of a Namespace are distinguishable (UML 2.5.1 7.8.10 members_distinguishable)."
        );
      }
    }

    foreach (PseudostateDeclaration<TState> pseudostate in PseudostateDeclarations)
    {
      if (pseudostate.Name == declaration.Id.ToString())
      {
        throw DuplicateName(pseudostate.Name);
      }
    }

    StateDeclarations.Add(declaration);
  }

  private InvalidOperationException DuplicateName(string name) => new
  (
    $"Machine '{Name}': the vertex name '{name}' is declared twice. " +
    "All the members of a Namespace are distinguishable (UML 2.5.1 7.8.10 members_distinguishable)."
  );
}
