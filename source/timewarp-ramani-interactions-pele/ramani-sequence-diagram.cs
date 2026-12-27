#region Purpose
// The public entry point: a built interaction in, a Pele sequence drawing out.
#endregion
#region Design
// Fill a Pele SequenceDb from the definition (see SequenceDiagramWriter) and call
// PeleRenderer.RenderSequence, which Pele 1.0.0-beta.3 added. The font is pinned to Arial, the family
// Pele's measurer describes, the same pin RamaniStateDiagram uses. The definition is mapped directly.
// Mermaid text is not an intermediate.
//
// FontFamily:
// The font family the diagram is drawn in. The widths match Pele's default text measurer.
//
// ToSequenceDb:
// Maps definition to a new Pele SequenceDb.
#endregion

namespace TimeWarp.Ramani.Interactions.Pele;

public static class RamaniSequenceDiagram
{
  public const string FontFamily = "Arial, Liberation Sans, sans-serif";

  public static SequenceDb ToSequenceDb(InteractionDefinition interactionDefinition, SequenceDiagramOptions? sequenceDiagramOptions = null)
  {
    ArgumentNullException.ThrowIfNull(interactionDefinition);
    sequenceDiagramOptions ??= new SequenceDiagramOptions();
    return new SequenceDiagramWriter(interactionDefinition).Write(sequenceDiagramOptions);
  }

  public static RenderResult Render
  (
    InteractionDefinition interactionDefinition,
    SequenceDiagramOptions? sequenceDiagramOptions = null,
    RenderOptions? renderOptions = null
  )
  {
    SequenceDb sequenceDb = ToSequenceDb(interactionDefinition, sequenceDiagramOptions);
    return PeleRenderer.RenderSequence(sequenceDb, PinFont(renderOptions));
  }

  internal static RenderOptions PinFont(RenderOptions? renderOptions)
  {
    if (renderOptions is null)
    {
      return new RenderOptions { FontFamily = FontFamily };
    }

    if (renderOptions.FontFamily is not null)
    {
      return renderOptions;
    }

    return renderOptions with { FontFamily = FontFamily };
  }
}
