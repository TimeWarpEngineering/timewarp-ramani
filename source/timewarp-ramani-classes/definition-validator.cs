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
// Both validators use CSharpNames.MemberConflict for CM007 when a member has its class's name,
// a reserved record name, or the name Violations on a class with invariants. CM007 also rejects
// duplicate literals within an enumeration.
// CM008, CM009 and CM018 (an untyped operation on a records-on model) are the operation rules. They live
// in OperationRules.
// CM013, CM014 and CM016 are the profile rules, and CM017 runs the stereotype constraints when nothing
// else failed. They live in ProfileRules.
//
// Validate:
// Checks definition. Errors reject the model. `CM004` and `CM017` are warnings.
#endregion

namespace TimeWarp.Ramani.Classes;

public static class DefinitionValidator
{
  public static IReadOnlyList<ConformanceDiagnostic> Validate(ClassModelDefinition classModelDefinition)
  {
    ArgumentNullException.ThrowIfNull(classModelDefinition);
    List<ConformanceDiagnostic> diagnostics = [];
    Dictionary<string, ModelClass> classes = Index(classModelDefinition.Classes, diagnostics);
    HashSet<string> enumerationNames = IndexEnumerations(classModelDefinition.Enumerations, classes, diagnostics);

    CheckMultiplicities(classModelDefinition, diagnostics);
    CheckMembers(classModelDefinition, classes, diagnostics);
    CheckAssociations(classModelDefinition, classes, enumerationNames, diagnostics);
    CheckGeneralizations(classModelDefinition, classes, diagnostics);
    CheckInheritedMembers(classModelDefinition, classes, diagnostics);
    OperationRules.Check(classModelDefinition, diagnostics);
    ProfileRules.Check(classModelDefinition, diagnostics);
    CheckAbstractLeaves(classModelDefinition, diagnostics);
    if (!diagnostics.Exists(static conformanceDiagnostic => conformanceDiagnostic.ConformanceSeverity == ConformanceSeverity.Error))
    {
      ProfileRules.CheckConstraints(classModelDefinition, diagnostics);
    }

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
    foreach (ModelEnumeration modelEnumeration in enumerations)
    {
      if (!names.Add(modelEnumeration.Name) || classes.ContainsKey(modelEnumeration.Name))
      {
        diagnostics.Add(Error("CM007", $"Enumeration '{modelEnumeration.Name}' reuses a classifier name."));
      }

      HashSet<string> literals = new(StringComparer.Ordinal);
      foreach (string literal in modelEnumeration.Literals)
      {
        if (!literals.Add(literal))
        {
          diagnostics.Add(Error("CM007", $"Enumeration '{modelEnumeration.Name}' already has a literal '{literal}'."));
        }
      }
    }

    return names;
  }

