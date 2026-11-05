#region Purpose
// The generator's copy of DefinitionValidator, so a broken chain is not emitted.
#endregion
#region Design
// The generator cannot reference TimeWarp.Ramani.Classes (it targets netstandard2.0 and is loaded into
// the compiler). The rule ids match DefinitionValidator. The runtime tests are the conformance spec.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal static class GeneratorModelValidator
{
  public static List<DiagnosticInfo> Validate(ClassModelModel model)
  {
    List<DiagnosticInfo> diagnostics = [];
    Dictionary<string, ClassModelClass> classes = new(StringComparer.Ordinal);
    foreach (ClassModelClass modelClass in model.Classes)
    {
      if (classes.ContainsKey(modelClass.Name))
      {
        diagnostics.Add(Detail(ClassModelDiagnostics.DuplicateMember, model, "class '" + modelClass.Name + "' is declared more than once"));
        continue;
      }

      classes.Add(modelClass.Name, modelClass);
    }

    HashSet<string> enumerations = new(StringComparer.Ordinal);
    foreach (ClassModelEnum enumeration in model.Enumerations)
    {
      if (!enumerations.Add(enumeration.Name) || classes.ContainsKey(enumeration.Name))
      {
        diagnostics.Add(Detail(ClassModelDiagnostics.DuplicateMember, model, "enumeration '" + enumeration.Name + "' reuses a classifier name"));
      }
    }

    foreach (ClassModelClass modelClass in model.Classes)
    {
      foreach (ClassModelAttribute attribute in modelClass.Attributes)
      {
        if (!IsMultiplicity(attribute.Multiplicity))
        {
          diagnostics.Add(Multiplicity(model, attribute.Multiplicity, modelClass.Name + "." + attribute.Name));
        }
      }
    }

    Dictionary<string, int> parts = new(StringComparer.Ordinal);
    Dictionary<string, HashSet<string>> members = new(StringComparer.Ordinal);
    foreach (ClassModelClass modelClass in classes.Values)
    {
      HashSet<string> names = new(StringComparer.Ordinal);
      members[modelClass.Name] = names;
      foreach (ClassModelAttribute attribute in modelClass.Attributes)
      {
        AddMember(diagnostics, model, names, modelClass.Name, attribute.Name);
      }

      foreach (ClassModelInvariant invariant in modelClass.Invariants)
      {
        AddMember(diagnostics, model, names, modelClass.Name, invariant.Name);
      }
    }

    foreach (ClassModelAssociation association in model.Associations)
    {
      if (!IsMultiplicity(association.Multiplicity1))
      {
        diagnostics.Add(Multiplicity(model, association.Multiplicity1, association.Type1 + "." + association.Role1));
      }

      if (!IsMultiplicity(association.Multiplicity2))
      {
        diagnostics.Add(Multiplicity(model, association.Multiplicity2, association.Type2 + "." + association.Role2));
      }

      RequireClass(diagnostics, model, classes, enumerations, association.Type1);
      RequireClass(diagnostics, model, classes, enumerations, association.Type2);
      if (members.TryGetValue(association.Type1, out HashSet<string>? first))
      {
        AddMember(diagnostics, model, first, association.Type1, association.Role1);
      }

      if (members.TryGetValue(association.Type2, out HashSet<string>? second))
      {
        AddMember(diagnostics, model, second, association.Type2, association.Role2);
      }

      if (association.Kind == "Composite")
      {
        parts.TryGetValue(association.Type2, out int count);
        parts[association.Type2] = count + 1;
      }
    }

    foreach (KeyValuePair<string, int> part in parts)
    {
      if (part.Value > 1)
      {
        diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.CompositeOwner, model.Location, model.Name, part.Key));
      }
    }

    Dictionary<string, string> parent = new(StringComparer.Ordinal);
    foreach (ClassModelGeneralization generalization in model.Generalizations)
    {
      if (!classes.ContainsKey(generalization.Specific) || !classes.ContainsKey(generalization.General))
      {
        diagnostics.Add(Detail(ClassModelDiagnostics.UnknownClassifier, model, "generalization '" + generalization.Specific + "' → '" + generalization.General + "' must name declared classes"));
        continue;
      }

      if (parent.ContainsKey(generalization.Specific))
      {
        diagnostics.Add(Detail(ClassModelDiagnostics.GeneralizationCycle, model, "'" + generalization.Specific + "' has more than one general"));
        continue;
      }

      parent.Add(generalization.Specific, generalization.General);
    }

    HashSet<string> reported = new(StringComparer.Ordinal);
    foreach (string start in parent.Keys)
    {
      HashSet<string> seen = new(StringComparer.Ordinal);
      string current = start;
      while (parent.TryGetValue(current, out string? next))
      {
        if (!seen.Add(current))
        {
          if (reported.Add(current))
          {
            diagnostics.Add(Detail(ClassModelDiagnostics.GeneralizationCycle, model, "generalization cycle through '" + current + "'"));
          }

          break;
        }

        current = next;
      }
    }

    HashSet<string> generals = new(StringComparer.Ordinal);
    foreach (ClassModelGeneralization generalization in model.Generalizations)
    {
      generals.Add(generalization.General);
    }

    foreach (ClassModelClass modelClass in model.Classes)
    {
      if (modelClass.IsAbstract && !generals.Contains(modelClass.Name))
      {
        diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.AbstractLeaf, model.Location, model.Name, modelClass.Name));
      }
    }

    return diagnostics;
  }

  private static void RequireClass
  (
    List<DiagnosticInfo> diagnostics,
    ClassModelModel model,
    Dictionary<string, ClassModelClass> classes,
    HashSet<string> enumerations,
    string typeName
  )
  {
    if (classes.ContainsKey(typeName))
    {
      return;
    }

    string kind = enumerations.Contains(typeName) ? "an enumeration" : "not a declared class";
    diagnostics.Add(Detail(ClassModelDiagnostics.UnknownClassifier, model, "association end '" + typeName + "' is " + kind));
  }

  private static void AddMember
  (
    List<DiagnosticInfo> diagnostics,
    ClassModelModel model,
    HashSet<string> names,
    string owner,
    string member
  )
  {
    if (!names.Add(member))
    {
      diagnostics.Add(Detail(ClassModelDiagnostics.DuplicateMember, model, "'" + owner + "' already has a member named '" + member + "'"));
    }
  }

  private static DiagnosticInfo Multiplicity(ClassModelModel model, string multiplicity, string owner) =>
    DiagnosticInfo.Create(ClassModelDiagnostics.Multiplicity, model.Location, model.Name, multiplicity, owner);

  private static DiagnosticInfo Detail(DiagnosticDescriptor descriptor, ClassModelModel model, string detail) =>
    DiagnosticInfo.Create(descriptor, model.Location, model.Name, detail);

  internal static bool IsMultiplicity(string text)
  {
    if (string.IsNullOrWhiteSpace(text))
    {
      return false;
    }

    string trimmed = text.Trim();
    if (trimmed == "*")
    {
      return true;
    }

    int separator = trimmed.IndexOf("..", StringComparison.Ordinal);
    if (separator < 0)
    {
      return IsBound(trimmed);
    }

    if (trimmed.IndexOf("..", separator + 2, StringComparison.Ordinal) >= 0)
    {
      return false;
    }

    string lowerText = trimmed.Substring(0, separator);
    string upperText = trimmed.Substring(separator + 2);
    if (!IsBound(lowerText))
    {
      return false;
    }

    if (upperText == "*")
    {
      return true;
    }

    return IsBound(upperText) && int.Parse(lowerText, System.Globalization.CultureInfo.InvariantCulture) <= int.Parse(upperText, System.Globalization.CultureInfo.InvariantCulture);
  }

  private static bool IsBound(string text)
  {
    if (text.Length == 0)
    {
      return false;
    }

    foreach (char character in text)
    {
      if (character < '0' || character > '9')
      {
        return false;
      }
    }

    return int.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out _);
  }
}
