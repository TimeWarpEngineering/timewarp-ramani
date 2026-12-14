#region Purpose
// Reads an Interaction.Named(...)...Build() chain by replaying it into InteractionBuilder.
#endregion
#region Design
// Dispatch maps each InteractionBuilder, FragmentBuilder and OperandBuilder call to the builder method of the
// same name; overloads are told apart by parameter count. Fragment lambdas (Alt, Par, Critical, Operand, Opt,
// Break, Loop, Also) replay on the builder the method passes in. An InteractionOperator argument arrives as its
// underlying value and is cast back.
// BoundTo(x) takes a ClassModelDefinition, which only exists at run time. ClassModelArgument follows x to a
// ClassModel chain (x itself, or the body of the member x names) and the reader binds the interaction to that
// model replayed into ClassModelBuilder. When x cannot be followed, BoundTo is skipped with RMR001 and the
// interaction is read unbound, so the class-name checks that need the model are not run.
// Build runs the interaction DefinitionValidator.
#endregion

namespace TimeWarp.Ramani.Roslyn;

internal static class InteractionReplay
{
  public static InteractionReading Read(ChainContext chainContext, IReadOnlyList<RamaniModelElement> elements)
  {
    (InteractionDefinition? interactionDefinition, string name, List<RamaniReadDiagnostic> diagnostics) = ChainReplayer.ReadModel<InteractionBuilder, InteractionDefinition>
    (
      chainContext,
      static name => Interaction.Named(name),
      (chainReplayer, receiver, replayCall) => Dispatch(chainContext, chainReplayer, receiver, replayCall),
      static interactionBuilder => interactionBuilder.Build(),
      interactionDefinition => interactionDefinition.Diagnostics.Select
      (
        conformanceDiagnostic => ReaderDiagnostics.FromConformance(conformanceDiagnostic.Id, conformanceDiagnostic.ConformanceSeverity == TimeWarp.Ramani.Interactions.ConformanceSeverity.Error, conformanceDiagnostic.Message, chainContext.RamaniSourceSpan)
      )
    );
    return new InteractionReading(name, chainContext.RamaniSourceSpan, elements, diagnostics, interactionDefinition);
  }

  private static object? Dispatch(ChainContext chainContext, ChainReplayer chainReplayer, object receiver, ReplayCall replayCall) => receiver switch
  {
    InteractionBuilder interactionBuilder => DispatchInteraction(chainContext, chainReplayer, interactionBuilder, replayCall),
    FragmentBuilder fragmentBuilder => replayCall.Name switch
    {
      "Operand" => fragmentBuilder.Operand(chainReplayer.String(replayCall, 0), chainReplayer.OptionalString(replayCall, 1), chainReplayer.Configure<OperandBuilder>(replayCall, 2)),
      "Else" => fragmentBuilder.Else(chainReplayer.String(replayCall, 0), chainReplayer.Configure<OperandBuilder>(replayCall, 1)),
      _ => null,
    },
    OperandBuilder operandBuilder => replayCall.Name switch
    {
      "Call" => operandBuilder.Call(chainReplayer.String(replayCall, 0), chainReplayer.String(replayCall, 1), chainReplayer.String(replayCall, 2)),
      "Signal" => operandBuilder.Signal(chainReplayer.String(replayCall, 0), chainReplayer.String(replayCall, 1), chainReplayer.String(replayCall, 2)),
      "Reply" => operandBuilder.Reply(chainReplayer.String(replayCall, 0), chainReplayer.String(replayCall, 1), chainReplayer.String(replayCall, 2), chainReplayer.String(replayCall, 3)),
      "Create" => operandBuilder.Create(chainReplayer.String(replayCall, 0), chainReplayer.String(replayCall, 1), chainReplayer.String(replayCall, 2)),
      "Delete" => operandBuilder.Delete(chainReplayer.String(replayCall, 0), chainReplayer.String(replayCall, 1), chainReplayer.String(replayCall, 2)),
      "Lost" => operandBuilder.Lost(chainReplayer.String(replayCall, 0), chainReplayer.String(replayCall, 1)),
      "Found" => operandBuilder.Found(chainReplayer.String(replayCall, 0), chainReplayer.String(replayCall, 1)),
      "Note" => operandBuilder.Note(chainReplayer.String(replayCall, 0), chainReplayer.String(replayCall, 1), chainReplayer.String(replayCall, 2)),
      "Use" => operandBuilder.Use(chainReplayer.String(replayCall, 0), chainReplayer.String(replayCall, 1), chainReplayer.Strings(replayCall, 2)),
      "Alt" => operandBuilder.Alt(chainReplayer.String(replayCall, 0), chainReplayer.Configure<FragmentBuilder>(replayCall, 1)),
      "Par" => operandBuilder.Par(chainReplayer.String(replayCall, 0), chainReplayer.Configure<FragmentBuilder>(replayCall, 1)),
      "Critical" => operandBuilder.Critical(chainReplayer.String(replayCall, 0), chainReplayer.Configure<FragmentBuilder>(replayCall, 1)),
      "Opt" => operandBuilder.Opt(chainReplayer.String(replayCall, 0), chainReplayer.OptionalString(replayCall, 1), chainReplayer.Configure<OperandBuilder>(replayCall, 2)),
      "Break" => operandBuilder.Break(chainReplayer.String(replayCall, 0), chainReplayer.OptionalString(replayCall, 1), chainReplayer.Configure<OperandBuilder>(replayCall, 2)),
      "Loop" => operandBuilder.Loop
      (
        chainReplayer.String(replayCall, 0),
        chainReplayer.Int(replayCall, 1),
        chainReplayer.OptionalInt(replayCall, 2),
        chainReplayer.OptionalString(replayCall, 3),
        chainReplayer.Configure<OperandBuilder>(replayCall, 4)
      ),
      "Fragment" => operandBuilder.Fragment(Operator(chainReplayer, replayCall), chainReplayer.String(replayCall, 1), chainReplayer.Configure<FragmentBuilder>(replayCall, 2)),
      _ => null,
    },
    _ => null,
  };

