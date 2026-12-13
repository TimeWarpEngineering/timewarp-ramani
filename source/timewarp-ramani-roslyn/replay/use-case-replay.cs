#region Purpose
// Reads a UseCaseModel.Named(...)...Build() chain by replaying it into UseCaseModelBuilder.
#endregion
#region Design
// Dispatch maps each UseCaseModelBuilder and UseCaseBuilder call to the builder method of the same name; the
// two Extend overloads are told apart by the third parameter's type. Build runs the use case
// DefinitionValidator, so UC001 to UC008 come from the run-time rules.
#endregion

namespace TimeWarp.Ramani.Roslyn;

internal static class UseCaseReplay
{
  public static UseCaseModelReading Read(ChainContext chainContext, IReadOnlyList<RamaniModelElement> elements)
  {
    (UseCaseModelDefinition? useCaseModelDefinition, string name, List<RamaniReadDiagnostic> diagnostics) = ChainReplayer.ReadModel<UseCaseModelBuilder, UseCaseModelDefinition>
    (
      chainContext,
      static name => UseCaseModel.Named(name),
      Dispatch,
      static useCaseModelBuilder => useCaseModelBuilder.Build(),
      useCaseModelDefinition => useCaseModelDefinition.Diagnostics.Select
      (
        conformanceDiagnostic => ReaderDiagnostics.FromConformance(conformanceDiagnostic.Id, conformanceDiagnostic.ConformanceSeverity == TimeWarp.Ramani.UseCases.ConformanceSeverity.Error, conformanceDiagnostic.Message, chainContext.RamaniSourceSpan)
      )
    );
    return new UseCaseModelReading(name, chainContext.RamaniSourceSpan, elements, diagnostics, useCaseModelDefinition);
  }

  private static object? Dispatch(ChainReplayer chainReplayer, object receiver, ReplayCall replayCall) => receiver switch
  {
    UseCaseModelBuilder useCaseModelBuilder => replayCall.Name switch
    {
      "Actor" => useCaseModelBuilder.Actor(chainReplayer.String(replayCall, 0), chainReplayer.OptionalString(replayCall, 1)),
      "Subject" => useCaseModelBuilder.Subject(chainReplayer.String(replayCall, 0), chainReplayer.OptionalString(replayCall, 1), chainReplayer.OptionalString(replayCall, 2)),
      "UseCase" => useCaseModelBuilder.UseCase(chainReplayer.String(replayCall, 0), chainReplayer.OptionalString(replayCall, 1)),
      "Associate" => useCaseModelBuilder.Associate(chainReplayer.String(replayCall, 0), chainReplayer.String(replayCall, 1)),
      "Include" => useCaseModelBuilder.Include(chainReplayer.String(replayCall, 0), chainReplayer.String(replayCall, 1)),
      "Extend" when chainReplayer.HasParameterOfType(replayCall, 2, SpecialType.System_String) =>
        useCaseModelBuilder.Extend(chainReplayer.String(replayCall, 0), chainReplayer.String(replayCall, 1), chainReplayer.String(replayCall, 2), chainReplayer.OptionalString(replayCall, 3)),
      "Extend" => useCaseModelBuilder.Extend(chainReplayer.String(replayCall, 0), chainReplayer.String(replayCall, 1), chainReplayer.Strings(replayCall, 2), chainReplayer.OptionalString(replayCall, 3)),
      "Generalize" => useCaseModelBuilder.Generalize(chainReplayer.String(replayCall, 0), chainReplayer.String(replayCall, 1)),
      _ => null,
    },
    UseCaseBuilder useCaseBuilder => replayCall.Name switch
    {
      "In" => useCaseBuilder.In(chainReplayer.String(replayCall, 0)),
      "ExtensionPoint" => useCaseBuilder.ExtensionPoint(chainReplayer.String(replayCall, 0), chainReplayer.OptionalString(replayCall, 1)),
      "Done" => useCaseBuilder.Done(),
      _ => null,
    },
    _ => null,
  };
}
