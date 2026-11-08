#region Purpose
// IN001 to IN004: message ends, replies, destruction, and creation.
#endregion

namespace TimeWarp.Ramani.Interactions;

public static partial class DefinitionValidator
{
  private static void CheckEndpoints(InteractionDefinition definition, List<ConformanceDiagnostic> diagnostics)
  {
    HashSet<string> lifelines = new(StringComparer.Ordinal);
    foreach (Lifeline lifeline in definition.Lifelines)
    {
      lifelines.Add(lifeline.Name);
    }

    foreach (Message message in definition.Messages)
    {
      if (message.Kind == MessageKind.Lost)
      {
        RequireEnd(diagnostics, lifelines, message.Sender, message.Name, "sender");
        continue;
      }

      if (message.Kind == MessageKind.Found)
      {
        RequireEnd(diagnostics, lifelines, message.Receiver, message.Name, "receiver");
        continue;
      }

      RequireEnd(diagnostics, lifelines, message.Sender, message.Name, "sender");
      RequireEnd(diagnostics, lifelines, message.Receiver, message.Name, "receiver");
    }

    foreach (StateInvariant invariant in definition.Invariants)
    {
      if (!lifelines.Contains(invariant.LifelineName))
      {
        diagnostics.Add(Error("IN001", $"State invariant '{invariant.Name}' names lifeline '{invariant.LifelineName}', which is not in '{definition.Name}'."));
      }
    }

    foreach (InteractionUse use in definition.Uses)
    {
      foreach (string lifeline in use.Lifelines)
      {
        if (!lifelines.Contains(lifeline))
        {
          diagnostics.Add(Error("IN001", $"InteractionUse '{use.Name}' names lifeline '{lifeline}', which is not in '{definition.Name}'."));
        }
      }
    }
  }

  private static void RequireEnd
  (
    List<ConformanceDiagnostic> diagnostics,
    HashSet<string> lifelines,
    string? end,
    string messageName,
    string role
  )
  {
    if (end is null || !lifelines.Contains(end))
    {
      string shown = end ?? "(none)";
      diagnostics.Add(Error("IN001", $"The {role} '{shown}' of message '{messageName}' is not a lifeline of this interaction."));
    }
  }

  private static void CheckReplies(InteractionDefinition definition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach (Message reply in definition.Messages)
    {
      if (reply.Sort != MessageSort.Reply)
      {
        continue;
      }

      Message? call = FindMessage(definition, reply.ReplyTo);
      bool paired = call is not null
        && call.Sort == MessageSort.SynchronousCall
        && call.Order < reply.Order
        && reply.Sender is not null
        && reply.Receiver is not null
        && call.Sender == reply.Receiver
        && call.Receiver == reply.Sender;
      if (paired)
      {
        continue;
      }

      string target = reply.ReplyTo ?? "(none)";
      diagnostics.Add
      (
        Error
        (
          "IN002",
          $"Reply '{reply.Name}' does not pair with an earlier synchronous call on the same lifelines (replyTo '{target}')."
        )
      );
    }
  }

  private static void CheckDestruction(InteractionDefinition definition, List<ConformanceDiagnostic> diagnostics)
  {
    Dictionary<string, (int Order, string MessageName)> deaths = new(StringComparer.Ordinal);
    foreach (MessageOccurrence occurrence in definition.Occurrences)
    {
      Message? message = FindMessage(definition, occurrence.MessageName);
      if (message is null || message.Sort != MessageSort.Delete || occurrence.Kind != OccurrenceKind.Receive)
      {
        continue;
      }

      deaths.TryAdd(occurrence.LifelineName, (occurrence.Order, message.Name));
    }

    foreach (MessageOccurrence occurrence in definition.Occurrences)
    {
      if (!deaths.TryGetValue(occurrence.LifelineName, out (int Order, string MessageName) death))
      {
        continue;
      }

      if (occurrence.Order <= death.Order)
      {
        continue;
      }

      diagnostics.Add
      (
        Error
        (
          "IN003",
          $"Lifeline '{occurrence.LifelineName}' is destroyed by '{death.MessageName}' and later takes part in '{occurrence.MessageName}'."
        )
      );
    }
  }

  private static void CheckCreates(InteractionDefinition definition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach (Message message in definition.Messages)
    {
      if (message.Sort != MessageSort.Create || message.Receiver is null)
      {
        continue;
      }

      MessageOccurrence? first = null;
      foreach (MessageOccurrence occurrence in definition.Occurrences)
      {
        if (occurrence.LifelineName == message.Receiver)
        {
          first = occurrence;
          break;
        }
      }

      if (first is not null && first.MessageName == message.Name && first.Kind == OccurrenceKind.Receive)
      {
        continue;
      }

      diagnostics.Add(Error("IN004", $"Create message '{message.Name}' is not the first event on lifeline '{message.Receiver}'."));
    }
  }
}
