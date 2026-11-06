#region Purpose
// UML conformance rules for a built class model.
#endregion
#region Design
// CM001 multiplicity well-formedness (7.5.4): the literal parses, and the lower bound is not above the upper.
// CM002 has two checks. Property::multiplicity_of_composite requires the part-to-whole end (End2)
// to have an upper bound of at most 1. Ramani is stricter than UML: a type is the part of at most
// one composition, so a 0..1 part of two composites is rejected. The message says so.
// CM003 reports each generalization cycle once (9.2).
// CM006: a specific class has one general, because the generated shape is a C# record.
// CM004 abstract leaf: an abstract class with no specific is uninstantiable. UML allows it; Ramani warns.
// CM005: an association end or a generalization names a declared class. Attribute types may be C# types
// that are not in the model (`string`, `decimal`, `DateOnly`).
// CM007: attribute and role names are distinct on a class (7.8.10 members distinguishable). The
// inherited attributes and roles count as members too, so a specific class may not reuse a name a
// general declares. Ramani has no {redefines}, and a generated record that hid an inherited property
// would initialize the name twice in Materialize and bind links by the wrong end (task 003 review M1).
// CM008 and CM009 are the operation rules (task 004). They live in OperationRules.
#endregion

namespace TimeWarp.Ramani.Classes;

/// <summary>
/// Checks a <see cref="ClassModelDefinition"/> against the spike's UML rules.
/// </summary>
public static class DefinitionValidator
{
  /// <summary>
  /// Checks <paramref name="definition"/>. Errors reject the model. <c>CM004</c> is a warning.
  /// </summary>
  /// <param name="definition">The built model.</param>
  /// <returns>The findings, in rule order.</returns>
  /// <exception cref="ArgumentNullException">Thrown when <paramref name="definition"/> is null.</exception>
  public static IReadOnlyList<ConformanceDiagnostic> Validate(ClassModelDefinition definition)
  {
    ArgumentNullException.ThrowIfNull(definition);
    List<ConformanceDiagnostic> diagnostics = [];
    Dictionary<string, ModelClass> classes = Index(definition.Classes, diagnostics);
    HashSet<string> enumerationNames = IndexEnumerations(definition.Enumerations, classes, diagnostics);

    CheckMultiplicities(definition, diagnostics);
    CheckMembers(definition, classes, diagnostics);
    CheckAssociations(definition, classes, enumerationNames, diagnostics);
    CheckGeneralizations(definition, classes, diagnostics);
    CheckInheritedMembers(definition, classes, diagnostics);
    OperationRules.Check(definition, diagnostics);
    CheckAbstractLeaves(definition, diagnostics);
    return diagnostics;
  }

  private static Dictionary<string, ModelClass> Index(IReadOnlyList<ModelClass> classes, List<ConformanceDiagnostic> diagnostics)
  {
    Dictionary<string, ModelClass> index = new(StringComparer.Ordinal);
    foreach (ModelClass modelClass in classes)
    {
      if (!index.TryAdd(modelClass.Name, modelClass))
      {
        diagnostics.Add(Error("CM007", $"Class '{modelClass.Name}' is declared more than once."));
      }
    }

    return index;
  }

  private static HashSet<string> IndexEnumerations
  (
    IReadOnlyList<ModelEnumeration> enumerations,
    Dictionary<string, ModelClass> classes,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    HashSet<string> names = new(StringComparer.Ordinal);
    foreach (ModelEnumeration enumeration in enumerations)
    {
      if (!names.Add(enumeration.Name) || classes.ContainsKey(enumeration.Name))
      {
        diagnostics.Add(Error("CM007", $"Enumeration '{enumeration.Name}' reuses a classifier name."));
      }
    }

    return names;
  }

  private static void CheckMultiplicities(ClassModelDefinition definition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach (ModelClass modelClass in definition.Classes)
    {
      foreach (ModelAttribute attribute in modelClass.Attributes)
      {
        ReportMultiplicity(diagnostics, attribute.Multiplicity, $"{modelClass.Name}.{attribute.Name}");
      }
    }

    foreach (Association association in definition.Associations)
    {
      ReportMultiplicity(diagnostics, association.End1.Multiplicity, $"{association.End1.TypeName}.{association.End1.Role}");
      ReportMultiplicity(diagnostics, association.End2.Multiplicity, $"{association.End2.TypeName}.{association.End2.Role}");
    }
  }

