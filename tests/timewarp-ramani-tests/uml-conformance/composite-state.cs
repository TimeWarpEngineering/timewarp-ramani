#region Purpose
// UML 2.5.1 conformance for composite states: State kinds and regions (14.2.3.4.1,
// 14.2.3.2), entering and exiting a composite (14.2.3.4.5, 14.2.3.4.6), transition kinds
// (14.2.3.8.1), firing priorities (14.2.3.9.4), the transition execution sequence through the least
// common ancestor (14.2.3.9.6), and the builder rules of 14.5. One test per normative rule, named
// after it.
#endregion

#region Design
// State_kinds_Should_DeriveIsCompositeFromTheRegion:
// UML 2.5.1 14.2.3.4.1: a composite State "contains one Region"; 14.2.3.4.4 / 14.5.9: isComposite is
// derived from its regions, and isSimple means no regions.
//
// Region_owned_Should_NameTheCompositeAsOwnerAndContainer:
// UML 2.5.1 14.5.8.6 owned: a Region is owned by a StateMachine or a State, and 14.2.3.3: every
// Vertex has the Region that contains it.
//
// Default_entry_Should_EnterTheCompositeThenEachInitialSubstate:
// UML 2.5.1 14.2.3.4.5 Default entry: "a composite State... is entered... the initial Transition
// of its Region is taken": entry runs on the composite, then on the initial substate, recursively.
//
// Active_state_configuration_Should_ListTheCompositeChainOutermostFirst:
// UML 2.5.1 14.2.3.4.4 / 14.2.3.1: the active state configuration is the composite and its active
// substates; Ramani lists it outermost first.
//
// Explicit_entry_Should_EnterTheAncestorsOutermostFirstWithoutDefaultEntry:
// UML 2.5.1 14.2.3.4.5 Explicit entry: a Transition that targets a substate enters its containing
// States first, outermost first, and their initial Transitions are not taken.
//
// Exiting_a_State_Should_ExitInnermostFirst:
// UML 2.5.1 14.2.3.4.6 Exiting a State: "the exit Behavior of the innermost active state... is
// executed first", then each containing State's, outward. A container's transition exits every
// active substate first.
//
// Transition_execution_sequence_Should_StopExitingAtTheLeastCommonAncestor:
// UML 2.5.1 14.2.3.9.6 Transition execution sequence: exit up to, not including, the least common
// ancestor, then the effect, then enter from below it. A2 -> B: the LCA is Outer, which is neither
// exited nor re-entered.
//
// Firing_priorities_Should_PreferTheInnermostSourceState:
// UML 2.5.1 14.2.3.9.4 Firing priorities: "a Transition originating from a substate has higher
// priority than a conflicting Transition originating from any of its containing States". A1 and
// Outer both handle NestPing; with A1 active, A1's fires.
//
// Enabled_transitions_Should_IncludeTheContainersWhenTheSubstateHasNone:
// UML 2.5.1 14.2.3.9.2 / 14.2.3.9.5: a container's transition is enabled while any substate is
// active, so a signal the active substate does not handle is handled by its container.
//
// External_transition_kind_Should_ExitAndReenterTheCompositeSource:
// UML 2.5.1 14.2.3.8.1 kind = external: a Transition from a composite State to one of its own
// substates exits the composite and re-enters it.
//
// Local_transition_kind_Should_NotExitTheCompositeSource:
// UML 2.5.1 14.2.3.8.1 kind = local: the Transition "will not exit the composite (source) State,
// but it will exit and re-enter any state within the composite State that is in the current state
// configuration".
//
// Internal_transition_kind_Should_KeepTheActiveSubstates:
// UML 2.5.1 14.2.3.8.1 kind = internal on a composite State: no exit or entry; the active substate
// configuration is unchanged.
//
// External_self_transition_Should_ExitAndReenterByDefaultEntry:
// UML 2.5.1 14.2.3.8.1: an external self-transition on a composite exits it (and its substates) and
// re-enters it by default entry.
//
// FinalState_in_a_region_Should_StayActiveUnderItsComposite:
// UML 2.5.1 14.2.3.6: entering a FinalState of a composite's region completes that region, and the
// configuration keeps the FinalState active under its composite (completion events are 060-007).
//
// Transition_state_is_local_Should_RejectATargetOutsideTheSource:
// UML 2.5.1 14.5.11.8 state_is_local: "A Transition with kind local must have a composite State or
// an entry point as its source"; Ramani also requires the target inside it.
//
// Region_default_entry_Should_RequireAnInitialPseudostateInAComposite:
// UML 2.5.1 14.2.3.2 / 14.2.3.4.5: a composite's region without an initial pseudostate has no
// defined default entry; Ramani deems it ill defined, as for the top region.
//
// Region_initial_vertex_Should_RejectASecondInitialInAComposite:
// UML 2.5.1 14.5.8.6 initial_vertex: at most one initial Vertex in a composite's region.
//
// Namespace_members_distinguishable_Should_RejectAnIdDeclaredAtTwoDepths:
// UML 2.5.1 7.8.10 members_distinguishable, widened by Ramani to the whole machine: a state id is
// declared once, at any depth.
//
// Configure_lambda_Should_RefuseDoneAndUnfinishedTransitions:
// A state configured by a lambda is complete when the lambda returns: Done inside it, or a
// transition left without Done, is refused (it would be dropped or added twice).
//
// Restore_Should_RefuseACompositeAsTheActiveState:
// 14.2.3.4.4: a composite is active only with an active substate, so Restore(state) takes the
// innermost state and refuses a composite.
#endregion

