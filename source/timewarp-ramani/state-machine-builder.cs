#region Purpose
// Top-level fluent builder: `Machine.Named<TState, TContext>(name) ... .Build()`.
#endregion
#region Design
// Implements TimeWarp.Builder IBuilder<StateMachineDefinition>. Nested builders (StateBuilder,
// TransitionBuilder) follow the Nuru pattern: `.Done()` builds the nested part, hands it to the
// parent and returns the parent. A state or transition that never reaches `.Done()` is not part of
// the machine; the chain types make that hard, since Build exists only on this builder.
//
// Surface: Initial, State (with Entry, Exit, On<TSignal>()...), Final; Choice and Junction;
// `State(id, s => ...)` for composite states; Build. Every later UML feature is
// added by the child that owns it. 060-007 adds Defer, Invariant, OnViolation and OnCompletion on the
// state builder (decisions in StateBuilder Design); Build lowers them into State.DeferrableTriggers,
// State.Invariants and trigger-less completion Transitions. 060-008 adds Do and OnFault (StateBuilder
// Design); Build lowers them into State.DoActivityDelegate and Transitions on DoActivityFaulted with a
// FaultType. 060-009 adds EntryPoint, ExitPoint and Submachine<TMachine> here, ExitVia on the transition
// builders, and ViaEntry and ViaExit on the state builder (decisions in StateBuilder Design). Build
// lowers them into StateMachineDefinition.ConnectionPoints (entry point pseudostates with their one
// outgoing transition, exit point pseudostates as transition targets), State.SubmachineType and
// State.Connections (ConnectionPointReferences), and ViaExit transitions whose source is the exit
// reference.
//
// Task 008 adds Exhaustive and Signals here (state-machine-builder.exhaustive.cs) and Refuse and
// RefuseOthers on the state builder (state-builder.refusals.cs); Build lowers them into
// StateMachineDefinition.IsExhaustive and DeclaredSignals, and State.Refusals and
// State.RefuseOthersDelegate. Task 012 adds the machine-wide RefuseOthers here
// (state-machine-builder.refusals.cs); Build lowers it into StateMachineDefinition.RefuseOthersDelegate.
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
// source of truth that a journal cannot replay.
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
//
// Initial:
// Declares the initial pseudostate of the top region and the state it enters.
//
// State:
// Starts declaring a state. Call StateBuilder{TState, TContext}.Done to return here.
// Declares a state configured by configure: behaviors, transitions, and, for a composite state,
// its region (Initial, State, Final, History). The state is complete when the lambda returns; do
// not call StateBuilder{TState, TContext}.Done inside it.
//
// Submachine:
// Declares a submachine state (UML 2.5.1 14.2.3.4.7): a state whose behavior is TMachine,
// a generated Ramani machine that shares this machine's context type. configure declares its entry
// and exit behaviors, its own transitions (taken when the submachine does not handle a signal),
// and its connection point references (StateBuilder{TState, TContext}.ViaEntry(string),
// StateBuilder{TState, TContext}.ViaExit).
//
// EntryPoint:
// Declares an entry point of this machine (UML 2.5.1 14.2.3.7 entryPoint): a named way in
// for a containing submachine state's `.ViaEntry(name)`. Its one outgoing transition enters to.
//
// ExitPoint:
// Declares an exit point of this machine (UML 2.5.1 14.2.3.7 exitPoint): a named way out.
// A transition reaches it with `.ExitVia(name)`; the containing submachine state then takes the
// transition its `.ViaExit(name,...)` binds.
//
// Final:
// Declares a final state, which completes the top region when entered.
//
// Choice:
// Starts declaring a choice pseudostate: a dynamic conditional branch whose guards are evaluated
// after the source state is exited and the incoming effect has run (UML 2.5.1 14.2.3.7). Reach it
// with TransitionBuilder{TState, TContext, TSignal}.GoToChoice.
//
// Junction:
// Starts declaring a junction pseudostate: a static conditional branch whose guards are evaluated
// before the source state is exited (UML 2.5.1 14.2.3.7). Reach it with TransitionBuilder{TState,
// TContext, TSignal}.GoToJunction.
#endregion

namespace TimeWarp.Ramani;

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

  public StateBuilder<TState, TContext> State(TState id) => new(this, id);

  public StateMachineBuilder<TState, TContext> State(TState id, Action<StateBuilder<TState, TContext>> configure)
  {
    ArgumentNullException.ThrowIfNull(configure);
    StateBuilder<TState, TContext> stateBuilder = new(this, id, isConfiguredByLambda: true);
    configure(stateBuilder);
    AddState(stateBuilder.Complete());
    return this;
  }

  public StateMachineBuilder<TState, TContext> Submachine<TMachine>(TState id, Action<StateBuilder<TState, TContext>> configure)
    where TMachine : class
  {
    ArgumentNullException.ThrowIfNull(configure);
    StateBuilder<TState, TContext> stateBuilder = new(this, id, isConfiguredByLambda: true, typeof(TMachine));
    configure(stateBuilder);
    AddState(stateBuilder.Complete());
    return this;
  }

  public StateMachineBuilder<TState, TContext> EntryPoint(string name, TState to)
  {
    AddConnectionPoint(name, to);
    return this;
  }

  public StateMachineBuilder<TState, TContext> ExitPoint(string name)
  {
    AddConnectionPoint(name, target: null);
    return this;
  }

  public StateMachineBuilder<TState, TContext> Final(TState id)
  {
    AddState(new StateDeclaration<TState, TContext>(id, Entry: null, Exit: null, IsFinal: true, Transitions: []));
    return this;
  }

  public PseudostateBuilder<TState, TContext> Choice(string name)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    return new(this, name, PseudostateKind.Choice);
  }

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

  internal void AddPseudostate(PseudostateDeclaration<TState> pseudostateDeclaration)
  {
    foreach (PseudostateDeclaration<TState> existingPseudostateDeclaration in PseudostateDeclarations)
    {
      if (existingPseudostateDeclaration.Name == pseudostateDeclaration.Name)
      {
        throw DuplicateName(pseudostateDeclaration.Name);
      }
    }

    foreach (StateDeclaration<TState, TContext> stateDeclaration in StateDeclarations)
    {
      if (stateDeclaration.Id.ToString() == pseudostateDeclaration.Name)
      {
        throw DuplicateName(pseudostateDeclaration.Name);
      }
    }

    PseudostateDeclarations.Add(pseudostateDeclaration);
  }

  internal void AddState(StateDeclaration<TState, TContext> stateDeclaration)
  {
    foreach (StateDeclaration<TState, TContext> existingStateDeclaration in StateDeclarations)
    {
      if (EqualityComparer<TState>.Default.Equals(existingStateDeclaration.Id, stateDeclaration.Id))
      {
        throw new InvalidOperationException
        (
          $"Machine '{Name}': state '{stateDeclaration.Id}' is declared twice. " +
          "All the members of a Namespace are distinguishable (UML 2.5.1 7.8.10 members_distinguishable)."
        );
      }
    }

    foreach (PseudostateDeclaration<TState> pseudostateDeclaration in PseudostateDeclarations)
    {
      if (pseudostateDeclaration.Name == stateDeclaration.Id.ToString())
      {
        throw DuplicateName(pseudostateDeclaration.Name);
      }
    }

    StateDeclarations.Add(stateDeclaration);
  }

  private InvalidOperationException DuplicateName(string name) => new
  (
    $"Machine '{Name}': the vertex name '{name}' is declared twice. " +
    "All the members of a Namespace are distinguishable (UML 2.5.1 7.8.10 members_distinguishable)."
  );
}
