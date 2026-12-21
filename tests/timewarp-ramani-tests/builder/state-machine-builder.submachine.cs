#region Purpose
// Run-time builder tests for 060-009 (submachine states, entry and exit points): the rules Build and the
// builder verbs enforce with exceptions, each named after its UML constraint, and how Build lowers the
// connection points and references into the UML object model.
#endregion
#region Design
// Same shape as state-machine-builder.do-activity.cs: chains in a non-partial class, assigned to
// variables before Build(), so no machine type is generated. Types are local to this file (Sub9 prefix);
// the submachine type is HostLogMachine's InnerLogMachine, a generated machine over SubCtx.
//
// SubmachineState_WithARegion_Should_Throw:
// 14.5.9.8 submachine_or_regions: "A State is not allowed to have both a submachine and Regions."
//
// ViaEntry_OnAStateThatIsNotASubmachineState_Should_Throw:
// 14.5.9.8 submachine_states: "Only submachine States can have connection point references."
//
// ExitVia_ToAnUndeclaredExitPoint_Should_ThrowAtBuild:
// 14.5.11.8 transition_vertices: a transition's target is a vertex of the same machine, so ExitVia
// names a declared exit point.
//
// ConnectionPoint_DeclaredTwice_Should_Throw:
// 7.8.10 members_distinguishable: the machine's connection points are named apart.
//
// ConnectionPoint_WithANameThatIsNotAnIdentifier_Should_Throw:
// Ramani: a connection point name becomes part of generated member names (EnterVia_, ExitedVia_).
//
// TwoUnguardedEntryReferences_Should_Throw:
// Ramani: two unguarded entry references overlap; the builder fails fast instead of choosing.
//
// Submachine_OverAnotherContext_Should_ThrowAtBuild:
// 14.2.3.4.7, Ramani: a submachine shares its containing machine's context object, so its type must be
// a generated machine over the same context.
//
// SubmachineState_WithADeferral_Should_Throw:
// Ramani (060-009 scope): deferral, invariants and a doActivity on a submachine state are refused.
//
// Build_Should_LowerConnectionPoints:
// 14.5.10 connectionPoint: Build lowers entry and exit points into the definition's ConnectionPoints,
// with the entry point's one outgoing transition to its target (14.2.3.7 entryPoint).
//
// Build_Should_LowerViaExitIntoTransitionsFromTheReference:
// 14.2.3.5: the ViaExit transitions leave the exit ConnectionPointReference, not the state.
#endregion

using RamaniExamples;

namespace RamaniBuilderTests;

public enum Sub9State { Idle, Hold, End }

public sealed record Sub9Go : ISignal;

