#region Purpose
// Entry point of the interaction DSL: `Interaction.Named(name)`.
#endregion
#region Design
// The fluent chain is the only front end, the same decision the class-model DSL records on ClassModel.
// Build produces an InteractionDefinition for tests, validation, traces, and Mermaid export.
// There is no source generator in this package: an interaction is a model, not a record shape.
#endregion

namespace TimeWarp.Ramani.Interactions;

/// <summary>
/// Starts a fluent UML interaction (sequence diagram).
/// </summary>
public static class Interaction
{
  /// <summary>
  /// Starts an interaction with the given name.
  /// </summary>
  /// <param name="name">The interaction name.</param>
  /// <returns>The top-level builder.</returns>
  /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is empty or not an identifier.</exception>
  public static InteractionBuilder Named(string name)
  {
    InteractionBuilder.RequireIdentifier(name, "interaction");
    return new InteractionBuilder(name, collaborator: false);
  }
}
