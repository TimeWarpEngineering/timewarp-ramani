#region Purpose
// UML 2.5.1 conformance: Transition (14.2.3.8, 14.5.11).
#endregion

#region Design
// Transition_initial_transition_Should_HaveNoTriggerInTheTopRegion:
// UML 2.5.1 14.5.11.8 Transition constraint initial_transition: an initial Transition at the
// topmost level Region of a StateMachine has no Trigger.
//
// Transition_transition_vertices_Should_RejectAnUndeclaredTarget:
// UML 2.5.1 14.5.11.8 Transition constraint transition_vertices: source and target are contained
// in the same StateMachine as the Transition.
//
// Transition_kind_default_Should_BeExternal:
// UML 2.5.1 14.2.2 Figure 14.1: Transition kind: TransitionKind = external.
//
// Transition_single_target_Should_RejectMissingOrSecondTarget:
// UML 2.5.1 14.2.3.8: a Transition originates from a single source Vertex and terminates on a
// single target Vertex (Figure 14.1 target multiplicity 1).
//
// Transition_effect_multiplicity_Should_KeepOneEffectAndRejectASecond:
// UML 2.5.1 14.2.2 Figure 14.1: Transition effect 0..1. 14.2.3.8: "It may have an associated effect
// Behavior, which is executed when the Transition is traversed."
// Build() on a variable: a run-time-only definition, which the generator ignores (no SM022).
#endregion

using RamaniExamples;

namespace RamaniUmlConformance;

[TestTag("Uml")]
public class Transition_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Transition_Given_>();

  public static async Task Transition_initial_transition_Should_HaveNoTriggerInTheTopRegion()
  {
    Region region = PowerMachine.Definition().Regions[0];

    region.Transitions.Where(static t => t.Source is Pseudostate).ShouldAllBe(static t => t.Triggers.Count == 0);
    await Task.CompletedTask;
  }

  public static async Task Transition_transition_vertices_Should_RejectAnUndeclaredTarget()
  {
    StateMachineBuilder<Power, Lamp> toUndeclared = Machine.Named<Power, Lamp>("power")
      .Initial(Power.Off)
      .State(Power.Off).On<Toggle>().GoTo(Power.On).Done().Done();
    StateMachineBuilder<Power, Lamp> initialToUndeclared = Machine.Named<Power, Lamp>("power")
      .Initial(Power.On)
      .State(Power.Off).Done();

    Should.Throw<InvalidOperationException>(() => toUndeclared.Build()).Message.ShouldContain("transition_vertices");
    Should.Throw<InvalidOperationException>(() => initialToUndeclared.Build()).Message.ShouldContain("transition_vertices");
    await Task.CompletedTask;
  }

  public static async Task Transition_kind_default_Should_BeExternal()
  {
    Region region = PowerMachine.Definition().Regions[0];

    region.Transitions.ShouldAllBe(static t => t.Kind == TransitionKind.External);
    await Task.CompletedTask;
  }

  public static async Task Transition_single_target_Should_RejectMissingOrSecondTarget()
  {
    StateBuilder<Power, Lamp> state = Machine.Named<Power, Lamp>("power").State(Power.Off);

    Should.Throw<InvalidOperationException>(() => state.On<Toggle>().Done());
    Should.Throw<InvalidOperationException>(() => state.On<Toggle>().GoTo(Power.On).GoTo(Power.Off));
    await Task.CompletedTask;
  }

  public static async Task Transition_effect_multiplicity_Should_KeepOneEffectAndRejectASecond()
  {
    List<string> seen = [];
    StateMachineBuilder<Power, Lamp> builder = Machine.Named<Power, Lamp>("power")
      .Initial(Power.Off)
      .State(Power.Off).On<Toggle>().GoTo(Power.On).Effect((_, toggle) => seen.Add(toggle.GetType().Name)).Done().Done()
      .State(Power.On).Done();
    StateMachineDefinition definition = builder.Build();
    Transition offToOn = definition.Regions[0].Transitions.Single(static t => t.Triggers.Count == 1);

    offToOn.Effect.ShouldBeOfType<Action<Lamp, Toggle>>()(new Lamp(), new Toggle());
    seen.ShouldBe(["Toggle"]);
    definition.Regions[0].Transitions.Single(static t => t.Triggers.Count == 0).Effect.ShouldBeNull();

    TransitionBuilder<Power, Lamp, Toggle> transition = Machine.Named<Power, Lamp>("power").State(Power.Off).On<Toggle>().Effect(static (_, _) => { });
    Should.Throw<InvalidOperationException>(() => transition.Effect(static (_, _) => { })).Message.ShouldContain("effect 0..1");
    await Task.CompletedTask;
  }
}
