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
// ClassMembers checks CM007 and CM008 against all four member kinds (7.8.10). The
// inherited declarations count as members too, so a specific class may not reuse a name a
// general declares. Ramani has no {redefines}, and a generated record that hid an inherited property
// would initialize the name twice in Materialize and bind links by the wrong end (task 003 review M1).
// Both validators use CSharpNames.MemberConflict for CM007 when a member has its class's name,
// a reserved record name, or the name Violations on a class with invariants. CM007 also rejects
// duplicate literals within an enumeration.
// Parameter and condition names, CM009 and CM018 (untyped operations on a records-on model) live
// in OperationRules.
// CM013, CM014 and CM016 are the profile rules, and CM017 runs the stereotype constraints when nothing
// else failed. They live in ProfileRules.
//
// Validate:
// Checks definition. Errors reject the model. `CM004` and `CM017` are warnings.
#endregion

namespace TimeWarp.Ramani.Classes;

internal static class DefinitionValidator
{
  public static IReadOnlyList<ConformanceDiagnostic> Validate(ClassModelDefinition classModelDefinition)
  {
    ArgumentNullException.ThrowIfNull(classModelDefinition);
    List<ConformanceDiagnostic> diagnostics = [];
    Dictionary<string, ModelClass> classes = Index(classModelDefinition.Classes, diagnostics);
    HashSet<string> enumerationNames = IndexEnumerations(classModelDefinition.Enumerations, classes, diagnostics);

    CheckMultiplicities(classModelDefinition, diagnostics);
    ClassHierarchy classHierarchy = new(classModelDefinition);
    ClassMembers classMembers = classHierarchy.Members();
    foreach (string owner in classes.Keys)
    {
      foreach ((string id, string message) in classMembers.Conflicts(classHierarchy.Ancestry(owner)))
      {
        diagnostics.Add(Error(id, message));
      }
    }

    CheckAssociations(classHierarchy, classes, enumerationNames, diagnostics);
    CheckGeneralizations(classModelDefinition, classes, diagnostics);
    OperationRules.Check(classHierarchy, diagnostics);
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

  private static void CheckAssociations
  (
    ClassHierarchy classHierarchy,
    Dictionary<string, ModelClass> classes,
    HashSet<string> enumerationNames,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    Dictionary<string, int> compositeParts = new(StringComparer.Ordinal);
    foreach (Association association in classHierarchy.ClassModelDefinition.Associations)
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

    foreach (string part in compositeParts.Keys)
    {
      int count = classHierarchy.Ancestry(part).Sum(owner => compositeParts.GetValueOrDefault(owner));
      if (count > 1)
      {
        diagnostics.Add
        (
          Error
          (
            "CM002",
            $"CM002: '{part}' is the part of {count.ToString(System.Globalization.CultureInfo.InvariantCulture)} compositions. Ramani allows a part type in at most one composition, which is stricter than UML 2.5.1."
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
