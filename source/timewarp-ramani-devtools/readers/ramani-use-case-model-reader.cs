#region Purpose
// Draws each UseCaseModel.Named(...)...Build() chain in a file as a use case diagram.
#endregion

namespace TimeWarp.Ramani.DevTools;

public sealed class RamaniUseCaseModelReader : RamaniDiagramModelReader
{
  public RamaniUseCaseModelReader() : base(RamaniModelKind.UseCaseModel, RamaniDiagramKinds.UseCaseDiagramKind, "UseCaseModel.Named")
  {
  }
}