using RamaniExamples;

namespace RamaniUmlConformance;

[TestTag("Uml")]
public class CompositeState_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CompositeState_Given_>();

  private static (NestLogMachine Machine, NestLog Log) Started()
  {
    NestLogMachine machine = new();
    NestLog log = new();
    machine.Start(log);
    return (machine, log);
  }

  private static void Send(NestLogMachine machine, NestLog log, ISignal signal, string[] configuration, string[] entries)
  {
    log.Entries.Clear();
    machine.Send(signal);
    machine.Configuration.ActiveStates.ShouldBe(configuration);
    log.Entries.ShouldBe(entries);
  }

  public static async Task State_kinds_Should_DeriveIsCompositeFromTheRegion()
  {
    Region top = NestLogMachine.Definition().Regions[0];
    State outer = top.Subvertices.OfType<State>().Single(static s => s.Name == "Outer");
    State @out = top.Subvertices.OfType<State>().Single(static s => s.Name == "Out");

    outer.IsComposite.ShouldBeTrue();
    outer.IsSimple.ShouldBeFalse();
    outer.IsOrthogonal.ShouldBeFalse();
    outer.Regions.ShouldHaveSingleItem().Subvertices.OfType<State>().Select(static s => s.Name).ShouldBe(["A", "B", "OuterDone"]);
    @out.IsSimple.ShouldBeTrue();
    @out.Regions.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Region_owned_Should_NameTheCompositeAsOwnerAndContainer()
  {
    Region top = NestLogMachine.Definition().Regions[0];
    State outer = top.Subvertices.OfType<State>().Single(static s => s.Name == "Outer");
    Region region = outer.Regions[0];
    State a = region.Subvertices.OfType<State>().Single(static s => s.Name == "A");

    top.State.ShouldBeNull();
    region.State.ShouldBeSameAs(outer);
    outer.Container.ShouldBeSameAs(top);
    a.Container.ShouldBeSameAs(region);
    a.Regions[0].State.ShouldBeSameAs(a);
    await Task.CompletedTask;
  }

  public static async Task Default_entry_Should_EnterTheCompositeThenEachInitialSubstate()
  {
    (NestLogMachine machine, NestLog log) = Started();

    log.Entries.ShouldBe(["enter Outer", "enter A", "enter A1"]);
    machine.State.ShouldBe(Nest.A1);
    await Task.CompletedTask;
  }

  public static async Task Active_state_configuration_Should_ListTheCompositeChainOutermostFirst()
  {
    (NestLogMachine machine, _) = Started();

    machine.Configuration.ActiveStates.ShouldBe(["Outer", "A", "A1"]);
    machine.Configuration.History.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Explicit_entry_Should_EnterTheAncestorsOutermostFirstWithoutDefaultEntry()
  {
    (NestLogMachine machine, NestLog log) = Started();
    machine.Send(new NestLeave());

    Send(machine, log, new NestEnterA2(), ["Outer", "A", "A2"], ["exit Out", "enter Outer", "enter A", "enter A2"]);
    await Task.CompletedTask;
  }

  public static async Task Exiting_a_State_Should_ExitInnermostFirst()
  {
    (NestLogMachine machine, NestLog log) = Started();

    Send(machine, log, new NestLeave(), ["Out"], ["exit A1", "exit A", "exit Outer", "effect Outer->Out", "enter Out"]);
    await Task.CompletedTask;
  }

  public static async Task Transition_execution_sequence_Should_StopExitingAtTheLeastCommonAncestor()
  {
    (NestLogMachine machine, NestLog log) = Started();
    machine.Send(new NestNext());

    Send(machine, log, new NestOver(), ["Outer", "B"], ["exit A2", "exit A", "effect A2->B", "enter B"]);
    await Task.CompletedTask;
  }

  public static async Task Firing_priorities_Should_PreferTheInnermostSourceState()
  {
    (NestLogMachine machine, NestLog log) = Started();

    Send(machine, log, new NestPing(), ["Outer", "A", "A2"], ["exit A1", "effect A1 ping", "enter A2"]);
    await Task.CompletedTask;
  }

  public static async Task Enabled_transitions_Should_IncludeTheContainersWhenTheSubstateHasNone()
  {
    (NestLogMachine machine, NestLog log) = Started();
    machine.Send(new NestNext());

    Send(machine, log, new NestPing(), ["Out"], ["exit A2", "exit A", "exit Outer", "effect Outer ping", "enter Out"]);
    await Task.CompletedTask;
  }

  public static async Task External_transition_kind_Should_ExitAndReenterTheCompositeSource()
  {
    (NestLogMachine machine, NestLog log) = Started();

    Send
    (
      machine,
      log,
      new NestReset(),
      ["Outer", "A", "A2"],
      ["exit A1", "exit A", "exit Outer", "effect reset", "enter Outer", "enter A", "enter A2"]
    );
    await Task.CompletedTask;
  }

  public static async Task Local_transition_kind_Should_NotExitTheCompositeSource()
  {
    (NestLogMachine machine, NestLog log) = Started();

    Send(machine, log, new NestJump(), ["Outer", "A", "A2"], ["exit A1", "exit A", "effect jump", "enter A", "enter A2"]);
    await Task.CompletedTask;
  }

  public static async Task Internal_transition_kind_Should_KeepTheActiveSubstates()
  {
    (NestLogMachine machine, NestLog log) = Started();

    Send(machine, log, new NestTick(), ["Outer", "A", "A1"], ["effect tick"]);
    await Task.CompletedTask;
  }

  public static async Task External_self_transition_Should_ExitAndReenterByDefaultEntry()
  {
    (NestLogMachine machine, NestLog log) = Started();
    machine.Send(new NestNext());

    Send(machine, log, new NestSelf(), ["Outer", "A", "A1"], ["exit A2", "exit A", "exit Outer", "enter Outer", "enter A", "enter A1"]);
    await Task.CompletedTask;
  }

  public static async Task FinalState_in_a_region_Should_StayActiveUnderItsComposite()
  {
    (NestLogMachine machine, NestLog log) = Started();
    machine.Send(new NestNext());

    Send(machine, log, new NestNext(), ["Outer", "A", "ADone"], ["exit A2"]);
    machine.IsCompleted.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Transition_state_is_local_Should_RejectATargetOutsideTheSource()
  {
    StateMachineBuilder<Nest, NestLog> builder = Machine.Named<Nest, NestLog>("local")
      .Initial(Nest.Outer)
      .State(Nest.Outer, o => o.Initial(Nest.A).State(Nest.A, static _ => { }).On<NestJump>().GoToLocal(Nest.Out).Done())
      .State(Nest.Out, static _ => { });

    Should.Throw<InvalidOperationException>(builder.Build).Message.ShouldContain("state_is_local");
    await Task.CompletedTask;
  }

  public static async Task Region_default_entry_Should_RequireAnInitialPseudostateInAComposite()
  {
    StateMachineBuilder<Nest, NestLog> builder = Machine.Named<Nest, NestLog>("no-initial")
      .Initial(Nest.Outer)
      .State(Nest.Outer, static o => o.State(Nest.A, static _ => { }));

    Should.Throw<InvalidOperationException>(builder.Build).Message.ShouldContain("has no initial pseudostate");
    await Task.CompletedTask;
  }

  public static async Task Region_initial_vertex_Should_RejectASecondInitialInAComposite()
  {
    Should.Throw<InvalidOperationException>
    (
      () => Machine.Named<Nest, NestLog>("two-initials").State(Nest.Outer, static o => o.Initial(Nest.A).Initial(Nest.B))
    ).Message.ShouldContain("initial_vertex");
    await Task.CompletedTask;
  }

  public static async Task Namespace_members_distinguishable_Should_RejectAnIdDeclaredAtTwoDepths()
  {
    StateMachineBuilder<Nest, NestLog> builder = Machine.Named<Nest, NestLog>("twice")
      .Initial(Nest.Outer)
      .State(Nest.Outer, static o => o.Initial(Nest.A).State(Nest.A, static _ => { }))
      .State(Nest.A, static _ => { });

    Should.Throw<InvalidOperationException>(builder.Build).Message.ShouldContain("members_distinguishable");
    await Task.CompletedTask;
  }

  public static async Task Configure_lambda_Should_RefuseDoneAndUnfinishedTransitions()
  {
    StateMachineBuilder<Nest, NestLog> machine = Machine.Named<Nest, NestLog>("lambda");

    Should.Throw<InvalidOperationException>(() => machine.State(Nest.Out, static x => x.Done())).Message.ShouldContain("Remove .Done()");
    Should.Throw<InvalidOperationException>(() => machine.State(Nest.Out, static x => x.On<NestBack>().GoTo(Nest.Out))).Message.ShouldContain("not completed");
    await Task.CompletedTask;
  }

  public static async Task Restore_Should_RefuseACompositeAsTheActiveState()
  {
    Should.Throw<ArgumentOutOfRangeException>(() => new NestLogMachine().Restore(Nest.Outer, new NestLog()));

    NestLogMachine machine = new();
    machine.Restore(Nest.A2, new NestLog());
    machine.Configuration.ActiveStates.ShouldBe(["Outer", "A", "A2"]);
    await Task.CompletedTask;
  }
}
