#region Purpose
// Entry point of the use case DSL: `UseCaseModel.Named(name)`.
#endregion
#region Design
// The fluent chain is the only front end, the same decision ClassModel and Interaction record.
// Build produces a UseCaseModelDefinition for tests, validation, traces, and Mermaid export.
// There is no source generator in this package: a use case model is a model, not a record shape.
//
// Named:
// Starts a use case model with the given name.
#endregion

namespace TimeWarp.Ramani.UseCases;

public static class UseCaseModel
{
  public static UseCaseModelBuilder Named(string name)
  {
    ArgumentException.ThrowIfNullOrEmpty(name);
    return new UseCaseModelBuilder(name);
  }
}
