#region Purpose
// Run-time builder tests for 060-010 (named regions, orthogonal states): the rules Build and the builder
// verbs enforce with exceptions, each named after its UML constraint, and how Build lowers named regions
// into the UML object model.
#endregion
#region Design
// Same shape as state-machine-builder.submachine.cs: chains in a non-partial class, assigned to variables
// before Build(), so no machine type is generated. Types are local to this file (Reg prefix).
//
// Build_Should_LowerNamedRegionsIntoTheUmlModel:
// 14.2.3.4.1: a State with two or more Regions is orthogonal; 14.5.8.6 owned: each Region is owned by the
// State; 14.2.3.3: each Vertex knows its containing Region, and a Transition is owned by its source's Region.
//
// Region_DeclaredTwice_Should_Throw:
// 7.8.10 members_distinguishable: the regions of one State are named apart.
//
// Region_SecondInitial_Should_Throw:
// 14.5.8.6 initial_vertex: a Region has at most one initial Vertex.
//
// Region_WithoutInitial_Should_ThrowAtBuild:
// 14.2.3.2 / 14.2.3.4.5 default entry: Ramani deems a Region without an initial pseudostate ill defined.
//
// Region_InitialInAnotherRegion_Should_ThrowAtBuild:
// 14.2.3.4.5 default entry: the initial transition targets a direct substate of its own Region, not a
// state of a sibling Region.
//
// NamedRegions_BesideImplicitSubstates_Should_ThrowAtBuild:
// A state declares named regions or its implicit region, not both.
//
// NamedRegions_WithHistory_Should_ThrowAtBuild:
// 14.5.8.6: a history Pseudostate belongs to one Region; Ramani's .History(...) is for the implicit region.
//
// Transition_IntoASiblingRegion_Should_ThrowAtBuild:
// 14.2.3.7 fork (SM011): a transition from one region of an orthogonal State into another needs a fork.
//
// Transition_OutOfAndIntoTheOrthogonalState_Should_Build:
// A transition that leaves or re-enters the orthogonal state as a whole is not a cross-region transition.
//
// StateId_InTwoRegions_Should_ThrowAtBuild:
// 7.8.10, widened by 060-006: a state id names one state in the whole machine, across regions too.
#endregion

namespace RamaniBuilderTests;

public enum RegState { Top, A1, A2, B1, B2, Out, Sub }

public sealed record RegGo : ISignal;

public sealed class RegCtx;

