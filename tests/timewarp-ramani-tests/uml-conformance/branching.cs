#region Purpose
// UML 2.5.1 conformance for 060-004: guards (14.2.3.8, 14.2.3.9.2), internal transitions
// (14.2.3.8.1, 14.5.11.8), choice and junction (14.2.3.7, 14.5.6.7), the else guard and
// conflicting transitions (14.2.3.9.3, 14.2.3.9.4). One test per normative rule, named after it.
#endregion
#region Design
// Run-time rules use the generated BranchLogMachine (branch-log-machine.cs); model and builder rules
// use the run-time StateMachineDefinition. The builder chains that must throw are built on a
// variable, so the generator ignores them (as in transition.cs).
//
// Transition_guard_Should_EnableTheTransitionOnlyWhenItHolds:
// UML 2.5.1 14.2.3.9.2 Enabled Transitions: a Transition is enabled when its source State is
// active, the event matches a Trigger, and "the guard Constraint ... evaluates to true". With a
// false guard no Transition is enabled and the event is discarded (14.2.3.9.1).
//
// Transition_guard_evaluation_Should_PrecedeTheExitOfTheSource:
// UML 2.5.1 14.2.3.9.2: the guards of the candidate Transitions are evaluated to find the enabled
// set before a Transition is selected and fired, so a guard runs before any exit Behavior.
//
// Transition_kind_internal_Should_RunOnlyTheEffect:
// UML 2.5.1 14.2.3.8.1 kind = internal: "the Transition is executed without exiting or re-entering
// the State in which it is defined"; only its effect Behavior runs.
//
// Transition_state_is_internal_Should_HaveTheStateAsSourceAndTarget:
// UML 2.5.1 14.5.11.8 Transition constraint state_is_internal: a Transition with kind internal has
// a State as its source, and its source and target are equal.
//
// Transition_guard_Should_BeAConstraintOnTheTransition:
// UML 2.5.1 14.2.2 Figure 14.1: Transition guard 0..1, a Constraint. Ramani stores the author's
// guard delegate as the Constraint's specification, and `.Else()` as the predefined else guard.
//
// Transition_guard_multiplicity_Should_RejectASecondGuard:
// UML 2.5.1 Figure 14.1 guard 0..1: a second guard (or a guard and else) is rejected.
//
// Transition_single_target_Should_RejectInternalWithAnotherTarget:
// UML 2.5.1 14.2.3.8: a Transition has a single target Vertex; internal, GoTo and a pseudostate
// target are alternatives.
//
// Pseudostate_choice_Should_EvaluateGuardsAfterTheExitAndTheEffect:
// UML 2.5.1 14.2.3.7 choice: "the guards ... are evaluated dynamically, when the compound
// transition traversal reaches this Pseudostate": after the exit of the source and the effect of
// the incoming Transition, so the guard sees the effect's change.
//
// Pseudostate_junction_Should_EvaluateGuardsBeforeTheExit:
// UML 2.5.1 14.2.3.7 junction: a static conditional branch; the guards of the segments after the
// junction are evaluated before the compound transition executes, so before the exit and the
// effect, and they see the context as it was.
//
// Pseudostate_else_Should_BeTakenWhenNoOtherGuardHolds:
// UML 2.5.1 14.2.3.7: "a predefined guard denoted 'else' ... is enabled if all the guards
// labeling the other Transitions are false". Shown on the junction (Level 1, so else -> Right) and
// on Ramani's state-level Else (Pick).
//
// Pseudostate_else_at_most_one_Should_RejectASecondElse:
// UML 2.5.1 14.2.3.7: the else guard "may be defined for at most one outgoing Transition".
//
// Pseudostate_choice_vertex_and_junction_vertex_Should_NeedIncomingAndOutgoing:
// UML 2.5.1 14.5.6.7 Pseudostate constraints choice_vertex and junction_vertex: "In a complete
// StateMachine, a choice/junction Vertex must have at least one incoming and one outgoing Transition."
//
// Pseudostate_names_Should_ResolveAndBeDistinct:
// UML 2.5.1 14.5.11.8 transition_vertices for pseudostates: a GoToChoice/GoToJunction name must be
// a declared pseudostate of that kind; 7.8.10 members_distinguishable: a pseudostate name is not
// also a state name.
//
// Pseudostate_outgoing_from_initial_Should_HaveNoGuardOrTrigger:
// UML 2.5.1 14.5.6.7 Pseudostate constraint outgoing_from_initial: the outgoing Transition of an
// initial Vertex has no guard or trigger. The builder cannot declare one (SM005 at compile time).
//
// Transition_conflicting_same_priority_Should_FailFastBeforeAnyExit:
// UML 2.5.1 14.2.3.9.3 Conflicting Transitions and 14.2.3.9.4 Firing priorities: two enabled
// Transitions leaving the same State conflict and have the same priority, and UML selects one
// arbitrarily. Ramani fails fast instead: the step throws before any exit Behavior, so the state
// is unchanged (deliberate deviation, see StateMachineBuilder Design).
#endregion

using RamaniExamples;

namespace RamaniUmlConformance;

