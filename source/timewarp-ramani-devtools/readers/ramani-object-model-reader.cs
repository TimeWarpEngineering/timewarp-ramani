#region Purpose
// Draws each ObjectModel.Of(...)...Build() chain in a file as an object diagram.
#endregion

namespace TimeWarp.Ramani.DevTools;

public sealed class RamaniObjectModelReader : RamaniDiagramModelReader
{
  public RamaniObjectModelReader() : base(RamaniModelKind.ObjectModel, RamaniDiagramKinds.ObjectModelDiagramKind, "ObjectModel.Of")
  {
  }
}
