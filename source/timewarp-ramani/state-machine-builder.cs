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
// UML 2.5.1 rules enforced here, each with a conformance test in tests/timewarp-ramani-tests:
// - 14.5.8.6 Region initial_vertex: at most one initial vertex. A second `.Initial` throws.
// - 14.2.3.2 default activation: a region with no initial pseudostate has no defined default
//   activation. Ramani deems it ill defined and Build throws (the spec names this option; the
//   rejected alternative, an inactive region, has no meaning for a top region). 060-002 adds the
//   compile-time diagnostic SM004.
// - 7.8.10 Namespace members_distinguishable: a state id is declared once (State or Final).
// - 14.5.11.8 transition_vertices: every transition target, and the initial target, is a vertex of
//   this machine. Build throws on an undeclared target.
// - 14.5.6.7 initial_vertex and outgoing_from_initial, 14.5.11.8 initial_transition: the initial
//   pseudostate gets exactly one outgoing transition with no trigger and no guard.
// - Figure 14.1: transitions default to kind external.
// - 14.5.11.8 state_is_internal (060-004): an internal transition's target is its source State.
// - 14.5.6.7 choice_vertex and junction_vertex (060-004): a choice or junction has at least one
//   incoming and one outgoing transition. 7.8.10: its name is distinct from every other vertex name.
// Hierarchy rules (060-006), checked by Build over every region:
// - 7.8.10 members_distinguishable, widened: a state id is declared once in the whole machine, not
//   only in its region. The id is an enum member and the generated machine names a state by it
//   alone (State, Configuration, Restore), so two regions cannot reuse one.
// - 14.2.3.2 / 14.2.3.4.5 default entry: a composite state's region needs an initial pseudostate,
//   like the top region (SM004); Ramani deems a region without one ill defined, for the same reason.
//   The initial transition targets a direct substate of its own region. Rejected: a deeper target,
//   which UML does not forbid but which no example needs; default entry stays one level per region.
// - 14.2.3.7: a history pseudostate only in a composite state (SM007); its default transition
//   targets a state inside that composite (14.5.6.7 history_vertices: at most one outgoing).
// - 14.5.11.8 state_is_local: a local transition's source is a composite state, and Ramani requires
//   its target to be a state inside it (the source is not exited, so the target must be within).
// - GoToHistory names a composite state that declares `.History(...)`.
// Submachine rules (060-009), each with a test in builder/state-machine-builder.submachine.cs:
// - 14.5.9.8 submachine_or_regions: a submachine state declares no region (the state builder throws).
// - 14.5.9.8 submachine_states: only a submachine state has connection point references (ViaEntry,
//   ViaExit throw on any other state).
// - 14.5.10 connection_points and 7.8.10: entry and exit points are pseudostates of those kinds, named
//   apart; a name is a C# identifier fragment (letters, digits, underscores), since it names generated
//   members.
// - 14.5.11.8 transition_vertices: ExitVia names a declared exit point; an entry point's target is a
//   declared state.
// - 14.2.3.4.7: the submachine type is a generated machine over this machine's context type.
// The rules that need the submachine's own definition (its entry and exit point names, recursion) are
// compile-time only: SM017, SM018, SM021 (RamaniGenerator.Resolve).
// Region rules (060-010), each with a test in builder/state-machine-builder.regions.cs:
// - 14.2.3.2: each named region (`.Region(name, r => ...)`) has its own initial pseudostate, which
//   targets a direct substate of that region; Build lowers each into a Region owned by the State, so a
//   State with two or more is orthogonal (14.2.3.4.1). A transition belongs to its source's region.
// - 7.8.10: region names are distinct within a state; a state id is still unique in the whole machine.
// - A state declares named regions or its implicit region, never both; named regions carry no history
//   pseudostate yet (RegionBuilder Design).
// - SM011 (14.2.3.7 fork): a transition whose source and target sit in two regions of one orthogonal
//   state is refused. A transition that leaves the orthogonal state, re-enters it, or enters one of its
//   regions from outside is not a cross-region transition.
// Choice and junction are vertices of the top region. A compound transition through one from a
// nested state exits up to the top region, and the branch target is entered from there (14.2.3.9.6).
// Failures throw InvalidOperationException at authoring time, like Taratibu's RoutineBuilder.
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
public sealed class StateMachineBuilder<TState, TContext> : IBuilder<StateMachineDefinition>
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

  /// <summary>
  /// Builds the state machine definition.
  /// </summary>
  /// <returns>The definition.</returns>
  /// <exception cref="InvalidOperationException">Thrown when the machine is ill formed.</exception>
  public StateMachineDefinition Build()
  {
    if (InitialTarget is not TState initialTarget)
    {
      throw new InvalidOperationException
      (
        $"Machine '{Name}': the region has no initial pseudostate. Call .Initial(state). " +
        "Ramani deems a region without one ill defined (UML 2.5.1 14.2.3.2 default activation)."
      );
    }

    // Every state of every region, with its parent (null for the top region), in declaration order.
    List<StateDeclaration<TState, TContext>> declarations = [];
    Dictionary<TState, TState?> parents = [];
    Dictionary<TState, int> regionIndexes = [];
    Flatten(StateDeclarations, parent: null, regionIndex: 0, declarations, parents, regionIndexes);

    Dictionary<TState, State> states = [];
    foreach (StateDeclaration<TState, TContext> declaration in declarations)
    {
      foreach (PseudostateDeclaration<TState> pseudostate in PseudostateDeclarations)
      {
        if (pseudostate.Name == declaration.Id.ToString())
        {
          throw DuplicateName(pseudostate.Name);
        }
      }

      State state = declaration.IsFinal
        ? new FinalState(declaration.Id)
        : new State(declaration.Id, declaration.Entry, declaration.Exit, DeferrableTriggersOf(declaration), InvariantsOf(declaration))
        {
          DoActivity = declaration.DoActivity?.Activity,
          Submachine = declaration.Submachine,
        };
      states.Add(declaration.Id, state);
    }

    if (parents.TryGetValue(initialTarget, out TState? initialParent) && initialParent is not null)
    {
      throw new InvalidOperationException
      (
        $"Machine '{Name}': the initial pseudostate targets '{initialTarget}', which is not a state of the top region. " +
        "Ramani's initial transition targets a direct substate of its own region (UML 2.5.1 14.2.3.4.5 default entry)."
      );
    }

    // Region vertices: the initial pseudostate of each region of each composite state (060-010: one per
    // named region), and the history pseudostate of an implicit region.
    Dictionary<(TState State, int Region), Pseudostate> initials = [];
    Dictionary<TState, Pseudostate> histories = [];
    foreach (StateDeclaration<TState, TContext> declaration in declarations)
    {
      CheckRegion(declaration, parents, regionIndexes);
      for (int index = 0; index < declaration.RegionsOf().Count; index++)
      {
        initials.Add((declaration.Id, index), new Pseudostate(PseudostateKind.Initial));
      }

      if (declaration.History is HistoryKind kind)
      {
        histories.Add(declaration.Id, new Pseudostate(kind == HistoryKind.Deep ? PseudostateKind.DeepHistory : PseudostateKind.ShallowHistory));
      }
    }

    Dictionary<string, Pseudostate> pseudostates = new(StringComparer.Ordinal);
    foreach (PseudostateDeclaration<TState> declaration in PseudostateDeclarations)
    {
      pseudostates.Add(declaration.Name, new Pseudostate(declaration.Kind, declaration.Name));
    }

    Pseudostate initial = new(PseudostateKind.Initial);
    List<Transition> topTransitions =
    [
      new Transition(initial, Resolve(states, initialTarget, "the initial pseudostate"), TransitionKind.External, [])
    ];

    // 060-009: entry and exit points (14.5.10 connectionPoint). An entry point has one outgoing transition.
    Dictionary<string, Pseudostate> exitPoints = new(StringComparer.Ordinal);
    List<Pseudostate> connectionPoints = [];
    foreach ((string pointName, TState? pointTarget) in ConnectionPointDeclarations)
    {
      Pseudostate point = new(pointTarget is null ? PseudostateKind.ExitPoint : PseudostateKind.EntryPoint, pointName);
      connectionPoints.Add(point);
      if (pointTarget is TState pointState)
      {
        topTransitions.Add(new Transition(point, Resolve(states, pointState, $"entry point '{pointName}'"), TransitionKind.External, []));
      }
      else
      {
        exitPoints.Add(pointName, point);
      }
    }

    // 060-009: the connection point references of each submachine state (14.2.3.5); entry first.
    Dictionary<(TState State, string ExitPoint), ConnectionPointReference> exitReferences = [];
    foreach (StateDeclaration<TState, TContext> declaration in declarations)
    {
      if (declaration.Submachine is not Type submachine)
      {
        continue;
      }

      ThrowIfContextDiffers(declaration.Id, submachine);
      State owner = states[declaration.Id];
      List<ConnectionPointReference> references = [];
      foreach (EntryReferenceDeclaration<TContext> entry in declaration.Entries)
      {
        references.Add(new ConnectionPointReference(entry.Name, PseudostateKind.EntryPoint, owner, entry.Guard));
      }

      foreach (TransitionDeclaration<TState> binding in declaration.Transitions)
      {
        if (binding.ViaExitName is string exitName && !exitReferences.ContainsKey((declaration.Id, exitName)))
        {
          ConnectionPointReference reference = new(exitName, PseudostateKind.ExitPoint, owner);
          exitReferences.Add((declaration.Id, exitName), reference);
          references.Add(reference);
        }
      }

      owner.SetConnections(references);
    }
    Dictionary<(TState State, int Region), List<Transition>> regionTransitions = [];
    foreach (StateDeclaration<TState, TContext> declaration in declarations)
    {
      IReadOnlyList<RegionDeclaration<TState, TContext>> regions = declaration.RegionsOf();
      for (int index = 0; index < regions.Count; index++)
      {
        regionTransitions.Add
        (
          (declaration.Id, index),
          [new Transition(initials[(declaration.Id, index)], states[regions[index].Initial!.Value], TransitionKind.External, [])]
        );
      }

      if (declaration.HistoryDefault is TState historyDefault)
      {
        regionTransitions[(declaration.Id, 0)].Add(new Transition(histories[declaration.Id], states[historyDefault], TransitionKind.External, []));
      }
    }

    HashSet<string> entered = new(StringComparer.Ordinal);
    foreach (StateDeclaration<TState, TContext> declaration in declarations)
    {
      State source = states[declaration.Id];
      List<Transition> owner = parents[declaration.Id] is TState parent ? regionTransitions[(parent, regionIndexes[declaration.Id])] : topTransitions;
      foreach (TransitionDeclaration<TState> transition in declaration.Transitions)
      {
        string from = $"state '{declaration.Id}' on {transition.TriggerName}";
        Vertex target = transition switch
        {
          { ExitPointName: string exitPoint } => ResolveExitPoint(exitPoints, exitPoint, from),
          { IsInternal: true } => source,
          { PseudostateName: string name } => ResolvePseudostate(pseudostates, name, transition.PseudostateKind!.Value, from),
          { IsHistory: true } => ResolveHistory(histories, transition.Target!.Value, from),
          { IsLocal: true } => ResolveLocal(states, parents, declaration.Id, transition.Target!.Value, from),
          _ => Resolve(states, transition.Target!.Value, from),
        };
        if (transition.PseudostateName is string enteredName)
        {
          entered.Add(enteredName);
        }

        if (transition.Target is TState stateTarget && !transition.IsInternal)
        {
          ThrowIfCrossRegion(parents, regionIndexes, declaration.Id, stateTarget, from);
        }

        TransitionKind kind = transition.IsInternal ? TransitionKind.Internal : transition.IsLocal ? TransitionKind.Local : TransitionKind.External;
        Trigger[] triggers = transition.SignalType is Type signalType ? [new Trigger(signalType)] : [];
        Vertex origin = transition.ViaExitName is string viaExit ? exitReferences[(declaration.Id, viaExit)] : source;
        owner.Add(new Transition(origin, target, kind, triggers, transition.Effect, GuardOf(transition.Guard, transition.IsElse)) { FaultType = transition.FaultType });
      }
    }

    foreach (PseudostateDeclaration<TState> declaration in PseudostateDeclarations)
    {
      if (declaration.Branches.Count == 0 || !entered.Contains(declaration.Name))
      {
        string rule = declaration.Kind == PseudostateKind.Choice ? "choice_vertex" : "junction_vertex";
        throw new InvalidOperationException
        (
          $"Machine '{Name}': {declaration.Kind} '{declaration.Name}' needs at least one incoming and one outgoing transition " +
          $"(UML 2.5.1 14.5.6.7 {rule})."
        );
      }

      Pseudostate source = pseudostates[declaration.Name];
      foreach (BranchDeclaration<TState> branch in declaration.Branches)
      {
        State target = Resolve(states, branch.Target, $"{declaration.Kind} '{declaration.Name}'");
        topTransitions.Add(new Transition(source, target, TransitionKind.External, [], effect: null, GuardOf(branch.Guard, branch.IsElse)));
      }
    }

    foreach (StateDeclaration<TState, TContext> declaration in declarations)
    {
      IReadOnlyList<RegionDeclaration<TState, TContext>> regions = declaration.RegionsOf();
      if (regions.Count == 0)
      {
        continue;
      }

      State composite = states[declaration.Id];
      Region[] owned = new Region[regions.Count];
      for (int index = 0; index < regions.Count; index++)
      {
        List<Vertex> vertices = [initials[(declaration.Id, index)]];
        Pseudostate? history = index == 0 && histories.TryGetValue(declaration.Id, out Pseudostate? found) ? found : null;
        if (history is not null)
        {
          vertices.Add(history);
        }

        foreach (StateDeclaration<TState, TContext> substate in regions[index].Substates)
        {
          vertices.Add(states[substate.Id]);
        }

        owned[index] = new Region(regions[index].Name, initials[(declaration.Id, index)], vertices, regionTransitions[(declaration.Id, index)], composite, history);
      }

      composite.SetRegions(owned);
    }

    List<Vertex> subvertices = [initial];
    foreach (StateDeclaration<TState, TContext> declaration in StateDeclarations)
    {
      subvertices.Add(states[declaration.Id]);
    }

    subvertices.AddRange(pseudostates.Values);
    Region region = new(Name, initial, subvertices, topTransitions);
    return new StateMachineDefinition(Name, typeof(TState), typeof(TContext), [region], connectionPoints);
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

  // 060-009: a submachine shares the context object of its containing machine (StateBuilder Design).
  private void ThrowIfContextDiffers(TState id, Type submachine)
  {
    if (!typeof(IRestorableMachine<TContext>).IsAssignableFrom(submachine))
    {
      throw new InvalidOperationException
      (
        $"Machine '{Name}': the submachine '{submachine.Name}' of state '{id}' is not a generated Ramani machine over the context " +
        $"type {typeof(TContext).Name}. A submachine shares its containing machine's context object (UML 2.5.1 14.2.3.4.7)."
      );
    }
  }

  private Pseudostate ResolveExitPoint(Dictionary<string, Pseudostate> exitPoints, string name, string from)
  {
    if (exitPoints.TryGetValue(name, out Pseudostate? exitPoint))
    {
      return exitPoint;
    }

    throw new InvalidOperationException
    (
      $"Machine '{Name}': the transition from {from} targets exit point '{name}', which is not a declared exit point. " +
      "Source and target must be in the same StateMachine (UML 2.5.1 14.5.11.8 transition_vertices)."
    );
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

  private void Flatten
  (
    IReadOnlyList<StateDeclaration<TState, TContext>> region,
    TState? parent,
    int regionIndex,
    List<StateDeclaration<TState, TContext>> declarations,
    Dictionary<TState, TState?> parents,
    Dictionary<TState, int> regionIndexes
  )
  {
    foreach (StateDeclaration<TState, TContext> declaration in region)
    {
      if (!parents.TryAdd(declaration.Id, parent))
      {
        throw new InvalidOperationException
        (
          $"Machine '{Name}': state '{declaration.Id}' is declared twice. A state id names one state in the whole machine " +
          "(UML 2.5.1 7.8.10 members_distinguishable)."
        );
      }

      regionIndexes.Add(declaration.Id, regionIndex);
      declarations.Add(declaration);
      IReadOnlyList<RegionDeclaration<TState, TContext>> regions = declaration.RegionsOf();
      for (int index = 0; index < regions.Count; index++)
      {
        Flatten(regions[index].Substates, declaration.Id, index, declarations, parents, regionIndexes);
      }
    }
  }

  // 060-010, SM011: a transition whose source and target lie in two regions of one orthogonal state
  // needs a fork (14.2.3.7), which Ramani does not support yet.
  private void ThrowIfCrossRegion(Dictionary<TState, TState?> parents, Dictionary<TState, int> regionIndexes, TState source, TState target, string from)
  {
    if (!parents.ContainsKey(target))
    {
      return;
    }

    List<TState> sourceChain = ChainOf(parents, source);
    List<TState> targetChain = ChainOf(parents, target);
    int depth = 0;
    while (depth < sourceChain.Count && depth < targetChain.Count && EqualityComparer<TState>.Default.Equals(sourceChain[depth], targetChain[depth]))
    {
      depth++;
    }

    if (depth == 0 || depth == sourceChain.Count || depth == targetChain.Count || regionIndexes[sourceChain[depth]] == regionIndexes[targetChain[depth]])
    {
      return;
    }

    throw new InvalidOperationException
    (
      $"Machine '{Name}': the transition from {from} targets '{target}', which is in another region of orthogonal state " +
      $"'{sourceChain[depth - 1]}' than its source. A transition into another orthogonal region needs a fork pseudostate " +
      "(UML 2.5.1 14.2.3.7), which Ramani does not support yet (SM011)."
    );
  }

  // The state and its ancestors, outermost first.
  private static List<TState> ChainOf(Dictionary<TState, TState?> parents, TState state)
  {
    List<TState> chain = [];
    for (TState? level = state; level is TState current; level = parents[current])
    {
      chain.Add(current);
    }

    chain.Reverse();
    return chain;
  }

  // 060-006: the region a state declares, checked once every state is known. 060-010: each named
  // region too, and a state declares either named regions or its implicit region.
  private void CheckRegion(StateDeclaration<TState, TContext> declaration, Dictionary<TState, TState?> parents, Dictionary<TState, int> regionIndexes)
  {
    if (declaration.Regions.Count > 0)
    {
      if (declaration.Substates.Count > 0 || declaration.Initial is not null)
      {
        throw new InvalidOperationException
        (
          $"Machine '{Name}': state '{declaration.Id}' declares named regions and also substates or an initial pseudostate of its own. " +
          "Declare every substate inside a .Region(name, r => ...) (060-010)."
        );
      }

      if (declaration.History is not null)
      {
        throw new InvalidOperationException
        (
          $"Machine '{Name}': state '{declaration.Id}' declares named regions and a history pseudostate. A history Pseudostate belongs " +
          "to one Region (UML 2.5.1 14.5.8.6); Ramani's .History(...) is for a state's implicit region, and a named region has none yet (060-010)."
        );
      }
    }
    else if (declaration.Substates.Count == 0)
    {
      if (declaration.History is not null)
      {
        throw new InvalidOperationException
        (
          $"Machine '{Name}': state '{declaration.Id}' declares a history pseudostate but has no substates. " +
          "A history Pseudostate can only be defined for composite States (UML 2.5.1 14.2.3.7)."
        );
      }

      if (declaration.Initial is TState stray)
      {
        throw new InvalidOperationException
        (
          $"Machine '{Name}': state '{declaration.Id}' declares an initial pseudostate targeting '{stray}' but has no substates " +
          "(UML 2.5.1 14.2.3.4.5 default entry)."
        );
      }

      return;
    }

    IReadOnlyList<RegionDeclaration<TState, TContext>> regions = declaration.RegionsOf();
    for (int index = 0; index < regions.Count; index++)
    {
      string region = declaration.Regions.Count > 0 ? $"region '{regions[index].Name}' of '{declaration.Id}'" : $"the region of composite state '{declaration.Id}'";
      if (regions[index].Initial is not TState initial)
      {
        throw new InvalidOperationException
        (
          $"Machine '{Name}': {region} has no initial pseudostate. Call .Initial(state) " +
          "on it. Ramani deems a region without one ill defined (UML 2.5.1 14.2.3.2, 14.2.3.4.5 default entry)."
        );
      }

      if (!parents.TryGetValue(initial, out TState? initialParent)
        || !EqualityComparer<TState?>.Default.Equals(initialParent, declaration.Id)
        || regionIndexes[initial] != index)
      {
        string owner = declaration.Regions.Count > 0 ? $"region '{regions[index].Name}' of '{declaration.Id}'" : $"'{declaration.Id}'";
        throw new InvalidOperationException
        (
          $"Machine '{Name}': the initial pseudostate of {owner} targets '{initial}', which is not a direct substate of it. " +
          "Ramani's initial transition targets a direct substate of its own region (UML 2.5.1 14.2.3.4.5 default entry)."
        );
      }
    }

    if (declaration.HistoryDefault is TState historyDefault && !IsInside(parents, historyDefault, declaration.Id))
    {
      throw new InvalidOperationException
      (
        $"Machine '{Name}': the default history transition of '{declaration.Id}' targets '{historyDefault}', which is not a state " +
        "inside it (UML 2.5.1 14.2.3.7: the default history transition terminates on a substate of the composite State)."
      );
    }
  }

  // True when state is a proper descendant of ancestor.
  private static bool IsInside(Dictionary<TState, TState?> parents, TState state, TState ancestor)
  {
    TState? current = parents.TryGetValue(state, out TState? parent) ? parent : null;
    while (current is TState level)
    {
      if (EqualityComparer<TState>.Default.Equals(level, ancestor))
      {
        return true;
      }

      current = parents[level];
    }

    return false;
  }

  private Pseudostate ResolveHistory(Dictionary<TState, Pseudostate> histories, TState composite, string from)
  {
    if (histories.TryGetValue(composite, out Pseudostate? history))
    {
      return history;
    }

    throw new InvalidOperationException
    (
      $"Machine '{Name}': the transition from {from} targets the history of '{composite}', which is not a composite state " +
      "with a .History(...) pseudostate (UML 2.5.1 14.5.11.8 transition_vertices, 14.2.3.7)."
    );
  }

  private State ResolveLocal(Dictionary<TState, State> states, Dictionary<TState, TState?> parents, TState source, TState target, string from)
  {
    State resolved = Resolve(states, target, from);
    if (!IsInside(parents, target, source))
    {
      throw new InvalidOperationException
      (
        $"Machine '{Name}': the local transition from {from} targets '{target}', which is not a state inside '{source}'. " +
        "A local Transition has a composite source State and does not exit it (UML 2.5.1 14.5.11.8 state_is_local, 14.2.3.8.1)."
      );
    }

    return resolved;
  }

  private static Trigger[] DeferrableTriggersOf(StateDeclaration<TState, TContext> declaration)
  {
    Trigger[] triggers = new Trigger[declaration.Deferred.Count];
    for (int i = 0; i < triggers.Length; i++)
    {
      triggers[i] = new Trigger(declaration.Deferred[i]);
    }

    return triggers;
  }

  private static Constraint[] InvariantsOf(StateDeclaration<TState, TContext> declaration)
  {
    Constraint[] invariants = new Constraint[declaration.Invariants.Count];
    for (int i = 0; i < invariants.Length; i++)
    {
      invariants[i] = new Constraint(declaration.Invariants[i].Condition, isElse: false, declaration.Invariants[i].Name);
    }

    return invariants;
  }

    private static Constraint? GuardOf(Delegate? guard, bool isElse) =>
    isElse ? new Constraint(specification: null, isElse: true) : guard is null ? null : new Constraint(guard, isElse: false);

  private InvalidOperationException DuplicateName(string name) => new
  (
    $"Machine '{Name}': the vertex name '{name}' is declared twice. " +
    "All the members of a Namespace are distinguishable (UML 2.5.1 7.8.10 members_distinguishable)."
  );

  private Pseudostate ResolvePseudostate(Dictionary<string, Pseudostate> pseudostates, string name, PseudostateKind kind, string from)
  {
    if (pseudostates.TryGetValue(name, out Pseudostate? pseudostate) && pseudostate.Kind == kind)
    {
      return pseudostate;
    }

    throw new InvalidOperationException
    (
      $"Machine '{Name}': the transition from {from} targets {kind} '{name}', which is not a declared {kind}. " +
      "Source and target must be in the same StateMachine (UML 2.5.1 14.5.11.8 transition_vertices)."
    );
  }

  private State Resolve(Dictionary<TState, State> states, TState target, string from)
  {
    if (states.TryGetValue(target, out State? state))
    {
      return state;
    }

    throw new InvalidOperationException
    (
      $"Machine '{Name}': the transition from {from} targets '{target}', which is not a declared state. " +
      "Source and target must be in the same StateMachine (UML 2.5.1 14.5.11.8 transition_vertices)."
    );
  }
}