[TestTag("Uml")]
public class Branching_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Branching_Given_>();

  private static (BranchLogMachine Machine, BranchLog Log) Started()
  {
    BranchLogMachine branchLogMachine = new();
    BranchLog branchLog = new();
    branchLogMachine.Start(branchLog);
    branchLog.Entries.Clear();
    return (branchLogMachine, branchLog);
  }

  public static async Task Transition_guard_Should_EnableTheTransitionOnlyWhenItHolds()
  {
    (BranchLogMachine branchLogMachine, BranchLog branchLog) = Started();

    branchLogMachine.Send(new Gate());
    branchLogMachine.State.ShouldBe(Branch.Home);
    branchLogMachine.Unhandled.ShouldBe(["Gate in Home"]);

    branchLog.GateOpen = true;
    branchLogMachine.Send(new Gate());
    branchLogMachine.State.ShouldBe(Branch.Left);
    await Task.CompletedTask;
  }

  public static async Task Transition_guard_evaluation_Should_PrecedeTheExitOfTheSource()
  {
    (BranchLogMachine branchLogMachine, BranchLog branchLog) = Started();
    branchLog.GateOpen = true;

    branchLogMachine.Send(new Gate());

    branchLog.Entries.ShouldBe(["guard Gate", "exit Home", "enter Left"]);
    await Task.CompletedTask;
  }

  public static async Task Transition_kind_internal_Should_RunOnlyTheEffect()
  {
    (BranchLogMachine branchLogMachine, BranchLog branchLog) = Started();

    branchLogMachine.Send(new Tick());

    branchLogMachine.State.ShouldBe(Branch.Home);
    branchLog.Entries.ShouldBe(["effect Tick"]);
    await Task.CompletedTask;
  }

  public static async Task Transition_state_is_internal_Should_HaveTheStateAsSourceAndTarget()
  {
    Region region = BranchLogMachine.Definition().Regions[0];

    Transition tickTransition = region.Transitions.Single(static transition => transition.TransitionKind == TransitionKind.Internal);
    tickTransition.SourceVertex.ShouldBeAssignableTo<State>();
    tickTransition.TargetVertex.ShouldBeSameAs(tickTransition.SourceVertex);
    await Task.CompletedTask;
  }

  public static async Task Transition_guard_Should_BeAConstraintOnTheTransition()
  {
    Region region = BranchLogMachine.Definition().Regions[0];

    Transition gateTransition = region.Transitions.Single(static transition => transition.Triggers.Count == 1 && transition.Triggers[0].SignalType == typeof(Gate));
    Func<BranchLog, Gate, bool> guard = gateTransition.GuardConstraint.ShouldNotBeNull().SpecificationDelegate.ShouldBeOfType<Func<BranchLog, Gate, bool>>();
    guard(new BranchLog { GateOpen = true }, new Gate()).ShouldBeTrue();
    guard(new BranchLog(), new Gate()).ShouldBeFalse();

    Transition pickElseTransition = region.Transitions.Single(static transition => transition.GuardConstraint is { IsElse: true } && transition.SourceVertex is State);
    pickElseTransition.GuardConstraint!.SpecificationDelegate.ShouldBeNull();
    region.Transitions.Where(static transition => transition.Triggers.Count == 1 && transition.Triggers[0].SignalType == typeof(Tick)).ShouldAllBe(static transition => transition.GuardConstraint == null);
    await Task.CompletedTask;
  }

  public static async Task Transition_guard_multiplicity_Should_RejectASecondGuard()
  {
    TransitionBuilder<Branch, BranchLog, Gate> guardedTransitionBuilder = Machine.Named<Branch, BranchLog>("m").State(Branch.Home).On<Gate>().When(static (_, _) => true);
    TransitionBuilder<Branch, BranchLog, Gate> elseGuardedTransitionBuilder = Machine.Named<Branch, BranchLog>("m").State(Branch.Home).On<Gate>().Else();

    Should.Throw<InvalidOperationException>(() => guardedTransitionBuilder.When(static (_, _) => false)).Message.ShouldContain("guard 0..1");
    Should.Throw<InvalidOperationException>(() => guardedTransitionBuilder.Else()).Message.ShouldContain("guard 0..1");
    Should.Throw<InvalidOperationException>(() => elseGuardedTransitionBuilder.When(static (_, _) => true)).Message.ShouldContain("guard 0..1");
    await Task.CompletedTask;
  }

  public static async Task Transition_single_target_Should_RejectInternalWithAnotherTarget()
  {
    StateBuilder<Branch, BranchLog> stateBuilder = Machine.Named<Branch, BranchLog>("m").State(Branch.Home);

    Should.Throw<InvalidOperationException>(() => stateBuilder.On<Tick>().Internal().GoTo(Branch.Left)).Message.ShouldContain("is internal");
    Should.Throw<InvalidOperationException>(() => stateBuilder.On<Tick>().GoTo(Branch.Left).Internal());
    Should.Throw<InvalidOperationException>(() => stateBuilder.On<Tick>().GoToChoice("c").GoToJunction("j"));
    await Task.CompletedTask;
  }

  public static async Task Pseudostate_choice_Should_EvaluateGuardsAfterTheExitAndTheEffect()
  {
    (BranchLogMachine branchLogMachine, BranchLog branchLog) = Started();

    branchLogMachine.Send(new ViaChoice());

    branchLog.Entries.ShouldBe(["exit Home", "effect ViaChoice", "choice guard sees Level 2", "enter Left"]);
    branchLogMachine.State.ShouldBe(Branch.Left);
    await Task.CompletedTask;
  }

  public static async Task Pseudostate_junction_Should_EvaluateGuardsBeforeTheExit()
  {
    (BranchLogMachine branchLogMachine, BranchLog branchLog) = Started();

    branchLogMachine.Send(new ViaJunction());

    branchLog.Entries.ShouldBe(["junction guard sees Level 1", "exit Home", "effect ViaJunction", "enter Right"]);
    branchLogMachine.State.ShouldBe(Branch.Right);
    await Task.CompletedTask;
  }

  public static async Task Pseudostate_else_Should_BeTakenWhenNoOtherGuardHolds()
  {
    (BranchLogMachine junctionBranchLogMachine, _) = Started();
    junctionBranchLogMachine.Send(new ViaJunction());
    junctionBranchLogMachine.State.ShouldBe(Branch.Right);

    (BranchLogMachine pickLeftBranchLogMachine, _) = Started();
    pickLeftBranchLogMachine.Send(new Pick(Left: true));
    pickLeftBranchLogMachine.State.ShouldBe(Branch.Left);

    (BranchLogMachine pickElseBranchLogMachine, _) = Started();
    pickElseBranchLogMachine.Send(new Pick(Left: false));
    pickElseBranchLogMachine.State.ShouldBe(Branch.Right);
    await Task.CompletedTask;
  }

  public static async Task Pseudostate_else_at_most_one_Should_RejectASecondElse()
  {
    PseudostateBuilder<Branch, BranchLog> choicePseudostateBuilder = Machine.Named<Branch, BranchLog>("m").Choice("c").Else(Branch.Left);

    Should.Throw<InvalidOperationException>(() => choicePseudostateBuilder.Else(Branch.Right)).Message.ShouldContain("at most one outgoing");
    await Task.CompletedTask;
  }

  public static async Task Pseudostate_choice_vertex_and_junction_vertex_Should_NeedIncomingAndOutgoing()
  {
    StateMachineBuilder<Branch, BranchLog> noIncomingStateMachineBuilder = Machine.Named<Branch, BranchLog>("m")
      .Initial(Branch.Home)
      .State(Branch.Home).Done()
      .State(Branch.Left).Done()
      .Choice("c").Else(Branch.Left).Done();
    StateMachineBuilder<Branch, BranchLog> noOutgoingStateMachineBuilder = Machine.Named<Branch, BranchLog>("m")
      .Initial(Branch.Home)
      .State(Branch.Home).On<Tick>().GoToJunction("j").Done().Done()
      .Junction("j").Done();

    Should.Throw<InvalidOperationException>(() => noIncomingStateMachineBuilder.Build()).Message.ShouldContain("choice_vertex");
    Should.Throw<InvalidOperationException>(() => noOutgoingStateMachineBuilder.Build()).Message.ShouldContain("junction_vertex");
    await Task.CompletedTask;
  }

  public static async Task Pseudostate_names_Should_ResolveAndBeDistinct()
  {
    StateMachineBuilder<Branch, BranchLog> wrongKindStateMachineBuilder = Machine.Named<Branch, BranchLog>("m")
      .Initial(Branch.Home)
      .State(Branch.Home).On<Tick>().GoToJunction("c").Done().Done()
      .State(Branch.Left).Done()
      .Choice("c").Else(Branch.Left).Done();
    StateMachineBuilder<Branch, BranchLog> stateNameStateMachineBuilder = Machine.Named<Branch, BranchLog>("m").State(Branch.Left).Done();

    Should.Throw<InvalidOperationException>(() => wrongKindStateMachineBuilder.Build()).Message.ShouldContain("transition_vertices");
    Should.Throw<InvalidOperationException>(() => stateNameStateMachineBuilder.Choice("Left").Else(Branch.Left).Done()).Message.ShouldContain("members_distinguishable");
    await Task.CompletedTask;
  }

  public static async Task Pseudostate_outgoing_from_initial_Should_HaveNoGuardOrTrigger()
  {
    Region region = BranchLogMachine.Definition().Regions[0];

    Transition initialTransition = region.Outgoing(region.InitialPseudostate).ShouldHaveSingleItem();
    initialTransition.GuardConstraint.ShouldBeNull();
    initialTransition.Triggers.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Transition_conflicting_same_priority_Should_FailFastBeforeAnyExit()
  {
    (BranchLogMachine branchLogMachine, BranchLog branchLog) = Started();

    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(() => branchLogMachine.Send(new Overlap()));

    invalidOperationException.Message.ShouldContain("more than one transition on Overlap is enabled");
    branchLogMachine.State.ShouldBe(Branch.Home);
    branchLog.Entries.ShouldBeEmpty();
    await Task.CompletedTask;
  }
}
