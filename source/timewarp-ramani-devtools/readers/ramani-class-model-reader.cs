#region Purpose
// Draws each ClassModel.Named(...)...Build() chain in a file as a class diagram.
#endregion

namespace TimeWarp.Ramani.DevTools;

public sealed class RamaniClassModelReader : RamaniDiagramModelReader
{
  public RamaniClassModelReader() : base(RamaniModelKind.ClassModel, RamaniDiagramKinds.ClassModelDiagramKind, "ClassModel.Named")
  {
  }
}
