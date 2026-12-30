#region Purpose
// A compilation keeps fragment order. Only the individual views of a unified model are drawable.
#endregion

#region Design
// Each projection supplies the names to look up in the declaration map, including enumerations added
// by class projection. A state diagram uses the linked fragment's own state locations. The sequence
// and state writers take one definition each. UnifiedReplay diagnoses ambiguous selections.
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
  public IReadOnlyList<RamaniSourceSpan> ContributionSpans { get; init; } = [];
  public IReadOnlyList<Package> Packages => ModelDefinition?.Packages ?? [];
  public IReadOnlyList<ModelLink> Links => ModelDefinition?.Links ?? [];
  public bool HasErrors => Diagnostics.Any(ramaniReadDiagnostic => ramaniReadDiagnostic.RamaniReadSeverity == RamaniReadSeverity.Error);
}

public sealed class ModelViewReading : RamaniModelReading
{
  private readonly Func<RenderOptions?, RenderResult>? Draw;

  internal ModelViewReading(string name, ViewKind viewKind, RamaniSourceSpan ramaniSourceSpan, IReadOnlyList<RamaniReadDiagnostic> diagnostics,
    ModelView? modelView, StateMachineReading? stateMachineReading,
    IReadOnlyDictionary<(ElementKind Kind, string Name), RamaniSourceSpan> spans)
    : base(RamaniModelKind.Model, name, ramaniSourceSpan, ElementsFor(modelView, stateMachineReading, spans), diagnostics)
  {
    ViewKind = viewKind;
    ModelView = modelView;
    LinkedMachineRamaniSourceSpan = stateMachineReading?.RamaniSourceSpan;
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
  public RamaniSourceSpan? LinkedMachineRamaniSourceSpan { get; }
  public override bool CanRender => Draw is not null;
  private protected override RenderResult RenderModel(RenderOptions? renderOptions) => Draw!(renderOptions);

  private static IReadOnlyList<RamaniModelElement> ElementsFor(ModelView? modelView, StateMachineReading? stateMachineReading,
    IReadOnlyDictionary<(ElementKind Kind, string Name), RamaniSourceSpan> spans)
  {
    RamaniModelElement Element(ElementKind elementKind, string name) => new(elementKind.ToString(), name, spans[(elementKind, name)]);

    return modelView switch
    {
      { ClassModelDefinition: { } classModelDefinition } =>
      [
        .. classModelDefinition.Classes.Select(modelClass => Element(ElementKind.Class, modelClass.Name)),
        .. classModelDefinition.Enumerations.Select(modelEnumeration => Element(ElementKind.Enumeration, modelEnumeration.Name))
      ],
      { PackageModelDefinition: { } packageModelDefinition } => [.. packageModelDefinition.Packages.Select(package => Element(ElementKind.Package, package.Name))],
      { UseCaseModelDefinition: { } useCaseModelDefinition } =>
      [
        .. useCaseModelDefinition.Actors.Select(actor => Element(ElementKind.Actor, actor.Name)),
        .. useCaseModelDefinition.Subjects.Select(subject => Element(ElementKind.Subject, subject.Name)),
        .. useCaseModelDefinition.UseCases.Select(useCase => Element(ElementKind.UseCase, useCase.Name))
      ],
      { ViewKind: ViewKind.Interaction } => [.. modelView.Interactions.Select(interactionDefinition => Element(ElementKind.Interaction, interactionDefinition.Name))],
      _ => stateMachineReading?.Elements ?? []
    };
  }
}
