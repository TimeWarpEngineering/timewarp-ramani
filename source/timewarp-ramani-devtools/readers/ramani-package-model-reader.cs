#region Purpose
// Draws each PackageModel.Named(...)...Build() chain in a file as a declared package diagram.
#endregion

namespace TimeWarp.Ramani.DevTools;

public sealed class RamaniPackageModelReader : RamaniDiagramModelReader
{
  public RamaniPackageModelReader() : base(RamaniModelKind.PackageModel, RamaniDiagramKinds.DeclaredPackageDiagramKind, "PackageModel.Named")
  {
  }
}
