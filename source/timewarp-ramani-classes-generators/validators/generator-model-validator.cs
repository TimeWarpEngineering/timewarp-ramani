#region Purpose
// The generator's copy of DefinitionValidator, so a broken chain is not emitted.
#endregion
#region Design
// The generator cannot reference TimeWarp.Ramani.Classes (it targets netstandard2.0 and is loaded into
// the compiler). The rule ids match DefinitionValidator. CSharpNames is the same source file, compiled
// into this assembly, so a name the runtime rejects is CM007 here and emission stops.
// CM002 checks the part-to-whole upper bound and the stricter one-composition rule.
// CM003 reports each cycle once. CM006 is a class with more than one general.
// CM007 also rejects a specific class that reuses an attribute or role name its general declares, so
// Materialize never initializes a name twice and no generated property hides an inherited one.
// The operation rules (CM001, CM008, CM009 and the generator-only CM012) are GeneratorOperationValidator.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

using TimeWarp.Ramani.Classes;

internal static class GeneratorModelValidator
{
  public static List<DiagnosticInfo> Validate(ClassModelModel model)
  {
    List<DiagnosticInfo> diagnostics = [];
    CheckNames(model, diagnostics);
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
        if (IsMultiplicity(association.Multiplicity2) && OwnerEndAllowsMany(association.Multiplicity2))
        {
          diagnostics.Add
          (
            Detail
            (
              ClassModelDiagnostics.CompositeOwner,
              model,
              "the part-to-whole end '" + association.Type2 + "." + association.Role2 + "' has multiplicity '" + association.Multiplicity2 + "'. Its upper bound must be at most 1 (UML 2.5.1 Property::multiplicity_of_composite)"
            )
          );
        }

        parts.TryGetValue(association.Type2, out int count);
        parts[association.Type2] = count + 1;
      }
    }

    foreach (KeyValuePair<string, int> part in parts)
    {
      if (part.Value > 1)
      {
        diagnostics.Add
        (
          Detail
          (
            ClassModelDiagnostics.CompositeOwner,
            model,
            "'" + part.Key + "' is the part of " + part.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) + " compositions. Ramani allows a part type in at most one composition, which is stricter than UML 2.5.1"
          )
        );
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
        diagnostics.Add(Detail(ClassModelDiagnostics.MultipleGenerals, model, "'" + generalization.Specific + "' specializes more than one general. A generated record has one general"));
        continue;
      }

      parent.Add(generalization.Specific, generalization.General);
    }

    ReportCycles(diagnostics, model, parent);
    ReportInheritedMembers(diagnostics, model, classes, parent);
    GeneratorOperationValidator.Validate(diagnostics, model, classes, enumerations, parent);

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

  private static void ReportInheritedMembers
  (
    List<DiagnosticInfo> diagnostics,
    ClassModelModel model,
    Dictionary<string, ClassModelClass> classes,
    Dictionary<string, string> parent
  )
  {
    Dictionary<string, List<string>> features = new(StringComparer.Ordinal);
    foreach (ClassModelClass modelClass in classes.Values)
    {
      List<string> names = [];
      foreach (ClassModelAttribute attribute in modelClass.Attributes)
      {
        names.Add(attribute.Name);
      }

      features[modelClass.Name] = names;
    }

    foreach (ClassModelAssociation association in model.Associations)
    {
      if (features.TryGetValue(association.Type1, out List<string>? first))
      {
        first.Add(association.Role1);
      }

      if (features.TryGetValue(association.Type2, out List<string>? second))
      {
        second.Add(association.Role2);
      }
    }

    foreach (KeyValuePair<string, List<string>> owner in features)
    {
      HashSet<string> reported = new(StringComparer.Ordinal);
      foreach (string member in owner.Value)
      {
        if (!reported.Add(member))
        {
          continue;
        }

        HashSet<string> seen = new(StringComparer.Ordinal) { owner.Key };
        string current = owner.Key;
        while (parent.TryGetValue(current, out string? general) && seen.Add(general))
        {
          if (features.TryGetValue(general, out List<string>? inherited) && inherited.Contains(member))
          {
            diagnostics.Add(Detail(ClassModelDiagnostics.DuplicateMember, model, "'" + owner.Key + "' redeclares '" + member + "', which it inherits from '" + general + "'. Inherited members must stay distinguishable (UML 2.5.1 7.8.10)"));
            break;
          }

          current = general;
        }
      }
    }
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

  private static void CheckNames(ClassModelModel model, List<DiagnosticInfo> diagnostics)
  {
    foreach (ClassModelClass modelClass in model.Classes)
    {
      RequireIdentifier(diagnostics, model, modelClass.Name, "class");
      foreach (ClassModelAttribute attribute in modelClass.Attributes)
      {
        RequireIdentifier(diagnostics, model, attribute.Name, "attribute");
      }

      foreach (ClassModelInvariant invariant in modelClass.Invariants)
      {
        RequireIdentifier(diagnostics, model, invariant.Name, "invariant");
      }
    }

    foreach (ClassModelEnum enumeration in model.Enumerations)
    {
      RequireIdentifier(diagnostics, model, enumeration.Name, "enumeration");
      foreach (string literal in enumeration.Literals)
      {
        RequireIdentifier(diagnostics, model, literal, "literal");
      }
    }

    foreach (ClassModelAssociation association in model.Associations)
    {
      RequireIdentifier(diagnostics, model, association.Role1, "role");
      RequireIdentifier(diagnostics, model, association.Role2, "role");
    }
  }

  private static void RequireIdentifier
  (
    List<DiagnosticInfo> diagnostics,
    ClassModelModel model,
    string name,
    string kind
  )
  {
    if (CSharpNames.IsIdentifier(name))
    {
      return;
    }

    diagnostics.Add(Detail(ClassModelDiagnostics.DuplicateMember, model, kind + " '" + name + "' is not a C# identifier"));
  }

  private static bool OwnerEndAllowsMany(string text)
  {
    string trimmed = text.Trim();
    if (trimmed == "*")
    {
      return true;
    }

    int separator = trimmed.IndexOf("..", StringComparison.Ordinal);
    if (separator < 0)
    {
      return int.Parse(trimmed, System.Globalization.CultureInfo.InvariantCulture) > 1;
    }

    string upperText = trimmed.Substring(separator + 2);
    if (upperText == "*")
    {
      return true;
    }

    return int.Parse(upperText, System.Globalization.CultureInfo.InvariantCulture) > 1;
  }

  private static void ReportCycles
  (
    List<DiagnosticInfo> diagnostics,
    ClassModelModel model,
    Dictionary<string, string> parent
  )
  {
    HashSet<string> reported = new(StringComparer.Ordinal);
    foreach (string start in parent.Keys)
    {
      List<string> path = [];
      string current = start;
      while (parent.TryGetValue(current, out string? next))
      {
        int found = path.IndexOf(current);
        if (found >= 0)
        {
          bool fresh = false;
          for (int index = found; index < path.Count; index++)
          {
            if (reported.Add(path[index]))
            {
              fresh = true;
            }
          }

          if (fresh)
          {
            diagnostics.Add(Detail(ClassModelDiagnostics.GeneralizationCycle, model, "generalization cycle through '" + path[found] + "'"));
          }

          break;
        }

        path.Add(current);
        current = next;
      }
    }
  }
}
