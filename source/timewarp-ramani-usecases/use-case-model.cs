#region Purpose
// Entry point of the use case DSL: `UseCaseModel.Named(name)`.
#endregion
#region Design
// The fluent chain is the only front end, the same decision ClassModel and Interaction record.
// Build produces a UseCaseModelDefinition for tests, validation, traces, and Mermaid export.
// There is no source generator in this package: a use case model is a model, not a record shape.
#endregion

namespace TimeWarp.Ramani.UseCases;

/// <summary>
/// Starts a fluent UML use case model.
/// </summary>
public static class UseCaseModel
{
  /// <summary>
  /// Starts a use case model with the given name.
  /// </summary>
  /// <param name="name">The model name.</param>
  /// <returns>The top-level builder.</returns>
  /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is null or empty.</exception>
  public static UseCaseModelBuilder Named(string name)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    return new UseCaseModelBuilder(name);
  }
}
