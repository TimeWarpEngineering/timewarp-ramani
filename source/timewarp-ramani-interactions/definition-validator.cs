#region Purpose
// UML conformance rules for a built interaction.
#endregion
#region Design
// IN001: gate names are distinct from lifelines and any named gate message must exist.
// IN001: a message end, a note, or an interaction-use lifeline names a lifeline of this interaction.
// A lost message has only a sender. A found message has only a receiver.
// IN002: a reply names an earlier synchronous call and reverses that call's lifelines.
// IN003: a lifeline has no event after the receive of a delete message.
// IN004: the receive of a create message is the first event on the created lifeline.
// Events in different operands of the same alt are mutually exclusive, so IN003 and IN004
// do not compare them. An event outside that alt still orders against both operands.
// IN005: operands that share a message must be nested, one inside the other.
// IN006: every alt, opt, and break operand has a guard. The text "else" is a guard.
// IN007: a loop minimum is zero or more, and a maximum is absent or at least the minimum.
// IN008: an InteractionUse names an interaction in the catalog, and the use graph has no cycle.
// IN009: a typed lifeline names a class on the bound class model.
// The catalog is the interaction plus the collaborators declared with Also.
//
// Validate:
// Checks definition. Errors reject the interaction.
#endregion

namespace TimeWarp.Ramani.Interactions;

public static partial class DefinitionValidator
{
  public static IReadOnlyList<ConformanceDiagnostic> Validate
  (
    InteractionDefinition interactionDefinition,
    IReadOnlyDictionary<string, InteractionDefinition>? catalog = null
  )
  {
    ArgumentNullException.ThrowIfNull(interactionDefinition);
    if (catalog is null)
    {
      catalog = new Dictionary<string, InteractionDefinition>(StringComparer.Ordinal)
      {
        [interactionDefinition.Name] = interactionDefinition,
      };
    }

    List<ConformanceDiagnostic> diagnostics = [];
    CheckEndpoints(interactionDefinition, diagnostics);
    CheckReplies(interactionDefinition, diagnostics);
    CheckDestruction(interactionDefinition, diagnostics);
    CheckCreates(interactionDefinition, diagnostics);
    CheckOperands(interactionDefinition, diagnostics);
    CheckGuards(interactionDefinition, diagnostics);
    CheckLoops(interactionDefinition, diagnostics);
    CheckUses(interactionDefinition, catalog, diagnostics);
    CheckLifelineTypes(interactionDefinition, diagnostics);
    return diagnostics;
  }

  internal static ConformanceDiagnostic Error(string id, string text) =>
    new(id, ConformanceSeverity.Error, id + ": " + text);

  private static Message? FindMessage(InteractionDefinition interactionDefinition, string? name)
  {
    if (name is null)
    {
      return null;
    }

    foreach (Message message in interactionDefinition.Messages)
    {
      if (message.Name == name)
      {
        return message;
      }
    }

    return null;
  }
}
