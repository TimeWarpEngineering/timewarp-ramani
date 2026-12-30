#region Purpose
// A compilation keeps fragment order. Only the individual views of a unified model are drawable.
#endregion

namespace TimeWarp.Ramani.Roslyn;

public enum MachineLinkResolution { Partial, Required }

public sealed record UnifiedCompilationReading(IReadOnlyList<RamaniModelReading> Fragments, IReadOnlyList<UnifiedModelReading> Models);

public sealed record UnifiedModelElement(ElementKind ElementKind, string Name, string? Owner, RamaniSourceSpan RamaniSourceSpan);

public sealed record UnifiedModelReading
(
  string Name,
  RamaniSourceSpan RamaniSourceSpan,
  ModelDefinition? ModelDefinition,
  IReadOnlyList<UnifiedModelElement> Elements,
  IReadOnlyList<RamaniReadDiagnostic> Diagnostics,
  IReadOnlyList<ModelViewReading> Views
)
{
  public IReadOnlyList<Package> Packages => ModelDefinition?.Packages ?? [];
  public IReadOnlyList<ModelLink> Links => ModelDefinition?.Links ?? [];
  public bool HasErrors => Diagnostics.Any(ramaniReadDiagnostic => ramaniReadDiagnostic.RamaniReadSeverity == RamaniReadSeverity.Error);
}

public sealed class ModelViewReading : RamaniModelReading
{
  private readonly Func<RenderOptions?, RenderResult>? Draw;

  internal ModelViewReading(string name, ViewKind viewKind, RamaniSourceSpan ramaniSourceSpan, IReadOnlyList<RamaniReadDiagnostic> diagnostics,
    ModelView? modelView, StateMachineReading? stateMachineReading)
    : base(RamaniModelKind.Model, name, ramaniSourceSpan, ElementsFor(modelView, stateMachineReading), diagnostics)
  {
    ViewKind = viewKind;
    ModelView = modelView;
    Draw = modelView switch
    {
      { ClassModelDefinition: { } classModelDefinition } when classModelDefinition.Classes.Count + classModelDefinition.Enumerations.Count > 0 =>
        renderOptions => RamaniClassDiagram.Render(classModelDefinition, null, renderOptions),
      { PackageModelDefinition.Packages.Count: > 0 } => renderOptions => RamaniPackageDiagram.Render(modelView.PackageModelDefinition, null, renderOptions),
      { UseCaseModelDefinition: { } useCaseModelDefinition } when useCaseModelDefinition.UseCases.Count + useCaseModelDefinition.Subjects.Count + useCaseModelDefinition.Actors.Count > 0 =>
        renderOptions => RamaniUseCaseDiagram.Render(useCaseModelDefinition, null, renderOptions),
      { Interactions: [var interactionDefinition] } => renderOptions => RamaniSequenceDiagram.Render(interactionDefinition, null, renderOptions),
      { Machines.Count: 1 } when stateMachineReading is { CanRender: true } => renderOptions => stateMachineReading.Render(renderOptions),
      _ => null
    };
  }

  public ViewKind ViewKind { get; }
  public ModelView? ModelView { get; }
  public override bool CanRender => Draw is not null;
  private protected override RenderResult RenderModel(RenderOptions? renderOptions) => Draw!(renderOptions);

  private static IReadOnlyList<RamaniModelElement> ElementsFor(ModelView? modelView, StateMachineReading? stateMachineReading) =>
    modelView?.ViewKind == ViewKind.StateMachine && stateMachineReading is not null ? stateMachineReading.Elements : [];
}
