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
// - 14.5.11.8 state_is_internal: an internal transition's target is its source State.
// - 14.5.6.7 choice_vertex and junction_vertex: a choice or junction has at least one
//   incoming and one outgoing transition. 7.8.10: its name is distinct from every other vertex name.
// Hierarchy rules, checked by Build over every region:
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
// Submachine rules, each with a test in builder/state-machine-builder.submachine.cs:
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
// Region rules, each with a test in builder/state-machine-builder.regions.cs:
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
// Build:
// Every state of every region, with its parent (null for the top region), in declaration order.
// Region vertices: the initial pseudostate of each region of each composite state (060-010: one per
// named region), and the history pseudostate of an implicit region.
// Entry and exit points (14.5.10 connectionPoint). An entry point has one outgoing transition.
// The connection point references of each submachine state (14.2.3.5); entry first.
//
// ThrowIfContextDiffers:
// A submachine shares the context object of its containing machine (StateBuilder Design).
#endregion

namespace TimeWarp.Ramani;

public sealed partial class StateMachineBuilder<TState, TContext>
  where TState : struct, Enum
{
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

    List<StateDeclaration<TState, TContext>> declarations = [];
    Dictionary<TState, TState?> parents = [];
    Dictionary<TState, int> regionIndexes = [];
    Flatten(StateDeclarations, parent: null, regionIndex: 0, declarations, parents, regionIndexes);

    Dictionary<TState, State> states = [];
    foreach (StateDeclaration<TState, TContext> stateDeclaration in declarations)
    {
      foreach (PseudostateDeclaration<TState> pseudostateDeclaration in PseudostateDeclarations)
      {
        if (pseudostateDeclaration.Name == stateDeclaration.Id.ToString())
        {
          throw DuplicateName(pseudostateDeclaration.Name);
        }
      }

      State state = stateDeclaration.IsFinal
        ? new FinalState(stateDeclaration.Id)
        : new State(stateDeclaration.Id, stateDeclaration.Entry, stateDeclaration.Exit, DeferrableTriggersOf(stateDeclaration), InvariantsOf(stateDeclaration))
        {
          DoActivityDelegate = stateDeclaration.DoActivityDeclaration?.ActivityDelegate,
          SubmachineType = stateDeclaration.SubmachineType,
          Refusals = stateDeclaration.Refusals,
          RefuseOthersDelegate = stateDeclaration.RefuseOthers,
        };
      states.Add(stateDeclaration.Id, state);
    }

    if (parents.TryGetValue(initialTarget, out TState? initialParent) && initialParent is not null)
    {
      throw new InvalidOperationException
      (
        $"Machine '{Name}': the initial pseudostate targets '{initialTarget}', which is not a state of the top region. " +
        "Ramani's initial transition targets a direct substate of its own region (UML 2.5.1 14.2.3.4.5 default entry)."
      );
    }

    Dictionary<(TState State, int Region), Pseudostate> initials = [];
    Dictionary<TState, Pseudostate> histories = [];
    foreach (StateDeclaration<TState, TContext> stateDeclaration in declarations)
    {
      CheckRegion(stateDeclaration, parents, regionIndexes);
      for (int index = 0; index < stateDeclaration.RegionsOf().Count; index++)
      {
        initials.Add((stateDeclaration.Id, index), new Pseudostate(PseudostateKind.Initial));
      }

      if (stateDeclaration.HistoryKind is HistoryKind historyKind)
      {
        histories.Add(stateDeclaration.Id, new Pseudostate(historyKind == HistoryKind.Deep ? PseudostateKind.DeepHistory : PseudostateKind.ShallowHistory));
      }
    }

    Dictionary<string, Pseudostate> pseudostates = new(StringComparer.Ordinal);
    foreach (PseudostateDeclaration<TState> pseudostateDeclaration in PseudostateDeclarations)
    {
      pseudostates.Add(pseudostateDeclaration.Name, new Pseudostate(pseudostateDeclaration.PseudostateKind, pseudostateDeclaration.Name));
    }

    Pseudostate initialPseudostate = new(PseudostateKind.Initial);
    List<Transition> topTransitions =
    [
      new Transition(initialPseudostate, Resolve(states, initialTarget, "the initial pseudostate"), TransitionKind.External, [])
    ];

    Dictionary<string, Pseudostate> exitPoints = new(StringComparer.Ordinal);
    List<Pseudostate> connectionPoints = [];
    foreach ((string pointName, TState? pointTarget) in ConnectionPointDeclarations)
    {
      Pseudostate pointPseudostate = new(pointTarget is null ? PseudostateKind.ExitPoint : PseudostateKind.EntryPoint, pointName);
      connectionPoints.Add(pointPseudostate);
      if (pointTarget is TState pointState)
      {
        topTransitions.Add(new Transition(pointPseudostate, Resolve(states, pointState, $"entry point '{pointName}'"), TransitionKind.External, []));
      }
      else
      {
        exitPoints.Add(pointName, pointPseudostate);
      }
    }

    Dictionary<(TState State, string ExitPoint), ConnectionPointReference> exitReferences = [];
    foreach (StateDeclaration<TState, TContext> stateDeclaration in declarations)
    {
      if (stateDeclaration.SubmachineType is not Type submachineType)
      {
        continue;
      }

      ThrowIfContextDiffers(stateDeclaration.Id, submachineType);
      State ownerState = states[stateDeclaration.Id];
      List<ConnectionPointReference> references = [];
      foreach (EntryReferenceDeclaration<TContext> entryReferenceDeclaration in stateDeclaration.Entries)
      {
        references.Add(new ConnectionPointReference(entryReferenceDeclaration.Name, PseudostateKind.EntryPoint, ownerState, entryReferenceDeclaration.Guard));
      }

      foreach (TransitionDeclaration<TState> bindingTransitionDeclaration in stateDeclaration.Transitions)
      {
        if (bindingTransitionDeclaration.ViaExitName is string exitName && !exitReferences.ContainsKey((stateDeclaration.Id, exitName)))
        {
          ConnectionPointReference connectionPointReference = new(exitName, PseudostateKind.ExitPoint, ownerState);
          exitReferences.Add((stateDeclaration.Id, exitName), connectionPointReference);
          references.Add(connectionPointReference);
        }
      }

      ownerState.SetConnections(references);
    }
    Dictionary<(TState State, int Region), List<Transition>> regionTransitions = [];
    foreach (StateDeclaration<TState, TContext> stateDeclaration in declarations)
    {
      IReadOnlyList<RegionDeclaration<TState, TContext>> regions = stateDeclaration.RegionsOf();
      for (int index = 0; index < regions.Count; index++)
      {
        regionTransitions.Add
        (
          (stateDeclaration.Id, index),
          [new Transition(initials[(stateDeclaration.Id, index)], states[regions[index].Initial!.Value], TransitionKind.External, [])]
        );
      }

      if (stateDeclaration.HistoryDefault is TState historyDefault)
      {
        regionTransitions[(stateDeclaration.Id, 0)].Add(new Transition(histories[stateDeclaration.Id], states[historyDefault], TransitionKind.External, []));
      }
    }

    HashSet<string> entered = new(StringComparer.Ordinal);
    foreach (StateDeclaration<TState, TContext> stateDeclaration in declarations)
    {
      State sourceState = states[stateDeclaration.Id];
      List<Transition> owner = parents[stateDeclaration.Id] is TState parent ? regionTransitions[(parent, regionIndexes[stateDeclaration.Id])] : topTransitions;
      foreach (TransitionDeclaration<TState> transitionDeclaration in stateDeclaration.Transitions)
      {
        string from = $"state '{stateDeclaration.Id}' on {transitionDeclaration.TriggerName}";
        TransitionTarget<TState> transitionTarget = transitionDeclaration.TransitionTarget;
        Vertex targetVertex = transitionTarget switch
        {
          TransitionTarget<TState>.ExitPoint exitPoint => ResolveExitPoint(exitPoints, exitPoint.Name, from),
          TransitionTarget<TState>.Internal => sourceState,
          TransitionTarget<TState>.Choice choice => ResolvePseudostate(pseudostates, choice.Name, PseudostateKind.Choice, from),
          TransitionTarget<TState>.Junction junction => ResolvePseudostate(pseudostates, junction.Name, PseudostateKind.Junction, from),
          TransitionTarget<TState>.History history => ResolveHistory(histories, history.Id, from),
          TransitionTarget<TState>.Local local => ResolveLocal(states, parents, stateDeclaration.Id, local.Id, from),
          TransitionTarget<TState>.External external => Resolve(states, external.Id, from),
        };
        if (transitionTarget is TransitionTarget<TState>.Branch branch)
        {
          entered.Add(branch.Name);
        }

        if (transitionTarget is TransitionTarget<TState>.StateTarget stateTarget)
        {
          ThrowIfCrossRegion(parents, regionIndexes, stateDeclaration.Id, stateTarget.Id, from);
        }

        TransitionKind transitionKind = transitionTarget switch
        {
          TransitionTarget<TState>.Internal => TransitionKind.Internal,
          TransitionTarget<TState>.Local => TransitionKind.Local,
          _ => TransitionKind.External,
        };
        Trigger[] triggers = transitionDeclaration.SignalType is Type signalType ? [new Trigger(signalType)] : [];
        Vertex originVertex = transitionDeclaration.ViaExitName is string viaExit ? exitReferences[(stateDeclaration.Id, viaExit)] : sourceState;
        owner.Add(new Transition(originVertex, targetVertex, transitionKind, triggers, transitionDeclaration.EffectDelegate, GuardOf(transitionDeclaration.GuardDelegate, transitionDeclaration.IsElse)) { FaultType = transitionDeclaration.FaultType });
      }
    }

    foreach (PseudostateDeclaration<TState> pseudostateDeclaration in PseudostateDeclarations)
    {
      if (pseudostateDeclaration.Branches.Count == 0 || !entered.Contains(pseudostateDeclaration.Name))
      {
        string rule = pseudostateDeclaration.PseudostateKind == PseudostateKind.Choice ? "choice_vertex" : "junction_vertex";
        throw new InvalidOperationException
        (
          $"Machine '{Name}': {pseudostateDeclaration.PseudostateKind} '{pseudostateDeclaration.Name}' needs at least one incoming and one outgoing transition " +
          $"(UML 2.5.1 14.5.6.7 {rule})."
        );
      }

      Pseudostate sourcePseudostate = pseudostates[pseudostateDeclaration.Name];
      foreach (BranchDeclaration<TState> branchDeclaration in pseudostateDeclaration.Branches)
      {
        State targetState = Resolve(states, branchDeclaration.Target, $"{pseudostateDeclaration.PseudostateKind} '{pseudostateDeclaration.Name}'");
        topTransitions.Add(new Transition(sourcePseudostate, targetState, TransitionKind.External, [], effectDelegate: null, GuardOf(branchDeclaration.GuardDelegate, branchDeclaration.IsElse)));
      }
    }

    foreach (StateDeclaration<TState, TContext> stateDeclaration in declarations)
    {
      IReadOnlyList<RegionDeclaration<TState, TContext>> regions = stateDeclaration.RegionsOf();
      if (regions.Count == 0)
      {
        continue;
      }

      State compositeState = states[stateDeclaration.Id];
      Region[] owned = new Region[regions.Count];
      for (int index = 0; index < regions.Count; index++)
      {
        List<Vertex> vertices = [initials[(stateDeclaration.Id, index)]];
        Pseudostate? historyPseudostate = index == 0 && histories.TryGetValue(stateDeclaration.Id, out Pseudostate? pseudostate) ? pseudostate : null;
        if (historyPseudostate is not null)
        {
          vertices.Add(historyPseudostate);
        }

        foreach (StateDeclaration<TState, TContext> substateStateDeclaration in regions[index].Substates)
        {
          vertices.Add(states[substateStateDeclaration.Id]);
        }

        owned[index] = new Region(regions[index].Name, initials[(stateDeclaration.Id, index)], vertices, regionTransitions[(stateDeclaration.Id, index)], compositeState, historyPseudostate);
      }

      compositeState.SetRegions(owned);
    }

    List<Vertex> subvertices = [initialPseudostate];
    foreach (StateDeclaration<TState, TContext> stateDeclaration in StateDeclarations)
    {
      subvertices.Add(states[stateDeclaration.Id]);
    }

    subvertices.AddRange(pseudostates.Values);
    Region region = new(Name, initialPseudostate, subvertices, topTransitions);
    return new StateMachineDefinition(Name, typeof(TState), typeof(TContext), [region], connectionPoints)
    {
      IsExhaustive = IsExhaustiveMachine,
      DeclaredSignals = DeclaredSignalTypes.ToArray(),
      RefuseOthersDelegate = MachineRefuseOthersReason,
    };
  }

  private void ThrowIfContextDiffers(TState id, Type submachineType)
  {
    if (!typeof(IRestorableMachine<TContext>).IsAssignableFrom(submachineType))
    {
      throw new InvalidOperationException
      (
        $"Machine '{Name}': the submachine '{submachineType.Name}' of state '{id}' is not a generated Ramani machine over the context " +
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
    foreach (StateDeclaration<TState, TContext> stateDeclaration in region)
    {
      if (!parents.TryAdd(stateDeclaration.Id, parent))
      {
        throw new InvalidOperationException
        (
          $"Machine '{Name}': state '{stateDeclaration.Id}' is declared twice. A state id names one state in the whole machine " +
          "(UML 2.5.1 7.8.10 members_distinguishable)."
        );
      }

      regionIndexes.Add(stateDeclaration.Id, regionIndex);
      declarations.Add(stateDeclaration);
      IReadOnlyList<RegionDeclaration<TState, TContext>> regions = stateDeclaration.RegionsOf();
      for (int index = 0; index < regions.Count; index++)
      {
        Flatten(regions[index].Substates, stateDeclaration.Id, index, declarations, parents, regionIndexes);
      }
    }
  }

  private static Trigger[] DeferrableTriggersOf(StateDeclaration<TState, TContext> stateDeclaration)
  {
    Trigger[] triggers = new Trigger[stateDeclaration.Deferred.Count];
    for (int i = 0; i < triggers.Length; i++)
    {
      triggers[i] = new Trigger(stateDeclaration.Deferred[i]);
    }

    return triggers;
  }

  private static Constraint[] InvariantsOf(StateDeclaration<TState, TContext> stateDeclaration)
  {
    Constraint[] invariants = new Constraint[stateDeclaration.Invariants.Count];
    for (int i = 0; i < invariants.Length; i++)
    {
      invariants[i] = new Constraint(stateDeclaration.Invariants[i].Condition, isElse: false, stateDeclaration.Invariants[i].Name);
    }

    return invariants;
  }

  private static Constraint? GuardOf(Delegate? guardDelegate, bool isElse) =>
    isElse ? new Constraint(specificationDelegate: null, isElse: true) : guardDelegate is null ? null : new Constraint(guardDelegate, isElse: false);
}