[TestTag("Builder")]
public class Regions_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Regions_Given_>();

  private static StateMachineBuilder<RegState, RegCtx> Orthogonal(Action<StateBuilder<RegState, RegCtx>>? more = null) =>
    Machine.Named<RegState, RegCtx>("regions")
      .Initial(RegState.Top)
      .State(RegState.Top, topStateBuilder =>
      {
        topStateBuilder
          .Region("a", regionBuilder => regionBuilder
            .Initial(RegState.A1)
            .State(RegState.A1, stateBuilder => stateBuilder.On<RegGo>().GoTo(RegState.A2).Done())
            .State(RegState.A2, static _ => { }))
          .Region("b", regionBuilder => regionBuilder
            .Initial(RegState.B1)
            .State(RegState.B1, stateBuilder => stateBuilder.On<RegGo>().GoTo(RegState.B2).Done())
            .Final(RegState.B2));
        more?.Invoke(topStateBuilder);
      })
      .State(RegState.Out, static _ => { });

  public static async Task Build_Should_LowerNamedRegionsIntoTheUmlModel()
  {
    StateMachineDefinition stateMachineDefinition = Orthogonal().Build();

    State topState = stateMachineDefinition.Regions[0].Subvertices.OfType<State>().Single(static state => state.Name == "Top");
    topState.IsOrthogonal.ShouldBeTrue();
    topState.Regions.Select(static region => region.Name).ShouldBe(["a", "b"]);
    Region bRegion = topState.Regions[1];
    bRegion.State.ShouldBe(topState);
    State b1State = bRegion.Subvertices.OfType<State>().Single(static state => state.Name == "B1");
    b1State.ContainerRegion.ShouldBe(bRegion);
    bRegion.Subvertices.OfType<FinalState>().ShouldHaveSingleItem().Name.ShouldBe("B2");
    bRegion.Outgoing(b1State).ShouldHaveSingleItem().TargetVertex.Name.ShouldBe("B2");
    bRegion.Outgoing(bRegion.InitialPseudostate).ShouldHaveSingleItem().TargetVertex.ShouldBe(b1State);
    await Task.CompletedTask;
  }

  public static async Task Region_DeclaredTwice_Should_Throw()
  {
    Should.Throw<InvalidOperationException>
    (
      () => Machine.Named<RegState, RegCtx>("twice").State(RegState.Top, stateBuilder => stateBuilder
        .Region("a", regionBuilder => regionBuilder.Initial(RegState.A1).State(RegState.A1, static _ => { }))
        .Region("a", regionBuilder => regionBuilder.Initial(RegState.B1).State(RegState.B1, static _ => { })))
    ).Message.ShouldContain("region 'a' is declared twice");
    await Task.CompletedTask;
  }

  public static async Task Region_SecondInitial_Should_Throw()
  {
    Should.Throw<InvalidOperationException>
    (
      () => Machine.Named<RegState, RegCtx>("initials").State(RegState.Top, stateBuilder => stateBuilder
        .Region("a", regionBuilder => regionBuilder.Initial(RegState.A1).Initial(RegState.A2)))
    ).Message.ShouldContain("14.5.8.6 initial_vertex");
    await Task.CompletedTask;
  }

  public static async Task Region_WithoutInitial_Should_ThrowAtBuild()
  {
    StateMachineBuilder<RegState, RegCtx> stateMachineBuilder = Machine.Named<RegState, RegCtx>("no-initial")
      .Initial(RegState.Top)
      .State(RegState.Top, stateBuilder => stateBuilder
        .Region("a", regionBuilder => regionBuilder.Initial(RegState.A1).State(RegState.A1, static _ => { }))
        .Region("b", regionBuilder => regionBuilder.State(RegState.B1, static _ => { })));

    Should.Throw<InvalidOperationException>(() => stateMachineBuilder.Build()).Message.ShouldContain("region 'b' of 'Top' has no initial pseudostate");
    await Task.CompletedTask;
  }

  public static async Task Region_InitialInAnotherRegion_Should_ThrowAtBuild()
  {
    StateMachineBuilder<RegState, RegCtx> stateMachineBuilder = Machine.Named<RegState, RegCtx>("misplaced")
      .Initial(RegState.Top)
      .State(RegState.Top, stateBuilder => stateBuilder
        .Region("a", regionBuilder => regionBuilder.Initial(RegState.B1).State(RegState.A1, static _ => { }))
        .Region("b", regionBuilder => regionBuilder.Initial(RegState.B1).State(RegState.B1, static _ => { })));

    Should.Throw<InvalidOperationException>(() => stateMachineBuilder.Build()).Message.ShouldContain("not a direct substate");
    await Task.CompletedTask;
  }

  public static async Task NamedRegions_BesideImplicitSubstates_Should_ThrowAtBuild()
  {
    StateMachineBuilder<RegState, RegCtx> stateMachineBuilder = Orthogonal(static topStateBuilder => topStateBuilder.Initial(RegState.Sub).State(RegState.Sub, static _ => { }));

    Should.Throw<InvalidOperationException>(() => stateMachineBuilder.Build()).Message.ShouldContain("declares named regions and also substates");
    await Task.CompletedTask;
  }

  public static async Task NamedRegions_WithHistory_Should_ThrowAtBuild()
  {
    StateMachineBuilder<RegState, RegCtx> stateMachineBuilder = Orthogonal(static topStateBuilder => topStateBuilder.History(HistoryKind.Shallow));

    Should.Throw<InvalidOperationException>(() => stateMachineBuilder.Build()).Message.ShouldContain("history Pseudostate belongs to one Region");
    await Task.CompletedTask;
  }

  public static async Task Transition_IntoASiblingRegion_Should_ThrowAtBuild()
  {
    StateMachineBuilder<RegState, RegCtx> stateMachineBuilder = Machine.Named<RegState, RegCtx>("cross")
      .Initial(RegState.Top)
      .State(RegState.Top, stateBuilder => stateBuilder
        .Region("a", regionBuilder => regionBuilder.Initial(RegState.A1).State(RegState.A1, a1StateBuilder => a1StateBuilder.On<RegGo>().GoTo(RegState.B2).Done()))
        .Region("b", regionBuilder => regionBuilder.Initial(RegState.B1).State(RegState.B1, static _ => { }).State(RegState.B2, static _ => { })));

    InvalidOperationException errorInvalidOperationException = Should.Throw<InvalidOperationException>(() => stateMachineBuilder.Build());

    errorInvalidOperationException.Message.ShouldContain("another region of orthogonal state 'Top'");
    errorInvalidOperationException.Message.ShouldContain("SM011");
    await Task.CompletedTask;
  }

  public static async Task Transition_OutOfAndIntoTheOrthogonalState_Should_Build()
  {
    StateMachineBuilder<RegState, RegCtx> stateMachineBuilder = Machine.Named<RegState, RegCtx>("out-and-in")
      .Initial(RegState.Top)
      .State(RegState.Top, stateBuilder => stateBuilder
        .Region("a", regionBuilder => regionBuilder.Initial(RegState.A1).State(RegState.A1, a1StateBuilder => a1StateBuilder.On<RegGo>().GoTo(RegState.Out).Done()))
        .Region("b", regionBuilder => regionBuilder.Initial(RegState.B1).State(RegState.B1, b1StateBuilder => b1StateBuilder.On<RegGo>().GoTo(RegState.Top).Done())))
      .State(RegState.Out, stateBuilder => stateBuilder.On<RegGo>().GoTo(RegState.B1).Done());

    StateMachineDefinition stateMachineDefinition = stateMachineBuilder.Build();

    stateMachineDefinition.Regions[0].Subvertices.OfType<State>().Single(static state => state.Name == "Top").Regions.Count.ShouldBe(2);
    await Task.CompletedTask;
  }

  public static async Task StateId_InTwoRegions_Should_ThrowAtBuild()
  {
    StateMachineBuilder<RegState, RegCtx> stateMachineBuilder = Machine.Named<RegState, RegCtx>("dupe")
      .Initial(RegState.Top)
      .State(RegState.Top, stateBuilder => stateBuilder
        .Region("a", regionBuilder => regionBuilder.Initial(RegState.A1).State(RegState.A1, static _ => { }))
        .Region("b", regionBuilder => regionBuilder.Initial(RegState.A1).State(RegState.A1, static _ => { })));

    Should.Throw<InvalidOperationException>(() => stateMachineBuilder.Build()).Message.ShouldContain("'A1' is declared twice");
    await Task.CompletedTask;
  }
}
