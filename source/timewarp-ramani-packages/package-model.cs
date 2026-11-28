#region Purpose
// Entry point of the package DSL: `PackageModel.Named(name)`.
#endregion
#region Design
// The fluent chain is the only front end. Build produces a PackageModelDefinition for validation
// and for PackageConformance. There is no source generator and no diagram export in this package.
#endregion

namespace TimeWarp.Ramani.Packages;

/// <summary>
/// Starts a fluent UML package model.
/// </summary>
public static class PackageModel
{
  /// <summary>
  /// Starts a package model with the given name.
  /// </summary>
  /// <param name="name">The model name.</param>
  /// <returns>The top-level builder.</returns>
  /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is null or empty.</exception>
  public static PackageModelBuilder Named(string name)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    return new PackageModelBuilder(name);
  }
}
