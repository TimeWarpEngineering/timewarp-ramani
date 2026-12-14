#region Purpose
// A UseCaseModel.Named(...)...Build() chain read from source, its definition, and its use case diagram.
#endregion
#region Design
// The chain is replayed into the run-time UseCaseModelBuilder (UseCaseReplay), so Build runs the use case
// DefinitionValidator: an error (UC001 to UC008) is a diagnostic and leaves UseCaseModelDefinition null, a warning is
// kept with the definition.
//
// ToUseCaseModel:
// The definition as Pele's use case model, through RamaniUseCaseDiagram.
#endregion

namespace TimeWarp.Ramani.Roslyn;

public sealed class UseCaseModelReading : RamaniModelReading
{
  internal UseCaseModelReading
  (
    string name,
    RamaniSourceSpan ramaniSourceSpan,
    IReadOnlyList<RamaniModelElement> elements,
    IReadOnlyList<RamaniReadDiagnostic> diagnostics,
    UseCaseModelDefinition? useCaseModelDefinition
  ) : base(RamaniModelKind.UseCaseModel, name, ramaniSourceSpan, elements, diagnostics)
  {
    UseCaseModelDefinition = useCaseModelDefinition;
  }

  public UseCaseModelDefinition? UseCaseModelDefinition { get; }

  public override bool CanRender => UseCaseModelDefinition is not null;

  public TimeWarp.Pele.Diagrams.UseCase.UseCaseModel ToUseCaseModel(UseCaseDiagramOptions? useCaseDiagramOptions = null)
  {
    RequireModel();
    return RamaniUseCaseDiagram.ToUseCaseModel(UseCaseModelDefinition!, useCaseDiagramOptions);
  }

  public RenderResult Render(UseCaseDiagramOptions? useCaseDiagramOptions, RenderOptions? renderOptions = null)
  {
    RequireModel();
    return RamaniUseCaseDiagram.Render(UseCaseModelDefinition!, useCaseDiagramOptions, renderOptions);
  }

  private protected override RenderResult RenderModel(RenderOptions? renderOptions) =>
    RamaniUseCaseDiagram.Render(UseCaseModelDefinition!, useCaseDiagramOptions: null, renderOptions);
}
