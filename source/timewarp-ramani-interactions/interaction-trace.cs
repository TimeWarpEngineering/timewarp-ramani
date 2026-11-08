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
#endregion

namespace TimeWarp.Ramani.Interactions;

/// <summary>
/// Plays an <see cref="InteractionDefinition"/> against a <see cref="TraceScenario"/>.
/// </summary>
public static class InteractionTrace
{
  private enum StepKind
  {
    Message,
    Fragment,
    Use,
  }

  private readonly record struct Step(int Order, StepKind Kind, int Index);

  private readonly record struct Played(List<string> Messages, bool Broke);

  /// <summary>
  /// Plays <paramref name="definition"/> and returns the message names on the chosen path.
  /// </summary>
  /// <param name="definition">The built interaction.</param>
  /// <param name="scenario">Guard values and loop counts.</param>
  /// <returns>The message names, in occurrence order along the path.</returns>
  /// <exception cref="ArgumentNullException">Thrown when either argument is null.</exception>
  /// <exception cref="InvalidOperationException">Thrown when a guard or a loop count is missing or out of bounds.</exception>
  public static IReadOnlyList<string> Play(InteractionDefinition definition, TraceScenario scenario)
  {
    ArgumentNullException.ThrowIfNull(definition);
    ArgumentNullException.ThrowIfNull(scenario);
    Dictionary<string, InteractionDefinition> catalog = new(StringComparer.Ordinal)
    {
      [definition.Name] = definition,
    };
    foreach (InteractionDefinition collaborator in definition.Collaborators)
    {
      catalog[collaborator.Name] = collaborator;
    }

    HashSet<string> stack = new(StringComparer.Ordinal);
    return PlayScope(definition, enclosing: null, scenario, catalog, stack).Messages;
  }

  private static Played PlayScope
  (
    InteractionDefinition definition,
    string? enclosing,
    TraceScenario scenario,
    Dictionary<string, InteractionDefinition> catalog,
    HashSet<string> stack
  )
  {
    List<Step> steps = [];
    for (int index = 0; index < definition.Messages.Count; index++)
    {
      Message message = definition.Messages[index];
      if (message.EnclosingOperand == enclosing)
      {
        steps.Add(new Step(message.Order, StepKind.Message, index));
      }
    }

    for (int index = 0; index < definition.Fragments.Count; index++)
    {
      CombinedFragment fragment = definition.Fragments[index];
      if (fragment.EnclosingOperand == enclosing)
      {
        steps.Add(new Step(fragment.Order, StepKind.Fragment, index));
      }
    }

    for (int index = 0; index < definition.Uses.Count; index++)
    {
      InteractionUse use = definition.Uses[index];
      if (use.EnclosingOperand == enclosing)
      {
        steps.Add(new Step(use.Order, StepKind.Use, index));
      }
    }

    steps.Sort(static (left, right) => left.Order.CompareTo(right.Order));
    List<string> trace = [];
    foreach (Step step in steps)
    {
      switch (step.Kind)
      {
        case StepKind.Message:
          trace.Add(definition.Messages[step.Index].Name);
          break;
        case StepKind.Fragment:
          Played played = PlayFragment(definition, definition.Fragments[step.Index], scenario, catalog, stack);
          trace.AddRange(played.Messages);
          if (played.Broke)
          {
            return new Played(trace, true);
          }

          break;
        case StepKind.Use:
          trace.AddRange(PlayUse(definition.Uses[step.Index], scenario, catalog, stack));
          break;
      }
    }

    return new Played(trace, false);
  }

  private static Played PlayFragment
  (
    InteractionDefinition definition,
    CombinedFragment fragment,
    TraceScenario scenario,
    Dictionary<string, InteractionDefinition> catalog,
    HashSet<string> stack
  )
  {
    switch (fragment.Operator)
    {
      case InteractionOperator.Alt:
        return PlayAlt(definition, fragment, scenario, catalog, stack);
      case InteractionOperator.Opt:
      case InteractionOperator.Break:
        return PlayOptional(definition, fragment, scenario, catalog, stack);
      case InteractionOperator.Loop:
        return new Played(PlayLoop(definition, fragment, scenario, catalog, stack), false);
      default:
        return new Played(PlayAll(definition, fragment, scenario, catalog, stack), false);
    }
  }

