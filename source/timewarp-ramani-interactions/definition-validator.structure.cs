#region Purpose
// IN005 to IN009: operands, guards, loops, interaction uses, and typed lifelines.
#endregion

using TimeWarp.Ramani.Classes;
using TimeWarp.Ramani.Classes.Uml;

namespace TimeWarp.Ramani.Interactions;

public static partial class DefinitionValidator
{
  private static void CheckOperands(InteractionDefinition definition, List<ConformanceDiagnostic> diagnostics)
  {
    Dictionary<string, string?> parents = new(StringComparer.Ordinal);
    Dictionary<string, List<string>> covered = new(StringComparer.Ordinal);
    foreach (CombinedFragment fragment in definition.Fragments)
    {
      foreach (InteractionOperand operand in fragment.Operands)
      {
        parents[operand.Name] = fragment.EnclosingOperand;
        foreach (string messageName in operand.Messages)
        {
          if (!covered.TryGetValue(messageName, out List<string>? operands))
          {
            operands = [];
            covered.Add(messageName, operands);
          }

          if (!operands.Contains(operand.Name))
          {
            operands.Add(operand.Name);
          }
        }
      }
    }

    foreach (KeyValuePair<string, List<string>> pair in covered)
    {
      List<string> operands = pair.Value;
      for (int left = 0; left < operands.Count; left++)
      {
        for (int right = left + 1; right < operands.Count; right++)
        {
          if (IsAncestor(parents, operands[left], operands[right]) || IsAncestor(parents, operands[right], operands[left]))
          {
            continue;
          }

          diagnostics.Add(Error("IN005", $"Operands '{operands[left]}' and '{operands[right]}' both cover message '{pair.Key}'."));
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

  private static void CheckGuards(InteractionDefinition definition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach (CombinedFragment fragment in definition.Fragments)
    {
      if (fragment.Operator is not (InteractionOperator.Alt or InteractionOperator.Opt or InteractionOperator.Break))
      {
        continue;
      }

      foreach (InteractionOperand operand in fragment.Operands)
      {
        if (!string.IsNullOrWhiteSpace(operand.Guard))
        {
          continue;
        }

        diagnostics.Add
        (
          Error
          (
            "IN006",
            $"Operand '{operand.Name}' of {fragment.Operator.ToString().ToLowerInvariant()} fragment '{fragment.Name}' has no guard."
          )
        );
      }
    }
  }

  private static void CheckLoops(InteractionDefinition definition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach (CombinedFragment fragment in definition.Fragments)
    {
      if (fragment.Operator != InteractionOperator.Loop)
      {
        continue;
      }

      if (fragment.Minimum is null || fragment.Minimum < 0)
      {
        string shown = fragment.Minimum is null ? "(none)" : fragment.Minimum.Value.ToString();
        diagnostics.Add(Error("IN007", $"Loop '{fragment.Name}' has a minimum of {shown}. The minimum is zero or more."));
        continue;
      }

      if (fragment.Maximum is int maximum && maximum < fragment.Minimum)
      {
        diagnostics.Add
        (
          Error
          (
            "IN007",
            $"Loop '{fragment.Name}' has bounds {fragment.Minimum}..{maximum}. The maximum is below the minimum."
          )
        );
      }
    }
  }

  private static void CheckUses
  (
    InteractionDefinition definition,
    IReadOnlyDictionary<string, InteractionDefinition> catalog,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    foreach (InteractionUse use in definition.Uses)
    {
      if (catalog.ContainsKey(use.RefersTo))
      {
        continue;
      }

      diagnostics.Add
      (
        Error
        (
          "IN008",
          $"InteractionUse '{use.Name}' names '{use.RefersTo}', which is not an interaction in this model."
        )
      );
    }

    HashSet<string> visiting = new(StringComparer.Ordinal);
    HashSet<string> reported = new(StringComparer.Ordinal);
    Walk(definition.Name);

    void Walk(string name)
    {
      if (!catalog.TryGetValue(name, out InteractionDefinition? current))
      {
        return;
      }

      if (!visiting.Add(name))
      {
        if (reported.Add(name))
        {
          diagnostics.Add(Error("IN008", $"Interaction '{definition.Name}' reaches '{name}' through InteractionUse edges that form a cycle."));
        }

        return;
      }

      foreach (InteractionUse use in current.Uses)
      {
        Walk(use.RefersTo);
      }

      visiting.Remove(name);
    }
  }

  private static void CheckLifelineTypes(InteractionDefinition definition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach (Lifeline lifeline in definition.Lifelines)
    {
      if (lifeline.ClassName is null)
      {
        continue;
      }

      if (definition.ClassModel is null)
      {
        diagnostics.Add
        (
          Error
          (
            "IN009",
            $"Lifeline '{lifeline.Name}' is typed by '{lifeline.ClassName}', and '{definition.Name}' has no bound class model."
          )
        );
        continue;
      }

      if (HasClass(definition.ClassModel, lifeline.ClassName))
      {
        continue;
      }

      diagnostics.Add
      (
        Error
        (
          "IN009",
          $"Lifeline '{lifeline.Name}' is typed by '{lifeline.ClassName}', which is not a class in the bound class model '{definition.ClassModel.Name}'."
        )
      );
    }
  }

  private static bool HasClass(ClassModelDefinition classModel, string className)
  {
    foreach (ModelClass modelClass in classModel.Classes)
    {
      if (modelClass.Name == className)
      {
        return true;
      }
    }

    return false;
  }
}
