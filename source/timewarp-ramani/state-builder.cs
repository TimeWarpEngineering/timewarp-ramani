#region Purpose
// Nested fluent builder for one State: `.State(id).Entry(..).Exit(..).On<T>().GoTo(..).Done().Done()`,
// or `.State(id, s => s.Initial(..).State(..).History(..))` for a composite state, and
// `.Defer<T>()`, `.Invariant(ctx => .., name)`, `.OnViolation()` and `.OnCompletion()`,
// and `.Do(...)` and `.OnFault<TException>()`, and `.Submachine<T>(id, s => ...)`,
// `.ViaEntry(...)` and `.ViaExit(...)` for submachine states, and (task 008) `.Refuse<T>(reason)` and
// `.RefuseOthers(reason)` (decisions in state-builder.refusals.cs).
#endregion
#region Design
// Implements TimeWarp.Builder INestedBuilder<StateMachineBuilder<TState, TContext>>. Done() builds a
// StateDeclaration, adds it to the parent (which rejects a duplicate id) and returns the parent.
// Entry and exit are each 0..1 on a State (Figure 14.1); a second call throws instead of silently
// replacing the first. Behaviors are Action<TContext>: synchronous and void. Only `.Do(...)` is
// async (060-008, state-builder.do-activity.cs).
//
// Composite states. A State owns one implicit Region here; 060-010 adds named regions with
// `.Region(name, r => ...)` (RegionBuilder Design), so a state with two or more is orthogonal.
// The region is declared on the state's own builder, with the same verbs the machine builder uses
// for the top region: Initial, State, Final, and History for the region's history pseudostate.
// A state with at least one substate is composite (14.2.3.4.1); Initial, History and substates on a
// state with none are ill formed and Build throws.
//
// Nesting form (decision, the task's requirement and the parent draft's metamodel table):
// `.State(S.X, s => ...)` takes a configure lambda, on the machine builder and on a state builder.
// The lambda's builder is completed when the lambda returns, so it needs no `.Done()`; calling Done
// inside it throws (it would add the state to the machine a second time, at the wrong level). A
// transition started in the lambda must still end with `.Done()`, because its builder holds the
// target and guard until then; a lambda that returns with one unfinished throws instead of silently
// dropping it. Rejected: nested `.State(id)...Done()` builders inside a state builder. Done would
// have to return the parent state builder, so StateBuilder would need its parent as a type
// parameter, and every TransitionBuilder too; the lambda keeps one StateBuilder type at every depth.
// The phase-1 form `.State(id)...Done()` stays on the machine builder, unchanged.
//
// History (14.2.3.7, 14.5.7): `.History(HistoryKind.Shallow|Deep, @default: state)`. @default is the
// target of the history pseudostate's single outgoing transition (14.5.6.7 history_vertices), taken
// on the first history entry or when the remembered substate is a FinalState (14.2.3.4.5); it must be
// a state inside this composite. Without @default those cases fall back to default entry, which is
// legal UML, so the generator only warns (SM008). History on a state with no substates is SM007
// (14.2.3.7: "can only be defined for composite States"). Ramani allows one history pseudostate per
// region, of either kind. UML allows a deep and a shallow one in the same region (14.5.8.6
// deep_history_vertex, shallow_history_vertex); rejected because `.GoToHistory(state)` would then
// need a kind argument and the machine two slots per composite, for a combination no example uses.
//
// The phase 4 and 5 decisions live beside their members: deferral, invariants and completion
// in state-builder.deferral-invariants-completion.cs, the doActivity and fault policy
// in state-builder.do-activity.cs, submachine states in state-builder.submachine.cs.
//
// Phase 5: orthogonal regions. `.Region(name, r => ...)` declares a named region (RegionBuilder
// Design for the surface). The run-to-completion decisions (one transition per region in one step, the
// conflict and priority rule, firing order, deferral beside a region that takes the event, completion
// when every region is final, invariants over the whole configuration) are in the orthogonal emitter's
// Design (TimeWarp.Ramani.Generators, machine-emitter.orthogonal.cs), where they are implemented.
//
// Entry:
// Sets the behavior that runs when the state is entered.
//
// Exit:
// Sets the behavior that runs when the state is exited.
//
// Initial:
// Declares the initial pseudostate of this state's region and the substate it enters on default
// entry (UML 2.5.1 14.2.3.4.5). Makes sense only on a composite state.
//
// State:
// Declares a substate of this state's region, configured by configure. The substate is complete
// when the lambda returns; do not call Done inside it.
//
// Region:
// Declares a named region of this state (UML 2.5.1 14.2.3.2). A state with two or more
// regions is an orthogonal state: while it is active, one state of every region is active, and
// each signal is offered to every region (14.2.3.4.1, 14.2.3.9.4). The region is complete when the
// lambda returns. A state declares either named regions or its implicit region (Initial, State,
// Final), not both.
//
// Final:
// Declares a final substate, which completes this state's region when entered (UML 2.5.1
// 14.2.3.6).
//
// History:
// Declares the history pseudostate of this state's region (UML 2.5.1 14.2.3.7). A transition
// enters it with TransitionBuilder{TState, TContext, TSignal}.GoToHistory.
//
// On:
// Starts declaring a transition triggered by TSignal.
//
// Done:
// Completes the state and returns to the machine builder.
#endregion