  private static object? DispatchInteraction(ChainContext chainContext, ChainReplayer chainReplayer, InteractionBuilder interactionBuilder, ReplayCall replayCall) => replayCall.Name switch
  {
    "BoundTo" => interactionBuilder.BoundTo(ClassModelArgument.Definition(chainReplayer.Argument(replayCall, 0), chainContext)),
    "Lifeline" when replayCall.ParameterCount == 1 => interactionBuilder.Lifeline(chainReplayer.String(replayCall, 0)),
    "Lifeline" => interactionBuilder.Lifeline(chainReplayer.String(replayCall, 0), chainReplayer.OptionalString(replayCall, 1), chainReplayer.Bool(replayCall, 2)),
    "Actor" => interactionBuilder.Actor(chainReplayer.String(replayCall, 0), chainReplayer.OptionalString(replayCall, 1)),
    "Participant" => interactionBuilder.Participant(chainReplayer.String(replayCall, 0), chainReplayer.OptionalString(replayCall, 1)),
    "Note" => interactionBuilder.Note(chainReplayer.String(replayCall, 0), chainReplayer.String(replayCall, 1), chainReplayer.String(replayCall, 2)),
    "Gate" => interactionBuilder.Gate(chainReplayer.String(replayCall, 0), chainReplayer.OptionalString(replayCall, 1)),
    "Use" => interactionBuilder.Use(chainReplayer.String(replayCall, 0), chainReplayer.String(replayCall, 1), chainReplayer.Strings(replayCall, 2)),
    "Also" => interactionBuilder.Also(chainReplayer.String(replayCall, 0), chainReplayer.Configure<InteractionBuilder>(replayCall, 1)),
    "Alt" => interactionBuilder.Alt(chainReplayer.String(replayCall, 0), chainReplayer.Configure<FragmentBuilder>(replayCall, 1)),
    "Par" => interactionBuilder.Par(chainReplayer.String(replayCall, 0), chainReplayer.Configure<FragmentBuilder>(replayCall, 1)),
    "Critical" => interactionBuilder.Critical(chainReplayer.String(replayCall, 0), chainReplayer.Configure<FragmentBuilder>(replayCall, 1)),
    "Opt" => interactionBuilder.Opt(chainReplayer.String(replayCall, 0), chainReplayer.OptionalString(replayCall, 1), chainReplayer.Configure<OperandBuilder>(replayCall, 2)),
    "Break" => interactionBuilder.Break(chainReplayer.String(replayCall, 0), chainReplayer.OptionalString(replayCall, 1), chainReplayer.Configure<OperandBuilder>(replayCall, 2)),
    "Loop" => interactionBuilder.Loop
    (
      chainReplayer.String(replayCall, 0),
      chainReplayer.Int(replayCall, 1),
      chainReplayer.OptionalInt(replayCall, 2),
      chainReplayer.OptionalString(replayCall, 3),
      chainReplayer.Configure<OperandBuilder>(replayCall, 4)
    ),
    "Fragment" => interactionBuilder.Fragment(Operator(chainReplayer, replayCall), chainReplayer.String(replayCall, 1), chainReplayer.Configure<FragmentBuilder>(replayCall, 2)),
    "Call" => interactionBuilder.Call(chainReplayer.String(replayCall, 0), chainReplayer.String(replayCall, 1), chainReplayer.String(replayCall, 2)),
    "Signal" => interactionBuilder.Signal(chainReplayer.String(replayCall, 0), chainReplayer.String(replayCall, 1), chainReplayer.String(replayCall, 2)),
    "Reply" => interactionBuilder.Reply(chainReplayer.String(replayCall, 0), chainReplayer.String(replayCall, 1), chainReplayer.String(replayCall, 2), chainReplayer.String(replayCall, 3)),
    "Create" => interactionBuilder.Create(chainReplayer.String(replayCall, 0), chainReplayer.String(replayCall, 1), chainReplayer.String(replayCall, 2)),
    "Delete" => interactionBuilder.Delete(chainReplayer.String(replayCall, 0), chainReplayer.String(replayCall, 1), chainReplayer.String(replayCall, 2)),
    "Lost" => interactionBuilder.Lost(chainReplayer.String(replayCall, 0), chainReplayer.String(replayCall, 1)),
    "Found" => interactionBuilder.Found(chainReplayer.String(replayCall, 0), chainReplayer.String(replayCall, 1)),
    _ => null,
  };

  private static TimeWarp.Ramani.Interactions.Uml.InteractionOperator Operator(ChainReplayer chainReplayer, ReplayCall replayCall) =>
    (TimeWarp.Ramani.Interactions.Uml.InteractionOperator)chainReplayer.Int(replayCall, 0);
}
