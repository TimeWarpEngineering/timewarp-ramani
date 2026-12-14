#region Purpose
// Draws each Interaction.Named(...)...Build() chain in a file as a sequence diagram.
#endregion

namespace TimeWarp.Ramani.DevTools;

public sealed class RamaniInteractionReader : RamaniDiagramModelReader
{
  public RamaniInteractionReader() : base(RamaniModelKind.Interaction, RamaniDiagramKinds.InteractionDiagramKind, "Interaction.Named")
  {
  }
}