namespace TimeWarp.Ramani;

public sealed partial class StateBuilder<TState, TContext> : INestedBuilder<StateMachineBuilder<TState, TContext>>
  where TState : struct, Enum
{
  private readonly StateMachineBuilder<TState, TContext> ParentStateMachineBuilder;
  private readonly TState Id;
  private readonly bool IsConfiguredByLambda;
  private readonly List<TransitionDeclaration<TState>> Transitions = [];
  private readonly List<StateDeclaration<TState, TContext>> Substates = [];
  private Action<TContext>? EntryBehavior;
  private Action<TContext>? ExitBehavior;
  private TState? InitialTarget;
  private HistoryKind? HistoryPseudostateHistoryKind;
  private TState? HistoryDefault;
  private readonly List<Type> DeferredTypes = [];
  private readonly List<InvariantDeclaration<TContext>> InvariantDeclarations = [];
  private DoActivityDeclaration? DoActivityDeclaration;
  private readonly Type? SubmachineType;
  private readonly List<EntryReferenceDeclaration<TContext>> EntryReferences = [];
  private readonly List<RegionDeclaration<TState, TContext>> RegionDeclarations = [];
  private int OpenTransitions;

  internal StateBuilder(StateMachineBuilder<TState, TContext> parentStateMachineBuilder, TState id, bool isConfiguredByLambda = false, Type? submachineType = null)
  {
    ParentStateMachineBuilder = parentStateMachineBuilder;
    Id = id;
    IsConfiguredByLambda = isConfiguredByLambda;
    SubmachineType = submachineType;
  }

  public StateBuilder<TState, TContext> Entry(Action<TContext> behavior)
  {
    ArgumentNullException.ThrowIfNull(behavior);
    if (EntryBehavior is not null)
    {
      throw new InvalidOperationException
      (
        $"State '{Id}' already has an entry behavior. A State has at most one (UML 2.5.1 14.2.2, Figure 14.1 entry 0..1)."
      );
    }

    EntryBehavior = behavior;
    return this;
  }

  public StateBuilder<TState, TContext> Exit(Action<TContext> behavior)
  {
    ArgumentNullException.ThrowIfNull(behavior);
    if (ExitBehavior is not null)
    {
      throw new InvalidOperationException
      (
        $"State '{Id}' already has an exit behavior. A State has at most one (UML 2.5.1 14.2.2, Figure 14.1 exit 0..1)."
      );
    }

    ExitBehavior = behavior;
    return this;
  }

  public StateBuilder<TState, TContext> Initial(TState target)
  {
    ThrowIfSubmachine("an initial pseudostate");
    if (InitialTarget is not null)
    {
      throw new InvalidOperationException
      (
        $"State '{Id}': the region already has an initial pseudostate targeting '{InitialTarget}'. " +
        "A Region can have at most one initial Vertex (UML 2.5.1 14.5.8.6 initial_vertex)."
      );
    }

    InitialTarget = target;
    return this;
  }

  public StateBuilder<TState, TContext> State(TState id, Action<StateBuilder<TState, TContext>> configure)
  {
    ArgumentNullException.ThrowIfNull(configure);
    ThrowIfSubmachine("a substate");
    StateBuilder<TState, TContext> substateStateBuilder = new(ParentStateMachineBuilder, id, isConfiguredByLambda: true);
    configure(substateStateBuilder);
    AddSubstate(substateStateBuilder.Complete());
    return this;
  }

  public StateBuilder<TState, TContext> Region(string name, Action<RegionBuilder<TState, TContext>> configure)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    ArgumentNullException.ThrowIfNull(configure);
    ThrowIfSubmachine("a region");
    foreach (RegionDeclaration<TState, TContext> existingRegionDeclaration in RegionDeclarations)
    {
      if (existingRegionDeclaration.Name == name)
      {
        throw new InvalidOperationException
        (
          $"State '{Id}': region '{name}' is declared twice. " +
          "All the members of a Namespace are distinguishable (UML 2.5.1 7.8.10 members_distinguishable)."
        );
      }
    }

    RegionBuilder<TState, TContext> regionBuilder = new(ParentStateMachineBuilder, Id, name);
    configure(regionBuilder);
    RegionDeclarations.Add(regionBuilder.Complete());
    return this;
  }

  public StateBuilder<TState, TContext> Final(TState id)
  {
    ThrowIfSubmachine("a final substate");
    AddSubstate(new StateDeclaration<TState, TContext>(id, Entry: null, Exit: null, IsFinal: true, Transitions: []));
    return this;
  }

  public StateBuilder<TState, TContext> History(HistoryKind historyKind, TState? @default = null)
  {
    ThrowIfSubmachine("a history pseudostate");
    if (HistoryPseudostateHistoryKind is not null)
    {
      throw new InvalidOperationException
      (
        $"State '{Id}': the region already has a {HistoryPseudostateHistoryKind} history pseudostate. Ramani allows one history " +
        "pseudostate per Region (UML 2.5.1 14.5.8.6 allows at most one of each kind)."
      );
    }

    HistoryPseudostateHistoryKind = historyKind;
    HistoryDefault = @default;
    return this;
  }

  public TransitionBuilder<TState, TContext, TSignal> On<TSignal>()
    where TSignal : ISignal
  {
    OpenTransitions++;
    return new(this);
  }

  public StateMachineBuilder<TState, TContext> Done()
  {
    if (IsConfiguredByLambda)
    {
      throw new InvalidOperationException
      (
        $"State '{Id}' is configured by a lambda and is completed when the lambda returns. Remove .Done()."
      );
    }

    ParentStateMachineBuilder.AddState(Complete());
    return ParentStateMachineBuilder;
  }

  internal void AddTransition(TransitionDeclaration<TState> transitionDeclaration)
  {
    OpenTransitions--;
    Transitions.Add(transitionDeclaration);
  }

  internal StateDeclaration<TState, TContext> Complete()
  {
    if (OpenTransitions > 0)
    {
      throw new InvalidOperationException
      (
        $"State '{Id}' has a transition that is not completed. End every .On<TSignal>() with .Done(); " +
        "a transition without it is not part of the machine."
      );
    }

    return new StateDeclaration<TState, TContext>(Id, EntryBehavior, ExitBehavior, IsFinal: false, Transitions.ToArray())
    {
      Substates = Substates.ToArray(),
      Initial = InitialTarget,
      HistoryKind = HistoryPseudostateHistoryKind,
      HistoryDefault = HistoryDefault,
      Deferred = DeferredTypes.ToArray(),
      Refusals = RefusalDeclarations.ToArray(),
      RefuseOthers = RefuseOthersReason,
      Invariants = InvariantDeclarations.ToArray(),
      DoActivityDeclaration = DoActivityDeclaration,
      SubmachineType = SubmachineType,
      Entries = EntryReferences.ToArray(),
      Regions = RegionDeclarations.ToArray(),
    };
  }

  private void AddSubstate(StateDeclaration<TState, TContext> stateDeclaration)
  {
    foreach (StateDeclaration<TState, TContext> existingStateDeclaration in Substates)
    {
      if (EqualityComparer<TState>.Default.Equals(existingStateDeclaration.Id, stateDeclaration.Id))
      {
        throw new InvalidOperationException
        (
          $"State '{Id}': substate '{stateDeclaration.Id}' is declared twice. " +
          "All the members of a Namespace are distinguishable (UML 2.5.1 7.8.10 members_distinguishable)."
        );
      }
    }

    Substates.Add(stateDeclaration);
  }
}
