#region Purpose
// UML conformance rules for a built interaction.
#endregion
#region Design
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
#endregion

namespace TimeWarp.Ramani.Interactions;

/// <summary>
/// Checks an <see cref="InteractionDefinition"/> against the interaction rules.
/// </summary>
public static partial class DefinitionValidator
{
  /// <summary>
  /// Checks <paramref name="definition"/>. Errors reject the interaction.
  /// </summary>
  /// <param name="definition">The built interaction.</param>
  /// <param name="catalog">The interaction and its collaborators, keyed by name. Null uses <paramref name="definition"/> alone.</param>
  /// <returns>The findings, in rule order.</returns>
  /// <exception cref="ArgumentNullException">Thrown when <paramref name="definition"/> is null.</exception>
  public static IReadOnlyList<ConformanceDiagnostic> Validate
  (
    InteractionDefinition definition,
    IReadOnlyDictionary<string, InteractionDefinition>? catalog = null
  )
  {
    ArgumentNullException.ThrowIfNull(definition);
    if (catalog is null)
    {
      catalog = new Dictionary<string, InteractionDefinition>(StringComparer.Ordinal)
      {
        [definition.Name] = definition,
      };
    }

    List<ConformanceDiagnostic> diagnostics = [];
    CheckEndpoints(definition, diagnostics);
    CheckReplies(definition, diagnostics);
    CheckDestruction(definition, diagnostics);
    CheckCreates(definition, diagnostics);
    CheckOperands(definition, diagnostics);
    CheckGuards(definition, diagnostics);
    CheckLoops(definition, diagnostics);
    CheckUses(definition, catalog, diagnostics);
    CheckLifelineTypes(definition, diagnostics);
    return diagnostics;
  }

  internal static ConformanceDiagnostic Error(string id, string text) =>
    new(id, ConformanceSeverity.Error, id + ": " + text);

  private static Message? FindMessage(InteractionDefinition definition, string? name)
  {
    if (name is null)
    {
      return null;
    }

    foreach (Message message in definition.Messages)
    {
      if (message.Name == name)
      {
        return message;
      }
    }

    return null;
  }
}