  private static Played PlayAlt
  (
    InteractionDefinition definition,
    CombinedFragment fragment,
    TraceScenario scenario,
    Dictionary<string, InteractionDefinition> catalog,
    HashSet<string> stack
  )
  {
    InteractionOperand? chosen = null;
    InteractionOperand? fallback = null;
    foreach (InteractionOperand operand in fragment.Operands)
    {
      if (string.Equals(operand.Guard, "else", StringComparison.Ordinal))
      {
        fallback = operand;
        continue;
      }

      if (scenario.Taken(operand.Name, operand.Guard))
      {
        chosen = operand;
        break;
      }
    }

    chosen ??= fallback;
    if (chosen is null)
    {
      return new Played([], false);
    }

    Played played = PlayScope(definition, chosen.Name, scenario, catalog, stack);
    return new Played(played.Messages, false);
  }

  private static Played PlayOptional
  (
    InteractionDefinition definition,
    CombinedFragment fragment,
    TraceScenario scenario,
    Dictionary<string, InteractionDefinition> catalog,
    HashSet<string> stack
  )
  {
    if (fragment.Operands.Count == 0 || !scenario.Taken(fragment.Operands[0].Name, fragment.Operands[0].Guard))
    {
      return new Played([], false);
    }

    Played played = PlayScope(definition, fragment.Operands[0].Name, scenario, catalog, stack);
    bool broke = fragment.Operator == InteractionOperator.Break;
    return new Played(played.Messages, broke);
  }

  private static List<string> PlayLoop
  (
    InteractionDefinition definition,
    CombinedFragment fragment,
    TraceScenario scenario,
    Dictionary<string, InteractionDefinition> catalog,
    HashSet<string> stack
  )
  {
    int minimum = fragment.Minimum ?? 0;
    int count = scenario.Count(fragment.Name, minimum);
    if (count < minimum || (fragment.Maximum is int maximum && count > maximum))
    {
      string upper = fragment.Maximum is null ? "*" : fragment.Maximum.Value.ToString();
      throw new InvalidOperationException($"Loop '{fragment.Name}' repeats {count} times, outside {minimum}..{upper}.");
    }

    List<string> messages = [];
    for (int iteration = 0; iteration < count; iteration++)
    {
      messages.AddRange(PlayAll(definition, fragment, scenario, catalog, stack));
    }

    return messages;
  }

  private static List<string> PlayAll
  (
    InteractionDefinition definition,
    CombinedFragment fragment,
    TraceScenario scenario,
    Dictionary<string, InteractionDefinition> catalog,
    HashSet<string> stack
  )
  {
    List<string> messages = [];
    foreach (InteractionOperand operand in fragment.Operands)
    {
      messages.AddRange(PlayScope(definition, operand.Name, scenario, catalog, stack).Messages);
    }

    return messages;
  }

  private static List<string> PlayUse
  (
    InteractionUse use,
    TraceScenario scenario,
    Dictionary<string, InteractionDefinition> catalog,
    HashSet<string> stack
  )
  {
    if (!catalog.TryGetValue(use.RefersTo, out InteractionDefinition? target))
    {
      throw new InvalidOperationException($"InteractionUse '{use.Name}' names '{use.RefersTo}', which is not in the catalog.");
    }

    if (!stack.Add(target.Name))
    {
      throw new InvalidOperationException($"InteractionUse '{use.Name}' repeats '{target.Name}'.");
    }

    try
    {
      return PlayScope(target, enclosing: null, scenario, catalog, stack).Messages;
    }
    finally
    {
      stack.Remove(target.Name);
    }
  }
}
