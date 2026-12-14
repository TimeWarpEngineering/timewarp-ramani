#region Purpose
// An Interaction.Named(...)...Build() chain read from source, its definition, and its sequence diagram.
#endregion
#region Design
// The chain is replayed into the run-time InteractionBuilder (InteractionReplay), so Build runs the
// interaction DefinitionValidator. BoundTo(x) is followed to a ClassModel chain when x is one, or a member whose
// body is one; otherwise it is skipped with RMR001 and the interaction is read unbound.
//
// ToSequenceDb:
// The definition as a Pele SequenceDb, through RamaniSequenceDiagram.
#endregion

namespace TimeWarp.Ramani.Roslyn;

public sealed class InteractionReading : RamaniModelReading
{
  internal InteractionReading
  (
    string name,
    RamaniSourceSpan ramaniSourceSpan,
    IReadOnlyList<RamaniModelElement> elements,
    IReadOnlyList<RamaniReadDiagnostic> diagnostics,
    InteractionDefinition? interactionDefinition
  ) : base(RamaniModelKind.Interaction, name, ramaniSourceSpan, elements, diagnostics)
  {
    InteractionDefinition = interactionDefinition;
  }

  public InteractionDefinition? InteractionDefinition { get; }

  public override bool CanRender => InteractionDefinition is not null;

  public TimeWarp.Pele.Diagrams.Sequence.SequenceDb ToSequenceDb(SequenceDiagramOptions? sequenceDiagramOptions = null)
  {
    RequireModel();
    return RamaniSequenceDiagram.ToSequenceDb(InteractionDefinition!, sequenceDiagramOptions);
  }

  public RenderResult Render(SequenceDiagramOptions? sequenceDiagramOptions, RenderOptions? renderOptions = null)
  {
    RequireModel();
    return RamaniSequenceDiagram.Render(InteractionDefinition!, sequenceDiagramOptions, renderOptions);
  }

  private protected override RenderResult RenderModel(RenderOptions? renderOptions) =>
    RamaniSequenceDiagram.Render(InteractionDefinition!, sequenceDiagramOptions: null, renderOptions);
}
