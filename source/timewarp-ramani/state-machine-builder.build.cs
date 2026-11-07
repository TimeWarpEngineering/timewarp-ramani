#region Purpose
// Build: lowers the declared states, regions, pseudostates and connection points into the
// StateMachineDefinition (UML 2.5.1 object model), and the lowering helpers it uses.
#endregion
#region Design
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
#endregion

namespace TimeWarp.Ramani;

public sealed partial class StateMachineBuilder<TState, TContext>
  where TState : struct, Enum
{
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
          Refusals = declaration.Refusals,
          RefuseOthers = declaration.RefuseOthers,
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
    return new StateMachineDefinition(Name, typeof(TState), typeof(TContext), [region], connectionPoints)
    {
      IsExhaustive = IsExhaustiveMachine,
      DeclaredSignals = DeclaredSignalTypes.ToArray(),
      RefuseOthers = MachineRefuseOthersReason,
    };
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
}