  private static void ReportMultiplicity(List<ConformanceDiagnostic> diagnostics, string multiplicity, string owner)
  {
    if (Multiplicity.TryParse(multiplicity) is null)
    {
      diagnostics.Add
      (
        Error
        (
          "CM001",
          $"CM001: '{multiplicity}' is not a multiplicity on {owner}. Use n, n..m, n..* or * (UML 2.5.1 7.5.4)."
        )
      );
    }
  }

  private static void CheckMembers
  (
    ClassModelDefinition definition,
    Dictionary<string, ModelClass> classes,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    Dictionary<string, HashSet<string>> members = new(StringComparer.Ordinal);
    foreach (ModelClass modelClass in classes.Values)
    {
      HashSet<string> names = new(StringComparer.Ordinal);
      members[modelClass.Name] = names;
      foreach (ModelAttribute attribute in modelClass.Attributes)
      {
        AddMember(diagnostics, names, modelClass.Name, attribute.Name);
      }

      foreach (ClassInvariant invariant in modelClass.Invariants)
      {
        AddMember(diagnostics, names, modelClass.Name, invariant.Name);
      }
    }

    foreach (Association association in definition.Associations)
    {
      AddRole(diagnostics, members, association.End1);
      AddRole(diagnostics, members, association.End2);
    }
  }

  private static void AddRole
  (
    List<ConformanceDiagnostic> diagnostics,
    Dictionary<string, HashSet<string>> members,
    AssociationEnd end
  )
  {
    if (!members.TryGetValue(end.TypeName, out HashSet<string>? names))
    {
      return;
    }

    AddMember(diagnostics, names, end.TypeName, end.Role);
  }

  private static void AddMember(List<ConformanceDiagnostic> diagnostics, HashSet<string> names, string owner, string member)
  {
    if (!names.Add(member))
    {
      diagnostics.Add(Error("CM007", $"CM007: '{owner}' already has a member named '{member}'."));
    }
  }

  private static void CheckAssociations
  (
    ClassModelDefinition definition,
    Dictionary<string, ModelClass> classes,
    HashSet<string> enumerationNames,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    Dictionary<string, int> compositeParts = new(StringComparer.Ordinal);
    foreach (Association association in definition.Associations)
    {
      RequireClass(diagnostics, classes, enumerationNames, association.End1.TypeName, "association");
      RequireClass(diagnostics, classes, enumerationNames, association.End2.TypeName, "association");
      if (association.Kind != AggregationKind.Composite)
      {
        continue;
      }

      Multiplicity? owners = Multiplicity.TryParse(association.End2.Multiplicity);
      if (owners is not null && (owners.Upper is null || owners.Upper > 1))
      {
        diagnostics.Add
        (
          Error
          (
            "CM002",
            $"CM002: '{association.End2.TypeName}.{association.End2.Role}' has multiplicity '{association.End2.Multiplicity}'. The part-to-whole end of a composition has an upper bound of at most 1 (UML 2.5.1 Property::multiplicity_of_composite)."
          )
        );
      }

      string part = association.End2.TypeName;
      compositeParts.TryGetValue(part, out int count);
      compositeParts[part] = count + 1;
    }

    foreach (KeyValuePair<string, int> part in compositeParts)
    {
      if (part.Value > 1)
      {
        diagnostics.Add
        (
          Error
          (
            "CM002",
            $"CM002: '{part.Key}' is the part of {part.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)} compositions. Ramani allows a part type in at most one composition, which is stricter than UML 2.5.1."
          )
        );
      }
    }
  }

