#region Purpose
// Plays one witness trace of an interaction for a scenario of guard values.
#endregion
#region Design
// A trace is the ordered message names of one path. Alt takes the first operand whose scenario
// value is true, or the else operand when none is. Opt includes its operand when the value is true.
// Break does too, and then the rest of that operand is skipped. Alt and opt consume the break, so
// a message after the alt or opt still plays. A break at the top level stops the rest of the
// interaction. Loop repeats its body the scenario count, or the minimum when the scenario omits it,
// and a break inside the body does not cancel later iterations. Par concatenates its operands: one
// legal interleaving, not every interleaving. An InteractionUse inlines the referred interaction.
// The diagram keeps that use as a frame; the trace is the flattened occurrence sequence.
//
// InteractionTrace:
// Plays an InteractionDefinition against a TraceScenario.
//
// Play:
// Plays definition and returns the message names on the chosen path.
#endregion

namespace TimeWarp.Ramani.Interactions;

public static class InteractionTrace
{
  private enum StepKind
  {
    Message,
    Fragment,
    Use,
  }

  private readonly record struct Step(int Order, StepKind StepKind, int Index);

  private readonly record struct Played(List<string> Messages, bool Broke);

  public static IReadOnlyList<string> Play(InteractionDefinition interactionDefinition, TraceScenario traceScenario)
  {
    ArgumentNullException.ThrowIfNull(interactionDefinition);
    ArgumentNullException.ThrowIfNull(traceScenario);
    Dictionary<string, InteractionDefinition> catalog = new(StringComparer.Ordinal)
    {
      [interactionDefinition.Name] = interactionDefinition,
    };
    foreach (InteractionDefinition collaboratorInteractionDefinition in interactionDefinition.Collaborators)
    {
      catalog[collaboratorInteractionDefinition.Name] = collaboratorInteractionDefinition;
    }

    traceScenario.ValidateNames(catalog.Values);
    HashSet<string> stack = new(StringComparer.Ordinal);
    return PlayScope(interactionDefinition, enclosing: null, traceScenario, catalog, stack).Messages;
  }

  private static Played PlayScope
  (
    InteractionDefinition interactionDefinition,
    string? enclosing,
    TraceScenario traceScenario,
    Dictionary<string, InteractionDefinition> catalog,
    HashSet<string> stack
  )
  {
    List<Step> steps = [];
    for (int index = 0; index < interactionDefinition.Messages.Count; index++)
    {
      Message message = interactionDefinition.Messages[index];
      if (message.EnclosingOperand == enclosing)
      {
        steps.Add(new Step(message.Order, StepKind.Message, index));
      }
    }

    for (int index = 0; index < interactionDefinition.Fragments.Count; index++)
    {
      CombinedFragment combinedFragment = interactionDefinition.Fragments[index];
      if (combinedFragment.EnclosingOperand == enclosing)
      {
        steps.Add(new Step(combinedFragment.Order, StepKind.Fragment, index));
      }
    }

    for (int index = 0; index < interactionDefinition.Uses.Count; index++)
    {
      InteractionUse interactionUse = interactionDefinition.Uses[index];
      if (interactionUse.EnclosingOperand == enclosing)
      {
        steps.Add(new Step(interactionUse.Order, StepKind.Use, index));
      }
    }

    steps.Sort(static (leftStep, rightStep) => leftStep.Order.CompareTo(rightStep.Order));
    List<string> trace = [];
    foreach (Step step in steps)
    {
      switch (step.StepKind)
      {
        case StepKind.Message:
          trace.Add(interactionDefinition.Messages[step.Index].Name);
          break;
        case StepKind.Fragment:
          Played played = PlayFragment(interactionDefinition, interactionDefinition.Fragments[step.Index], traceScenario, catalog, stack);
          trace.AddRange(played.Messages);
          if (played.Broke)
          {
            return new Played(trace, true);
          }

          break;
        case StepKind.Use:
          trace.AddRange(PlayUse(interactionDefinition.Uses[step.Index], traceScenario, catalog, stack));
          break;
      }
    }

    return new Played(trace, false);
  }

  private static Played PlayFragment
  (
    InteractionDefinition interactionDefinition,
    CombinedFragment combinedFragment,
    TraceScenario traceScenario,
    Dictionary<string, InteractionDefinition> catalog,
    HashSet<string> stack
  )
  {
    switch (combinedFragment.InteractionOperator)
    {
      case InteractionOperator.Alt:
        return PlayAlt(interactionDefinition, combinedFragment, traceScenario, catalog, stack);
      case InteractionOperator.Opt:
      case InteractionOperator.Break:
        return PlayOptional(interactionDefinition, combinedFragment, traceScenario, catalog, stack);
      case InteractionOperator.Loop:
        return new Played(PlayLoop(interactionDefinition, combinedFragment, traceScenario, catalog, stack), false);
      default:
        return new Played(PlayAll(interactionDefinition, combinedFragment, traceScenario, catalog, stack), false);
    }
  }

