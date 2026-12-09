#region Purpose
// Entry point of the package DSL: `PackageModel.Named(name)`.
#endregion
#region Design
// The fluent chain is the only front end. Build produces a PackageModelDefinition for validation
// and for PackageConformance. There is no source generator and no diagram export in this package.
//
// Named:
// Starts a package model with the given name.
#endregion

namespace TimeWarp.Ramani.Packages;

public static class PackageModel
{
  public static PackageModelBuilder Named(string name)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    return new PackageModelBuilder(name);
  }
}
