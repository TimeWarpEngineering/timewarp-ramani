#region Purpose
// Run-time builder tests for 060-007 (deferral, state invariants and completion transitions): the rules
// Build/Done enforce with InvalidOperationException, and how Build lowers the new constructs into the
// UML object model (State.DeferrableTriggers, State.Invariants, completion and violation transitions).
#endregion
#region Design
// The chains are real C# compiled in this project, and the generator runs over them. They are kept in
// a non-partial class and assigned to variables before Build(): the generator ignores a Build() whose
// receiver is not a Machine.Named expression, so no machine type is generated. The state, signal and
// context types are local to this file (Ph4 prefix) to avoid clashing with the other test files.
// Exception messages are asserted by a short fragment only.
#endregion

namespace RamaniBuilderTests;

public enum Ph4State { Idle, Busy, Failed }

public sealed record Ph4Go : ISignal;

public sealed record Ph4Work : ISignal;

public sealed class Ph4Ctx
{
  public int Count { get; set; }
}

[TestTag("Builder")]
public class Phase4_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Phase4_Given_>();

  private static State StateOf(StateMachineDefinition stateMachineDefinition, Ph4State ph4State) =>
    stateMachineDefinition.Regions[0].Subvertices.OfType<State>().Single(state => state.IdEnum.Equals(ph4State));

  public static async Task Defer_Twice_Should_Throw()
  {
    StateBuilder<Ph4State, Ph4Ctx> stateBuilder = Machine.Named<Ph4State, Ph4Ctx>("twice").State(Ph4State.Idle).Defer<Ph4Work>();

    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(() => stateBuilder.Defer<Ph4Work>());
    invalidOperationException.Message.ShouldContain("already defers Ph4Work");
    await Task.CompletedTask;
  }

  public static async Task Defer_TwoDifferentTypes_Should_Build()
  {
    StateMachineBuilder<Ph4State, Ph4Ctx> stateMachineBuilder = Machine.Named<Ph4State, Ph4Ctx>("two")
      .Initial(Ph4State.Idle)
      .State(Ph4State.Idle).Defer<Ph4Work>().Defer<Ph4Go>().Done();

    StateOf(stateMachineBuilder.Build(), Ph4State.Idle).DeferrableTriggers.Select(static trigger => trigger.SignalType).ShouldBe([typeof(Ph4Work), typeof(Ph4Go)]);
    await Task.CompletedTask;
  }

  public static async Task Invariant_DuplicateName_Should_Throw()
  {
    StateBuilder<Ph4State, Ph4Ctx> stateBuilder = Machine.Named<Ph4State, Ph4Ctx>("dup").State(Ph4State.Busy).Invariant(static ph4Ctx => ph4Ctx.Count >= 0, "NonNegative");

    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(() => stateBuilder.Invariant(static ph4Ctx => ph4Ctx.Count < 10, "NonNegative"));
    invalidOperationException.Message.ShouldContain("already has an invariant named 'NonNegative'");
    await Task.CompletedTask;
  }

  public static async Task Invariant_EmptyName_Should_ThrowArgumentException()
  {
    StateBuilder<Ph4State, Ph4Ctx> stateBuilder = Machine.Named<Ph4State, Ph4Ctx>("empty").State(Ph4State.Busy);

    Should.Throw<ArgumentException>(() => stateBuilder.Invariant(static ph4Ctx => ph4Ctx.Count >= 0, string.Empty));
    await Task.CompletedTask;
  }

  public static async Task Invariant_NullCondition_Should_ThrowArgumentNullException()
  {
    StateBuilder<Ph4State, Ph4Ctx> stateBuilder = Machine.Named<Ph4State, Ph4Ctx>("null").State(Ph4State.Busy);

    Should.Throw<ArgumentNullException>(() => stateBuilder.Invariant(null!, "NonNegative"));
    await Task.CompletedTask;
  }

  public static async Task OnViolation_Internal_Should_ThrowAtDone()
  {
    TransitionBuilder<Ph4State, Ph4Ctx, InvariantViolated> violationTransitionBuilder = Machine.Named<Ph4State, Ph4Ctx>("internal")
      .State(Ph4State.Busy).OnViolation().Internal();

    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(() => violationTransitionBuilder.Done());
    invalidOperationException.Message.ShouldContain("leaves the violated state");
    await Task.CompletedTask;
  }

  public static async Task OnViolation_GoToLocal_Should_ThrowAtDone()
  {
    TransitionBuilder<Ph4State, Ph4Ctx, InvariantViolated> violationTransitionBuilder = Machine.Named<Ph4State, Ph4Ctx>("local")
      .State(Ph4State.Busy).OnViolation().GoToLocal(Ph4State.Failed);

    Should.Throw<InvalidOperationException>(() => violationTransitionBuilder.Done()).Message.ShouldContain("leaves the violated state");
    await Task.CompletedTask;
  }

  public static async Task OnViolation_GoToChoice_Should_ThrowAtDone()
  {
    TransitionBuilder<Ph4State, Ph4Ctx, InvariantViolated> violationTransitionBuilder = Machine.Named<Ph4State, Ph4Ctx>("choice")
      .State(Ph4State.Busy).OnViolation().GoToChoice("pick");

    Should.Throw<InvalidOperationException>(() => violationTransitionBuilder.Done()).Message.ShouldContain("leaves the violated state");
    await Task.CompletedTask;
  }

  public static async Task OnCompletion_WithoutATarget_Should_ThrowAtDone()
  {
    CompletionTransitionBuilder<Ph4State, Ph4Ctx> completionTransitionBuilder = Machine.Named<Ph4State, Ph4Ctx>("no-target").State(Ph4State.Busy).OnCompletion();

    InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(() => completionTransitionBuilder.Done());
    invalidOperationException.Message.ShouldContain("has no target");
    await Task.CompletedTask;
  }

  public static async Task OnCompletion_SecondTarget_Should_Throw()
  {
    CompletionTransitionBuilder<Ph4State, Ph4Ctx> completionTransitionBuilder = Machine.Named<Ph4State, Ph4Ctx>("two-targets").State(Ph4State.Busy).OnCompletion().GoTo(Ph4State.Idle);

    Should.Throw<InvalidOperationException>(() => completionTransitionBuilder.GoTo(Ph4State.Failed)).Message.ShouldContain("already targets");
    await Task.CompletedTask;
  }

  public static async Task Build_Should_LowerDeferIntoDeferrableTriggers()
  {
    StateMachineBuilder<Ph4State, Ph4Ctx> stateMachineBuilder = Machine.Named<Ph4State, Ph4Ctx>("defer")
      .Initial(Ph4State.Idle)
      .State(Ph4State.Idle).Defer<Ph4Work>().On<Ph4Go>().GoTo(Ph4State.Busy).Done().Done()
      .State(Ph4State.Busy).Done();

    StateMachineDefinition stateMachineDefinition = stateMachineBuilder.Build();

    Trigger trigger = StateOf(stateMachineDefinition, Ph4State.Idle).DeferrableTriggers.ShouldHaveSingleItem();
    trigger.SignalType.ShouldBe(typeof(Ph4Work));
    StateOf(stateMachineDefinition, Ph4State.Busy).DeferrableTriggers.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Build_Should_LowerInvariantIntoStateInvariants()
  {
    StateMachineBuilder<Ph4State, Ph4Ctx> stateMachineBuilder = Machine.Named<Ph4State, Ph4Ctx>("invariant")
      .Initial(Ph4State.Idle)
      .State(Ph4State.Idle).Done()
      .State(Ph4State.Busy)
        .Invariant(static ph4Ctx => ph4Ctx.Count >= 0, "NonNegative")
        .Invariant(static ph4Ctx => ph4Ctx.Count < 10, "Small")
        .Done();

    StateMachineDefinition stateMachineDefinition = stateMachineBuilder.Build();

    StateOf(stateMachineDefinition, Ph4State.Idle).Invariants.ShouldBeEmpty();
    IReadOnlyList<Constraint> invariants = StateOf(stateMachineDefinition, Ph4State.Busy).Invariants;
    invariants.Select(static invariantConstraint => invariantConstraint.Name).ShouldBe(["NonNegative", "Small"]);
    invariants.ShouldAllBe(static invariantConstraint => invariantConstraint.SpecificationDelegate != null);
    await Task.CompletedTask;
  }

  public static async Task Build_Should_LowerOnCompletionIntoATransitionWithNoTriggers()
  {
    StateMachineBuilder<Ph4State, Ph4Ctx> stateMachineBuilder = Machine.Named<Ph4State, Ph4Ctx>("completion")
      .Initial(Ph4State.Idle)
      .State(Ph4State.Idle).OnCompletion().GoTo(Ph4State.Busy).Done().Done()
      .State(Ph4State.Busy).Done();

    StateMachineDefinition stateMachineDefinition = stateMachineBuilder.Build();

    Region region = stateMachineDefinition.Regions[0];
    Transition completionTransition = region.Outgoing(StateOf(stateMachineDefinition, Ph4State.Idle)).ShouldHaveSingleItem();
    completionTransition.Triggers.Count.ShouldBe(0);
    completionTransition.IsCompletion.ShouldBeTrue();
    completionTransition.TargetVertex.ShouldBeSameAs(StateOf(stateMachineDefinition, Ph4State.Busy));
    await Task.CompletedTask;
  }

  public static async Task Build_Should_LowerOnViolationIntoATransitionOnInvariantViolated()
  {
    StateMachineBuilder<Ph4State, Ph4Ctx> stateMachineBuilder = Machine.Named<Ph4State, Ph4Ctx>("violation")
      .Initial(Ph4State.Idle)
      .State(Ph4State.Idle).Done()
      .State(Ph4State.Busy)
        .Invariant(static ph4Ctx => ph4Ctx.Count >= 0, "NonNegative")
        .OnViolation().GoTo(Ph4State.Failed).Done()
        .Done()
      .State(Ph4State.Failed).Done();

    StateMachineDefinition stateMachineDefinition = stateMachineBuilder.Build();

    Region region = stateMachineDefinition.Regions[0];
    Transition violationTransition = region.Outgoing(StateOf(stateMachineDefinition, Ph4State.Busy)).ShouldHaveSingleItem();
    violationTransition.Triggers.ShouldHaveSingleItem().SignalType.ShouldBe(typeof(InvariantViolated));
    violationTransition.IsCompletion.ShouldBeFalse();
    violationTransition.TargetVertex.ShouldBeSameAs(StateOf(stateMachineDefinition, Ph4State.Failed));
    await Task.CompletedTask;
  }

  public static async Task ExitViaOnViolationOrFault_Should_ThrowAtDone()
  {
    StateBuilder<Ph4State, Ph4Ctx> stateBuilder = Machine.Named<Ph4State, Ph4Ctx>("exit").ExitPoint("out").State(Ph4State.Busy);
    Should.Throw<InvalidOperationException>(() => stateBuilder.OnViolation().ExitVia("out").Done()).Message.ShouldContain("exit point");
    Should.Throw<InvalidOperationException>(() => stateBuilder.OnFault().ExitVia("out").Done()).Message.ShouldContain("exit point");
    await Task.CompletedTask;
  }
}