  private static void CheckMultiplicities(ClassModelDefinition classModelDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    foreach (ModelClass modelClass in classModelDefinition.Classes)
    {
      foreach (ModelAttribute modelAttribute in modelClass.Attributes)
      {
        ReportMultiplicity(diagnostics, modelAttribute.Multiplicity, $"{modelClass.Name}.{modelAttribute.Name}");
      }
    }

    foreach (Association association in classModelDefinition.Associations)
    {
      ReportMultiplicity(diagnostics, association.End1AssociationEnd.Multiplicity, $"{association.End1AssociationEnd.TypeName}.{association.End1AssociationEnd.Role}");
      ReportMultiplicity(diagnostics, association.End2AssociationEnd.Multiplicity, $"{association.End2AssociationEnd.TypeName}.{association.End2AssociationEnd.Role}");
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
    ClassModelDefinition classModelDefinition,
    Dictionary<string, ModelClass> classes,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    Dictionary<string, HashSet<string>> members = new(StringComparer.Ordinal);
    foreach (ModelClass modelClass in classes.Values)
    {
      HashSet<string> names = new(StringComparer.Ordinal);
      members[modelClass.Name] = names;
      foreach (ModelAttribute modelAttribute in modelClass.Attributes)
      {
        AddMember(diagnostics, names, modelClass.Name, modelAttribute.Name);
      }

      foreach (ClassInvariant classInvariant in modelClass.Invariants)
      {
        AddMember(diagnostics, names, modelClass.Name, classInvariant.Name);
      }
    }

    foreach (Association association in classModelDefinition.Associations)
    {
      AddRole(diagnostics, members, association.End1AssociationEnd);
      AddRole(diagnostics, members, association.End2AssociationEnd);
    }

    foreach (ModelClass modelClass in classes.Values)
    {
      IEnumerable<string> operations = modelClass.Operations.Select(static modelOperation => modelOperation.Name);
      foreach (string member in members[modelClass.Name].Concat(operations))
      {
        if (CSharpNames.MemberConflict(modelClass.Name, member, modelClass.Invariants.Count > 0) is string conflict)
        {
          diagnostics.Add(Error("CM007", conflict));
        }
      }
    }
  }

  private static void AddRole
  (
    List<ConformanceDiagnostic> diagnostics,
    Dictionary<string, HashSet<string>> members,
    AssociationEnd associationEnd
  )
  {
    if (!members.TryGetValue(associationEnd.TypeName, out HashSet<string>? names))
    {
      return;
    }

    AddMember(diagnostics, names, associationEnd.TypeName, associationEnd.Role);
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
    ClassModelDefinition classModelDefinition,
    Dictionary<string, ModelClass> classes,
    HashSet<string> enumerationNames,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    Dictionary<string, int> compositeParts = new(StringComparer.Ordinal);
    foreach (Association association in classModelDefinition.Associations)
    {
      RequireClass(diagnostics, classes, enumerationNames, association.End1AssociationEnd.TypeName, "association");
      RequireClass(diagnostics, classes, enumerationNames, association.End2AssociationEnd.TypeName, "association");
      if (association.AggregationKind != AggregationKind.Composite)
      {
        continue;
      }

      Multiplicity? ownersMultiplicity = Multiplicity.TryParse(association.End2AssociationEnd.Multiplicity);
      if (ownersMultiplicity is not null && (ownersMultiplicity.Upper is null || ownersMultiplicity.Upper > 1))
      {
        diagnostics.Add
        (
          Error
          (
            "CM002",
            $"CM002: '{association.End2AssociationEnd.TypeName}.{association.End2AssociationEnd.Role}' has multiplicity '{association.End2AssociationEnd.Multiplicity}'. The part-to-whole end of a composition has an upper bound of at most 1 (UML 2.5.1 Property::multiplicity_of_composite)."
          )
        );
      }

      string part = association.End2AssociationEnd.TypeName;
      compositeParts.TryGetValue(part, out int count);
      compositeParts[part] = count + 1;
    }

    foreach (KeyValuePair<string, int> partKeyValuePair in compositeParts)
    {
      if (partKeyValuePair.Value > 1)
      {
        diagnostics.Add
        (
          Error
          (
            "CM002",
            $"CM002: '{partKeyValuePair.Key}' is the part of {partKeyValuePair.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)} compositions. Ramani allows a part type in at most one composition, which is stricter than UML 2.5.1."
          )
        );
      }
    }
  }

  private static void CheckGeneralizations
  (
    ClassModelDefinition classModelDefinition,
    Dictionary<string, ModelClass> classes,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    Dictionary<string, string> parent = new(StringComparer.Ordinal);
    foreach (Generalization generalization in classModelDefinition.Generalizations)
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
    ClassModelDefinition classModelDefinition,
    Dictionary<string, ModelClass> classes,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    Dictionary<string, List<string>> features = new(StringComparer.Ordinal);
    foreach (ModelClass modelClass in classes.Values)
    {
      features[modelClass.Name] = [.. modelClass.Attributes.Select(static modelAttribute => modelAttribute.Name)];
    }

    foreach (Association association in classModelDefinition.Associations)
    {
      features.GetValueOrDefault(association.End1AssociationEnd.TypeName)?.Add(association.End1AssociationEnd.Role);
      features.GetValueOrDefault(association.End2AssociationEnd.TypeName)?.Add(association.End2AssociationEnd.Role);
    }

    Dictionary<string, string> parent = new(StringComparer.Ordinal);
    foreach (Generalization generalization in classModelDefinition.Generalizations)
    {
      if (classes.ContainsKey(generalization.Specific) && classes.ContainsKey(generalization.General))
      {
        parent.TryAdd(generalization.Specific, generalization.General);
      }
    }

    foreach (KeyValuePair<string, List<string>> ownerKeyValuePair in features)
    {
      foreach (string member in ownerKeyValuePair.Value.Distinct(StringComparer.Ordinal))
      {
        HashSet<string> seen = new(StringComparer.Ordinal) { ownerKeyValuePair.Key };
        string current = ownerKeyValuePair.Key;
        while (parent.TryGetValue(current, out string? general) && seen.Add(general))
        {
          if (features[general].Contains(member, StringComparer.Ordinal))
          {
            diagnostics.Add
            (
              Error
              (
                "CM007",
                $"CM007: '{ownerKeyValuePair.Key}' redeclares '{member}', which it inherits from '{general}'. Inherited members must stay distinguishable (UML 2.5.1 7.8.10), and Ramani has no {{redefines}}."
              )
            );
            break;
          }

          current = general;
        }
      }
    }
  }

  private static void CheckAbstractLeaves(ClassModelDefinition classModelDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    HashSet<string> generals = new(StringComparer.Ordinal);
    foreach (Generalization generalization in classModelDefinition.Generalizations)
    {
      generals.Add(generalization.General);
    }

    foreach (ModelClass modelClass in classModelDefinition.Classes)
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
