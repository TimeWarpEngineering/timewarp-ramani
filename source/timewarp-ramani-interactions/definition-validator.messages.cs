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

  private readonly record struct OperandPlace(string FragmentName, string? Parent, InteractionOperator Operator);

  private readonly record struct Death(string LifelineName, int Order, string MessageName, string? Operand);

  private static void CheckDestruction(InteractionDefinition definition, List<ConformanceDiagnostic> diagnostics)
  {
    Dictionary<string, OperandPlace> places = OperandPlaces(definition);
    List<Death> deaths = [];
    foreach (MessageOccurrence occurrence in definition.Occurrences)
    {
      Message? message = FindMessage(definition, occurrence.MessageName);
      if (message is null || message.Sort != MessageSort.Delete || occurrence.Kind != OccurrenceKind.Receive)
      {
        continue;
      }

      deaths.Add(new Death(occurrence.LifelineName, occurrence.Order, message.Name, message.EnclosingOperand));
    }

    foreach (MessageOccurrence occurrence in definition.Occurrences)
    {
      string? operand = OperandOf(definition, occurrence);
      foreach (Death death in deaths)
      {
        if (death.LifelineName != occurrence.LifelineName || occurrence.Order <= death.Order)
        {
          continue;
        }

        if (ExclusiveAlt(places, operand, death.Operand))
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
        break;
      }
    }
  }

  private static void CheckCreates(InteractionDefinition definition, List<ConformanceDiagnostic> diagnostics)
  {
    Dictionary<string, OperandPlace> places = OperandPlaces(definition);
    foreach (Message message in definition.Messages)
    {
      if (message.Sort != MessageSort.Create || message.Receiver is null)
      {
        continue;
      }

      MessageOccurrence? first = null;
      foreach (MessageOccurrence occurrence in definition.Occurrences)
      {
        if (occurrence.LifelineName != message.Receiver)
        {
          continue;
        }

        if (ExclusiveAlt(places, OperandOf(definition, occurrence), message.EnclosingOperand))
        {
          continue;
        }

        first = occurrence;
        break;
      }

      if (first is not null && first.MessageName == message.Name && first.Kind == OccurrenceKind.Receive)
      {
        continue;
      }

      diagnostics.Add(Error("IN004", $"Create message '{message.Name}' is not the first event on lifeline '{message.Receiver}'."));
    }
  }

  private static Dictionary<string, OperandPlace> OperandPlaces(InteractionDefinition definition)
  {
    Dictionary<string, OperandPlace> places = new(StringComparer.Ordinal);
    foreach (CombinedFragment fragment in definition.Fragments)
    {
      foreach (InteractionOperand operand in fragment.Operands)
      {
        places[operand.Name] = new OperandPlace(fragment.Name, fragment.EnclosingOperand, fragment.Operator);
      }
    }

    return places;
  }

  private static string? OperandOf(InteractionDefinition definition, MessageOccurrence occurrence) =>
    FindMessage(definition, occurrence.MessageName)?.EnclosingOperand;

  private static bool ExclusiveAlt(Dictionary<string, OperandPlace> places, string? left, string? right)
  {
    if (left == right)
    {
      return false;
    }

    List<string?> leftChain = Chain(places, left);
    List<string?> rightChain = Chain(places, right);
    leftChain.Reverse();
    rightChain.Reverse();
    int index = 0;
    int shared = leftChain.Count < rightChain.Count ? leftChain.Count : rightChain.Count;
    while (index < shared && leftChain[index] == rightChain[index])
    {
      index++;
    }

    if (index >= leftChain.Count || index >= rightChain.Count)
    {
      return false;
    }

    string leftOperand = leftChain[index]!;
    string rightOperand = rightChain[index]!;
    if (!places.TryGetValue(leftOperand, out OperandPlace leftPlace) || !places.TryGetValue(rightOperand, out OperandPlace rightPlace))
    {
      return false;
    }

    return leftPlace.Operator == InteractionOperator.Alt && leftPlace.FragmentName == rightPlace.FragmentName;
  }

  private static List<string?> Chain(Dictionary<string, OperandPlace> places, string? operand)
  {
    List<string?> chain = [];
    string? current = operand;
    int steps = 0;
    while (current is not null && steps++ <= places.Count)
    {
      chain.Add(current);
      current = places.TryGetValue(current, out OperandPlace place) ? place.Parent : null;
    }

    chain.Add(null);
    return chain;
  }
}
