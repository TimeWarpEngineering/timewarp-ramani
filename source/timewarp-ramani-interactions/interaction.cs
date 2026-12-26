#region Purpose
// Entry point of the interaction DSL: `Interaction.Named(name)`.
#endregion
#region Design
// Developers use the DSL to specify who sends which messages, in what order, for each path
// through a scenario. For example, should the ledger call Record when an entry is unbalanced?
// A trace test can check that it replies Rejected without calling Record. Pele draws the
// sequence diagram from the same model so reviewers can see both posting paths.
//
// Ramani's examples and tests demonstrate this use. Until a product adopts the DSL,
// limit changes to removing unused code.
//
// The fluent chain is the only front end, the same decision the class-model DSL records on ClassModel.
// Build produces an InteractionDefinition for tests, validation, traces, and Pele rendering.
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
