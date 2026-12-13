#region Purpose
// A ClassModel.Named(...)...Build() chain read from source, its definition, and its class diagram.
#endregion
#region Design
// The model is read by the class-model generator's own interpreter and resolver (the source the
// TimeWarp.Ramani.Classes.Generators.Sources package ships), so the diagnostics are the CM ones the build
// reports. ClassModelDefinition is that model replayed into the run-time ClassModelBuilder (ClassModelConversion), so a
// host can use the ordinary ClassModelDefinition API; it is null when the model has an error.
// ToClassDb draws the definition with RamaniClassDiagram and then adds what the replay cannot carry, because a
// stereotype is a type in the target assembly: the applied stereotypes of classes, enumerations and attributes
// as annotations, and the pre and post condition lines.
//
// ToClassDb:
// The model as a Pele ClassDb.
#endregion

namespace TimeWarp.Ramani.Roslyn;

public sealed class ClassModelReading : RamaniModelReading
{
  internal ClassModelReading
  (
    string name,
    RamaniSourceSpan ramaniSourceSpan,
    IReadOnlyList<RamaniModelElement> elements,
    IReadOnlyList<RamaniReadDiagnostic> diagnostics,
    TimeWarp.Ramani.Classes.Generators.ClassModelModel? classModelModel,
    ClassModelDefinition? classModelDefinition
  ) : base(RamaniModelKind.ClassModel, name, ramaniSourceSpan, elements, diagnostics)
  {
    ClassModelModel = classModelModel;
    ClassModelDefinition = classModelDefinition;
  }

  public ClassModelDefinition? ClassModelDefinition { get; }

  public override bool CanRender => ClassModelDefinition is not null;

  internal TimeWarp.Ramani.Classes.Generators.ClassModelModel? ClassModelModel { get; }

  public ClassDb ToClassDb(ClassDiagramOptions? classDiagramOptions = null)
  {
    RequireModel();
    return ClassModelConversion.ToClassDb(ClassModelDefinition!, ClassModelModel!, classDiagramOptions);
  }

  public RenderResult Render(ClassDiagramOptions? classDiagramOptions, RenderOptions? renderOptions = null) =>
    PeleRenderer.RenderClass(ToClassDb(classDiagramOptions), PeleText.PinFont(renderOptions));

  private protected override RenderResult RenderModel(RenderOptions? renderOptions) =>
    PeleRenderer.RenderClass(ToClassDb(), PeleText.PinFont(renderOptions));
}