  private static Played PlayAlt
  (
    InteractionDefinition interactionDefinition,
    CombinedFragment combinedFragment,
    TraceScenario traceScenario,
    Dictionary<string, InteractionDefinition> catalog,
    HashSet<string> stack
  )
  {
    InteractionOperand? chosenInteractionOperand = null;
    InteractionOperand? fallbackInteractionOperand = null;
    foreach (InteractionOperand interactionOperand in combinedFragment.Operands)
    {
      if (string.Equals(interactionOperand.Guard, "else", StringComparison.Ordinal))
      {
        fallbackInteractionOperand = interactionOperand;
        continue;
      }

      if (traceScenario.Taken(interactionOperand.Name, interactionOperand.Guard))
      {
        chosenInteractionOperand = interactionOperand;
        break;
      }
    }

    chosenInteractionOperand ??= fallbackInteractionOperand;
    if (chosenInteractionOperand is null)
    {
      return new Played([], false);
    }

    Played played = PlayScope(interactionDefinition, chosenInteractionOperand.Name, traceScenario, catalog, stack);
    return new Played(played.Messages, false);
  }

  private static Played PlayOptional
  (
    InteractionDefinition interactionDefinition,
    CombinedFragment combinedFragment,
    TraceScenario traceScenario,
    Dictionary<string, InteractionDefinition> catalog,
    HashSet<string> stack
  )
  {
    if (combinedFragment.Operands.Count == 0 || !traceScenario.Taken(combinedFragment.Operands[0].Name, combinedFragment.Operands[0].Guard))
    {
      return new Played([], false);
    }

    Played played = PlayScope(interactionDefinition, combinedFragment.Operands[0].Name, traceScenario, catalog, stack);
    bool broke = combinedFragment.InteractionOperator == InteractionOperator.Break;
    return new Played(played.Messages, broke);
  }

  private static List<string> PlayLoop
  (
    InteractionDefinition interactionDefinition,
    CombinedFragment combinedFragment,
    TraceScenario traceScenario,
    Dictionary<string, InteractionDefinition> catalog,
    HashSet<string> stack
  )
  {
    int minimum = combinedFragment.Minimum ?? 0;
    int count = traceScenario.Count(combinedFragment.Name, minimum);
    if (count < minimum || (combinedFragment.Maximum is int maximum && count > maximum))
    {
      string upper = combinedFragment.Maximum is null ? "*" : combinedFragment.Maximum.Value.ToString();
      throw new InvalidOperationException($"Loop '{combinedFragment.Name}' repeats {count} times, outside {minimum}..{upper}.");
    }

    List<string> messages = [];
    for (int iteration = 0; iteration < count; iteration++)
    {
      messages.AddRange(PlayAll(interactionDefinition, combinedFragment, traceScenario, catalog, stack));
    }

    return messages;
  }

  private static List<string> PlayAll
  (
    InteractionDefinition interactionDefinition,
    CombinedFragment combinedFragment,
    TraceScenario traceScenario,
    Dictionary<string, InteractionDefinition> catalog,
    HashSet<string> stack
  )
  {
    List<string> messages = [];
    foreach (InteractionOperand interactionOperand in combinedFragment.Operands)
    {
      messages.AddRange(PlayScope(interactionDefinition, interactionOperand.Name, traceScenario, catalog, stack).Messages);
    }

    return messages;
  }

  private static List<string> PlayUse
  (
    InteractionUse interactionUse,
    TraceScenario traceScenario,
    Dictionary<string, InteractionDefinition> catalog,
    HashSet<string> stack
  )
  {
    if (!catalog.TryGetValue(interactionUse.RefersTo, out InteractionDefinition? targetInteractionDefinition))
    {
      throw new InvalidOperationException($"InteractionUse '{interactionUse.Name}' names '{interactionUse.RefersTo}', which is not in the catalog.");
    }

    if (!stack.Add(targetInteractionDefinition.Name))
    {
      throw new InvalidOperationException($"InteractionUse '{interactionUse.Name}' repeats '{targetInteractionDefinition.Name}'.");
    }

    try
    {
      return PlayScope(targetInteractionDefinition, enclosing: null, traceScenario, catalog, stack).Messages;
    }
    finally
    {
      stack.Remove(targetInteractionDefinition.Name);
    }
  }
}