[TestTag("Builder")]
public class Submachine_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Submachine_Given_>();

  public static async Task SubmachineState_WithARegion_Should_Throw()
  {
    Should.Throw<InvalidOperationException>
    (
      () => Machine.Named<Sub9State, SubCtx>("regions").Submachine<InnerLogMachine>(Sub9State.Hold, stateBuilder => stateBuilder.Initial(Sub9State.Idle))
    ).Message.ShouldContain("14.5.9.8 submachine_or_regions");
    await Task.CompletedTask;
  }

  public static async Task ViaEntry_OnAStateThatIsNotASubmachineState_Should_Throw()
  {
    StateBuilder<Sub9State, SubCtx> stateBuilder = Machine.Named<Sub9State, SubCtx>("plain").State(Sub9State.Idle);

    Should.Throw<InvalidOperationException>(() => stateBuilder.ViaEntry("deep")).Message.ShouldContain("14.5.9.8 submachine_states");
    Should.Throw<InvalidOperationException>(() => stateBuilder.ViaExit("out", static exitTransitionBuilder => exitTransitionBuilder.GoTo(Sub9State.End))).Message.ShouldContain("14.5.9.8 submachine_states");
    await Task.CompletedTask;
  }

  public static async Task ExitVia_ToAnUndeclaredExitPoint_Should_ThrowAtBuild()
  {
    StateMachineBuilder<Sub9State, SubCtx> stateMachineBuilder = Machine.Named<Sub9State, SubCtx>("undeclared")
      .Initial(Sub9State.Idle)
      .State(Sub9State.Idle).On<Sub9Go>().ExitVia("gone").Done().Done();

    Should.Throw<InvalidOperationException>(() => stateMachineBuilder.Build()).Message.ShouldContain("not a declared exit point");
    await Task.CompletedTask;
  }

  public static async Task ConnectionPoint_DeclaredTwice_Should_Throw()
  {
    StateMachineBuilder<Sub9State, SubCtx> stateMachineBuilder = Machine.Named<Sub9State, SubCtx>("twice").EntryPoint("in", to: Sub9State.Idle);

    Should.Throw<InvalidOperationException>(() => stateMachineBuilder.ExitPoint("in")).Message.ShouldContain("members_distinguishable");
    await Task.CompletedTask;
  }

  public static async Task ConnectionPoint_WithANameThatIsNotAnIdentifier_Should_Throw()
  {
    Should.Throw<ArgumentException>(() => Machine.Named<Sub9State, SubCtx>("name").ExitPoint("human-merge"));
    await Task.CompletedTask;
  }

  public static async Task TwoUnguardedEntryReferences_Should_Throw()
  {
    Should.Throw<InvalidOperationException>
    (
      () => Machine.Named<Sub9State, SubCtx>("entries").Submachine<InnerLogMachine>(Sub9State.Hold, stateBuilder => stateBuilder.ViaEntry("deep").ViaEntry("other"))
    ).Message.ShouldContain("would overlap it");
    await Task.CompletedTask;
  }

  public static async Task Submachine_OverAnotherContext_Should_ThrowAtBuild()
  {
    StateMachineBuilder<Sub9State, StackCtx> stateMachineBuilder = Machine.Named<Sub9State, StackCtx>("context")
      .Initial(Sub9State.Hold)
      .Submachine<InnerLogMachine>(Sub9State.Hold, static _ => { });

    Should.Throw<InvalidOperationException>(() => stateMachineBuilder.Build()).Message.ShouldContain("shares its containing machine's context object");
    await Task.CompletedTask;
  }

  public static async Task SubmachineState_WithADeferral_Should_Throw()
  {
    Should.Throw<InvalidOperationException>
    (
      () => Machine.Named<Sub9State, SubCtx>("defer").Submachine<InnerLogMachine>(Sub9State.Hold, static stateBuilder => stateBuilder.Defer<Sub9Go>())
    ).Message.ShouldContain("060-009 scope");
    await Task.CompletedTask;
  }

  public static async Task Build_Should_LowerConnectionPoints()
  {
    StateMachineBuilder<Sub9State, SubCtx> stateMachineBuilder = Machine.Named<Sub9State, SubCtx>("points")
      .EntryPoint("in", to: Sub9State.Hold)
      .ExitPoint("out")
      .Initial(Sub9State.Idle)
      .State(Sub9State.Idle).On<Sub9Go>().ExitVia("out").Done().Done()
      .State(Sub9State.Hold).On<Sub9Go>().GoTo(Sub9State.Idle).Done().Done();

    StateMachineDefinition stateMachineDefinition = stateMachineBuilder.Build();

    stateMachineDefinition.ConnectionPoints.Select(static pointPseudostate => (pointPseudostate.Name, pointPseudostate.PseudostateKind)).ShouldBe([("in", PseudostateKind.EntryPoint), ("out", PseudostateKind.ExitPoint)]);
    Region region = stateMachineDefinition.Regions[0];
    region.Outgoing(stateMachineDefinition.ConnectionPoints[0]).ShouldHaveSingleItem().TargetVertex.Name.ShouldBe("Hold");
    region.Incoming(stateMachineDefinition.ConnectionPoints[1]).ShouldHaveSingleItem().SourceVertex.Name.ShouldBe("Idle");
    await Task.CompletedTask;
  }

  public static async Task Build_Should_LowerViaExitIntoTransitionsFromTheReference()
  {
    StateMachineBuilder<Sub9State, SubCtx> stateMachineBuilder = Machine.Named<Sub9State, SubCtx>("refs")
      .Initial(Sub9State.Hold)
      .Submachine<InnerLogMachine>(Sub9State.Hold, static stateBuilder => stateBuilder
        .ViaEntry("deep", static subCtx => subCtx.UseDeep)
        .ViaExit("out", static exitTransitionBuilder => exitTransitionBuilder.When(static subCtx => subCtx.UseDeep).GoTo(Sub9State.End))
        .ViaExit("out", static exitTransitionBuilder => exitTransitionBuilder.Else().GoTo(Sub9State.Idle)))
      .State(Sub9State.Idle).On<Sub9Go>().GoTo(Sub9State.Hold).Done().Done()
      .Final(Sub9State.End);

    StateMachineDefinition stateMachineDefinition = stateMachineBuilder.Build();

    State holdState = stateMachineDefinition.Regions[0].Subvertices.OfType<State>().First();
    holdState.SubmachineType.ShouldBe(typeof(InnerLogMachine));
    holdState.Connections.Count.ShouldBe(2);
    ConnectionPointReference exitConnectionPointReference = holdState.Connections[1];
    exitConnectionPointReference.PseudostateKind.ShouldBe(PseudostateKind.ExitPoint);
    exitConnectionPointReference.OwnerState.ShouldBeSameAs(holdState);
    Transition[] bindings = stateMachineDefinition.Regions[0].Outgoing(exitConnectionPointReference).ToArray();
    bindings.Select(static transition => transition.TargetVertex.Name).ShouldBe(["End", "Idle"]);
    bindings[1].GuardConstraint.ShouldNotBeNull().IsElse.ShouldBeTrue();
    stateMachineDefinition.Regions[0].Outgoing(holdState).ShouldBeEmpty();
    await Task.CompletedTask;
  }
}
