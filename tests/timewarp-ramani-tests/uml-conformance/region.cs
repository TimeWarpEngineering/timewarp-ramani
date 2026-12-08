#region Purpose
// UML 2.5.1 conformance: Region (14.2.3.2, 14.5.8) and Namespace member distinguishability (7.8.10).
#endregion

#region Design
// Region_initial_vertex_Should_RejectASecondInitial:
// UML 2.5.1 14.5.8.6 Region constraint initial_vertex: a Region can have at most one initial Vertex.
//
// Region_default_activation_Should_RejectARegionWithoutInitial:
// UML 2.5.1 14.2.3.2 default activation: with no initial Pseudostate "no specific approach is
// defined ... One possible approach is to deem the model ill defined." Ramani takes that option.
//
// Namespace_members_distinguishable_Should_RejectADuplicateStateId:
// UML 2.5.1 7.8.10 Namespace constraint members_distinguishable (a Region is a Namespace,
// Figure 14.1): a state id is declared once, whether as a State or a FinalState.
#endregion

using RamaniExamples;

namespace RamaniUmlConformance;

[TestTag("Uml")]
public class Region_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Region_Given_>();

  public static async Task Region_initial_vertex_Should_RejectASecondInitial()
  {
    StateMachineBuilder<Power, Lamp> stateMachineBuilder = Machine.Named<Power, Lamp>("power").Initial(Power.Off);

    InvalidOperationException errorInvalidOperationException = Should.Throw<InvalidOperationException>(() => stateMachineBuilder.Initial(Power.On));

    errorInvalidOperationException.Message.ShouldContain("initial_vertex");
    await Task.CompletedTask;
  }

  public static async Task Region_default_activation_Should_RejectARegionWithoutInitial()
  {
    StateMachineBuilder<Power, Lamp> stateMachineBuilder = Machine.Named<Power, Lamp>("power")
      .State(Power.Off).Done();

    InvalidOperationException errorInvalidOperationException = Should.Throw<InvalidOperationException>(() => stateMachineBuilder.Build());

    errorInvalidOperationException.Message.ShouldContain("14.2.3.2");
    await Task.CompletedTask;
  }

  public static async Task Namespace_members_distinguishable_Should_RejectADuplicateStateId()
  {
    StateMachineBuilder<Power, Lamp> stateMachineBuilder = Machine.Named<Power, Lamp>("power")
      .Initial(Power.Off)
      .State(Power.Off).Done();

    Should.Throw<InvalidOperationException>(() => stateMachineBuilder.State(Power.Off).Done())
      .Message.ShouldContain("members_distinguishable");
    Should.Throw<InvalidOperationException>(() => stateMachineBuilder.Final(Power.Off))
      .Message.ShouldContain("members_distinguishable");
    await Task.CompletedTask;
  }
}
