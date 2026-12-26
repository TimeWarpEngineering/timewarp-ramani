#region Purpose
// IN001 to IN004: message ends, replies, destruction, and creation.
#endregion

namespace TimeWarp.Ramani.Interactions;

public static partial class DefinitionValidator
{
  private static void CheckEndpoints(InteractionDefinition interactionDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    HashSet<string> lifelines = new(StringComparer.Ordinal);
    foreach (Lifeline lifeline in interactionDefinition.Lifelines)
    {
      lifelines.Add(lifeline.Name);
    }

    foreach (Message message in interactionDefinition.Messages)
    {
      if (message.MessageKind == MessageKind.Lost)
      {
        RequireEnd(diagnostics, lifelines, message.Sender, message.Name, "sender");
        continue;
      }

      if (message.MessageKind == MessageKind.Found)
      {
        RequireEnd(diagnostics, lifelines, message.Receiver, message.Name, "receiver");
        continue;
      }

      RequireEnd(diagnostics, lifelines, message.Sender, message.Name, "sender");
      RequireEnd(diagnostics, lifelines, message.Receiver, message.Name, "receiver");
    }

    foreach (Gate gate in interactionDefinition.Gates)
    {
      if (lifelines.Contains(gate.Name))
      {
        diagnostics.Add(Error("IN001", $"Gate '{gate.Name}' has the same name as a lifeline."));
      }

      if (gate.MessageName is not null && !interactionDefinition.Messages.Any(message => message.Name == gate.MessageName))
      {
        diagnostics.Add(Error("IN001", $"Gate '{gate.Name}' names unknown message '{gate.MessageName}'."));
      }
    }

    foreach (StateInvariant stateInvariant in interactionDefinition.Invariants)
    {
      if (!lifelines.Contains(stateInvariant.LifelineName))
      {
        diagnostics.Add(Error("IN001", $"State invariant '{stateInvariant.Name}' names lifeline '{stateInvariant.LifelineName}', which is not in '{interactionDefinition.Name}'."));
      }
    }

    foreach (InteractionUse interactionUse in interactionDefinition.Uses)
    {
      foreach (string lifeline in interactionUse.Lifelines)
      {
        if (!lifelines.Contains(lifeline))
        {
          diagnostics.Add(Error("IN001", $"InteractionUse '{interactionUse.Name}' names lifeline '{lifeline}', which is not in '{interactionDefinition.Name}'."));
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

  private static void CheckReplies(InteractionDefinition interactionDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach (Message replyMessage in interactionDefinition.Messages)
    {
      if (replyMessage.MessageSort != MessageSort.Reply)
      {
        continue;
      }

      Message? callMessage = FindMessage(interactionDefinition, replyMessage.ReplyTo);
      bool paired = callMessage is not null
        && callMessage.MessageSort == MessageSort.SynchronousCall
        && callMessage.Order < replyMessage.Order
        && replyMessage.Sender is not null
        && replyMessage.Receiver is not null
        && callMessage.Sender == replyMessage.Receiver
        && callMessage.Receiver == replyMessage.Sender;
      if (paired)
      {
        continue;
      }

      string target = replyMessage.ReplyTo ?? "(none)";
      diagnostics.Add
      (
        Error
        (
          "IN002",
          $"Reply '{replyMessage.Name}' does not pair with an earlier synchronous call on the same lifelines (replyTo '{target}')."
        )
      );
    }
  }

  private readonly record struct OperandPlace(string FragmentName, string? Parent, InteractionOperator InteractionOperator);

  private readonly record struct Death(string LifelineName, int Order, string MessageName, string? Operand);

  private static void CheckDestruction(InteractionDefinition interactionDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    Dictionary<string, OperandPlace> places = OperandPlaces(interactionDefinition);
    List<Death> deaths = [];
    foreach (MessageOccurrence messageOccurrence in interactionDefinition.Occurrences)
    {
      Message? message = FindMessage(interactionDefinition, messageOccurrence.MessageName);
      if (message is null || message.MessageSort != MessageSort.Delete || messageOccurrence.OccurrenceKind != OccurrenceKind.Receive)
      {
        continue;
      }

      deaths.Add(new Death(messageOccurrence.LifelineName, messageOccurrence.Order, message.Name, message.EnclosingOperand));
    }

    foreach (MessageOccurrence messageOccurrence in interactionDefinition.Occurrences)
    {
      string? operand = OperandOf(interactionDefinition, messageOccurrence);
      foreach (Death death in deaths)
      {
        if (death.LifelineName != messageOccurrence.LifelineName || messageOccurrence.Order <= death.Order)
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
            $"Lifeline '{messageOccurrence.LifelineName}' is destroyed by '{death.MessageName}' and later takes part in '{messageOccurrence.MessageName}'."
          )
        );
        break;
      }
    }
  }

  private static void CheckCreates(InteractionDefinition interactionDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    Dictionary<string, OperandPlace> places = OperandPlaces(interactionDefinition);
    foreach (Message message in interactionDefinition.Messages)
    {
      if (message.MessageSort != MessageSort.Create || message.Receiver is null)
      {
        continue;
      }

      MessageOccurrence? firstMessageOccurrence = null;
      foreach (MessageOccurrence messageOccurrence in interactionDefinition.Occurrences)
      {
        if (messageOccurrence.LifelineName != message.Receiver)
        {
          continue;
        }

        if (ExclusiveAlt(places, OperandOf(interactionDefinition, messageOccurrence), message.EnclosingOperand))
        {
          continue;
        }

        firstMessageOccurrence = messageOccurrence;
        break;
      }

      if (firstMessageOccurrence is not null && firstMessageOccurrence.MessageName == message.Name && firstMessageOccurrence.OccurrenceKind == OccurrenceKind.Receive)
      {
        continue;
      }

      diagnostics.Add(Error("IN004", $"Create message '{message.Name}' is not the first event on lifeline '{message.Receiver}'."));
    }
  }

  private static Dictionary<string, OperandPlace> OperandPlaces(InteractionDefinition interactionDefinition)
  {
    Dictionary<string, OperandPlace> places = new(StringComparer.Ordinal);
    foreach (CombinedFragment combinedFragment in interactionDefinition.Fragments)
    {
      foreach (InteractionOperand interactionOperand in combinedFragment.Operands)
      {
        places[interactionOperand.Name] = new OperandPlace(combinedFragment.Name, combinedFragment.EnclosingOperand, combinedFragment.InteractionOperator);
      }
    }

    return places;
  }

  private static string? OperandOf(InteractionDefinition interactionDefinition, MessageOccurrence messageOccurrence) =>
    FindMessage(interactionDefinition, messageOccurrence.MessageName)?.EnclosingOperand;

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
    if (!places.TryGetValue(leftOperand, out OperandPlace leftOperandPlace) || !places.TryGetValue(rightOperand, out OperandPlace rightOperandPlace))
    {
      return false;
    }

    return leftOperandPlace.InteractionOperator == InteractionOperator.Alt && leftOperandPlace.FragmentName == rightOperandPlace.FragmentName;
  }

  private static List<string?> Chain(Dictionary<string, OperandPlace> places, string? operand)
  {
    List<string?> chain = [];
    string? current = operand;
    int steps = 0;
    while (current is not null && steps++ <= places.Count)
    {
      chain.Add(current);
      current = places.TryGetValue(current, out OperandPlace operandPlace) ? operandPlace.Parent : null;
    }

    chain.Add(null);
    return chain;
  }
}