  private static void CheckGeneralizations
  (
    ClassModelDefinition definition,
    Dictionary<string, ModelClass> classes,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    Dictionary<string, string> parent = new(StringComparer.Ordinal);
    foreach (Generalization generalization in definition.Generalizations)
    {
      if (!classes.ContainsKey(generalization.Specific) || !classes.ContainsKey(generalization.General))
      {
        diagnostics.Add
        (
          Error
          (
            "CM005",
            $"CM005: generalization '{generalization.Specific}' → '{generalization.General}' must name declared classes."
          )
        );
        continue;
      }

      if (!parent.TryAdd(generalization.Specific, generalization.General))
      {
        diagnostics.Add
        (
          Error
          (
            "CM006",
            $"CM006: '{generalization.Specific}' specializes both '{parent[generalization.Specific]}' and '{generalization.General}'. A generated record has one general."
          )
        );
      }
    }

    ReportCycles(parent, diagnostics);
  }

  private static void ReportCycles(Dictionary<string, string> parent, List<ConformanceDiagnostic> diagnostics)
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
            diagnostics.Add
            (
              Error
              (
                "CM003",
                $"CM003: generalization cycle through '{path[found]}' (UML 2.5.1 9.2, generalization hierarchies are acyclic)."
              )
            );
          }

          break;
        }

        path.Add(current);
        current = next;
      }
    }
  }

  private static void CheckInheritedMembers
  (
    ClassModelDefinition definition,
    Dictionary<string, ModelClass> classes,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    Dictionary<string, List<string>> features = new(StringComparer.Ordinal);
    foreach (ModelClass modelClass in classes.Values)
    {
      features[modelClass.Name] = [.. modelClass.Attributes.Select(static attribute => attribute.Name)];
    }

    foreach (Association association in definition.Associations)
    {
      features.GetValueOrDefault(association.End1.TypeName)?.Add(association.End1.Role);
      features.GetValueOrDefault(association.End2.TypeName)?.Add(association.End2.Role);
    }

    Dictionary<string, string> parent = new(StringComparer.Ordinal);
    foreach (Generalization generalization in definition.Generalizations)
    {
      if (classes.ContainsKey(generalization.Specific) && classes.ContainsKey(generalization.General))
      {
        parent.TryAdd(generalization.Specific, generalization.General);
      }
    }

    foreach (KeyValuePair<string, List<string>> owner in features)
    {
      foreach (string member in owner.Value.Distinct(StringComparer.Ordinal))
      {
        HashSet<string> seen = new(StringComparer.Ordinal) { owner.Key };
        string current = owner.Key;
        while (parent.TryGetValue(current, out string? general) && seen.Add(general))
        {
          if (features[general].Contains(member, StringComparer.Ordinal))
          {
            diagnostics.Add
            (
              Error
              (
                "CM007",
                $"CM007: '{owner.Key}' redeclares '{member}', which it inherits from '{general}'. Inherited members must stay distinguishable (UML 2.5.1 7.8.10), and Ramani has no {{redefines}}."
              )
            );
            break;
          }

          current = general;
        }
      }
    }
  }

  private static void CheckAbstractLeaves(ClassModelDefinition definition, List<ConformanceDiagnostic> diagnostics)
  {
    HashSet<string> generals = new(StringComparer.Ordinal);
    foreach (Generalization generalization in definition.Generalizations)
    {
      generals.Add(generalization.General);
    }

    foreach (ModelClass modelClass in definition.Classes)
    {
      if (modelClass.IsAbstract && !generals.Contains(modelClass.Name))
      {
        diagnostics.Add
        (
          new ConformanceDiagnostic
          (
            "CM004",
            ConformanceSeverity.Warning,
            $"CM004: abstract class '{modelClass.Name}' has no subclass, so nothing can instantiate it."
          )
        );
      }
    }
  }

  private static void RequireClass
  (
    List<ConformanceDiagnostic> diagnostics,
    Dictionary<string, ModelClass> classes,
    HashSet<string> enumerationNames,
    string typeName,
    string owner
  )
  {
    if (classes.ContainsKey(typeName))
    {
      return;
    }

    string kind = enumerationNames.Contains(typeName) ? "an enumeration" : "not a declared class";
    diagnostics.Add(Error("CM005", $"CM005: {owner} end '{typeName}' is {kind}."));
  }

  private static ConformanceDiagnostic Error(string id, string message)
  {
    string text = message.StartsWith(id, StringComparison.Ordinal) ? message : $"{id}: {message}";
    return new ConformanceDiagnostic(id, ConformanceSeverity.Error, text);
  }
}
