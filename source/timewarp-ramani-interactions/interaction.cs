#region Purpose
// Entry point of the interaction DSL: `Interaction.Named(name)`.
#endregion
#region Design
// The fluent chain is the only front end, the same decision the class-model DSL records on ClassModel.
// Build produces an InteractionDefinition for tests, validation, traces, and Mermaid export.
// There is no source generator in this package: an interaction is a model, not a record shape.
//
// Named:
// Starts an interaction with the given name.
#endregion

namespace TimeWarp.Ramani.Interactions;

public static class Interaction
{
  public static InteractionBuilder Named(string name)
  {
    InteractionBuilder.RequireIdentifier(name, "interaction");
    return new InteractionBuilder(name, collaborator: false);
  }
}
