#region Purpose
// IN005 to IN009: operands, guards, loops, interaction uses, and typed lifelines.
#endregion

using TimeWarp.Ramani.Classes;
using TimeWarp.Ramani.Classes.Uml;

namespace TimeWarp.Ramani.Interactions;

public static partial class DefinitionValidator
{
  private static void CheckOperands(InteractionDefinition interactionDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    Dictionary<string, string?> parents = new(StringComparer.Ordinal);
    Dictionary<string, List<string>> covered = new(StringComparer.Ordinal);
    foreach (CombinedFragment combinedFragment in interactionDefinition.Fragments)
    {
      foreach (InteractionOperand interactionOperand in combinedFragment.Operands)
      {
        parents[interactionOperand.Name] = combinedFragment.EnclosingOperand;
        foreach (string messageName in interactionOperand.Messages)
        {
          if (!covered.TryGetValue(messageName, out List<string>? operands))
          {
            operands = [];
            covered.Add(messageName, operands);
          }

          if (!operands.Contains(interactionOperand.Name))
          {
            operands.Add(interactionOperand.Name);
          }
        }
      }
    }

    foreach (KeyValuePair<string, List<string>> keyValuePair in covered)
    {
      List<string> operands = keyValuePair.Value;
      for (int left = 0; left < operands.Count; left++)
      {
        for (int right = left + 1; right < operands.Count; right++)
        {
          if (IsAncestor(parents, operands[left], operands[right]) || IsAncestor(parents, operands[right], operands[left]))
          {
            continue;
          }

          diagnostics.Add(Error("IN005", $"Operands '{operands[left]}' and '{operands[right]}' both cover message '{keyValuePair.Key}'."));
        }
      }
    }
  }

  private static bool IsAncestor(Dictionary<string, string?> parents, string ancestor, string descendant)
  {
    string? current = parents.TryGetValue(descendant, out string? parent) ? parent : null;
    int steps = 0;
    while (current is not null && steps++ <= parents.Count)
    {
      if (current == ancestor)
      {
        return true;
      }

      current = parents.TryGetValue(current, out string? next) ? next : null;
    }

    return false;
  }

  private static void CheckGuards(InteractionDefinition interactionDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach (CombinedFragment combinedFragment in interactionDefinition.Fragments)
    {
      if (combinedFragment.InteractionOperator is not (InteractionOperator.Alt or InteractionOperator.Opt or InteractionOperator.Break))
      {
        continue;
      }

      foreach (InteractionOperand interactionOperand in combinedFragment.Operands)
      {
        if (!string.IsNullOrWhiteSpace(interactionOperand.Guard))
        {
          continue;
        }

        diagnostics.Add
        (
          Error
          (
            "IN006",
            $"Operand '{interactionOperand.Name}' of {combinedFragment.InteractionOperator.ToString().ToLowerInvariant()} fragment '{combinedFragment.Name}' has no guard."
          )
        );
      }
    }
  }

  private static void CheckLoops(InteractionDefinition interactionDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach (CombinedFragment combinedFragment in interactionDefinition.Fragments)
    {
      if (combinedFragment.InteractionOperator != InteractionOperator.Loop)
      {
        continue;
      }

      if (combinedFragment.Minimum is null || combinedFragment.Minimum < 0)
      {
        string shown = combinedFragment.Minimum is null ? "(none)" : combinedFragment.Minimum.Value.ToString();
        diagnostics.Add(Error("IN007", $"Loop '{combinedFragment.Name}' has a minimum of {shown}. The minimum is zero or more."));
        continue;
      }

      if (combinedFragment.Maximum is int maximum && maximum < combinedFragment.Minimum)
      {
        diagnostics.Add
        (
          Error
          (
            "IN007",
            $"Loop '{combinedFragment.Name}' has bounds {combinedFragment.Minimum}..{maximum}. The maximum is below the minimum."
          )
        );
      }
    }
  }

  private static void CheckUses
  (
    InteractionDefinition interactionDefinition,
    IReadOnlyDictionary<string, InteractionDefinition> catalog,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    foreach (InteractionUse interactionUse in interactionDefinition.Uses)
    {
      if (catalog.ContainsKey(interactionUse.RefersTo))
      {
        continue;
      }

      diagnostics.Add
      (
        Error
        (
          "IN008",
          $"InteractionUse '{interactionUse.Name}' names '{interactionUse.RefersTo}', which is not an interaction in this model."
        )
      );
    }

    HashSet<string> visiting = new(StringComparer.Ordinal);
    HashSet<string> reported = new(StringComparer.Ordinal);
    Walk(interactionDefinition.Name);

    void Walk(string name)
    {
      if (!catalog.TryGetValue(name, out InteractionDefinition? currentInteractionDefinition))
      {
        return;
      }

      if (!visiting.Add(name))
      {
        if (reported.Add(name))
        {
          diagnostics.Add(Error("IN008", $"Interaction '{interactionDefinition.Name}' reaches '{name}' through InteractionUse edges that form a cycle."));
        }

        return;
      }

      foreach (InteractionUse interactionUse in currentInteractionDefinition.Uses)
      {
        Walk(interactionUse.RefersTo);
      }

      visiting.Remove(name);
    }
  }

  private static void CheckLifelineTypes(InteractionDefinition interactionDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach (Lifeline lifeline in interactionDefinition.Lifelines)
    {
      if (lifeline.ClassName is null)
      {
        continue;
      }

      if (interactionDefinition.ClassModelDefinition is null)
      {
        diagnostics.Add
        (
          Error
          (
            "IN009",
            $"Lifeline '{lifeline.Name}' is typed by '{lifeline.ClassName}', and '{interactionDefinition.Name}' has no bound class model."
          )
        );
        continue;
      }

      if (HasClass(interactionDefinition.ClassModelDefinition, lifeline.ClassName))
      {
        continue;
      }

      diagnostics.Add
      (
        Error
        (
          "IN009",
          $"Lifeline '{lifeline.Name}' is typed by '{lifeline.ClassName}', which is not a class in the bound class model '{interactionDefinition.ClassModelDefinition.Name}'."
        )
      );
    }
  }

  private static bool HasClass(ClassModelDefinition classModelDefinition, string className)
  {
    foreach (ModelClass modelClass in classModelDefinition.Classes)
    {
      if (modelClass.Name == className)
      {
        return true;
      }
    }

    return false;
  }
}
