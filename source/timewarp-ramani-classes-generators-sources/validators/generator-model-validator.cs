#region Purpose
// The generator's copy of DefinitionValidator, so a broken chain is not emitted.
#endregion
#region Design
// The generator cannot reference TimeWarp.Ramani.Classes (it is loaded into the compiler). The rule
// ids match DefinitionValidator. CSharpNames is the same source file, compiled into this assembly, so
// a name the runtime rejects is CM007 here and emission stops.
// CM002 checks the part-to-whole upper bound and the stricter one-composition rule.
// CM003 reports each cycle once. CM006 is a class with more than one general.
// ClassMembers checks CM007 and CM008 for local and inherited names across all member kinds, so
// Materialize never initializes a name twice and no generated property hides an inherited one.
// Both validators use CSharpNames.MemberConflict for CM007 when a member has its class's name,
// a reserved record name, or the name Violations on a class with invariants. CM007 also rejects
// duplicate literals within an enumeration.
// The operation rules (CM001, CM008, CM009 and the generator-only CM012) are GeneratorOperationValidator.
// The profile rules (CM013, CM014, CM016) are GeneratorProfileValidator.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal static class GeneratorModelValidator
{
  public static List<DiagnosticInfo> Validate(ClassModelModel classModelModel)
  {
    List<DiagnosticInfo> diagnostics = [];
    CheckNames(classModelModel, diagnostics);
    Dictionary<string, ClassModelClass> classes = new(StringComparer.Ordinal);
    foreach (ClassModelClass classModelClass in classModelModel.ClassesEquatableArray)
    {
      if (classes.ContainsKey(classModelClass.Name))
      {
        diagnostics.Add(Detail(ClassModelDiagnostics.DuplicateMemberDiagnosticDescriptor, classModelModel, "class '" + classModelClass.Name + "' is declared more than once"));
        continue;
      }

      classes.Add(classModelClass.Name, classModelClass);
    }

    HashSet<string> enumerations = new(StringComparer.Ordinal);
    foreach (ClassModelEnum enumerationClassModelEnum in classModelModel.EnumerationsEquatableArray)
    {
      if (!enumerations.Add(enumerationClassModelEnum.Name) || classes.ContainsKey(enumerationClassModelEnum.Name))
      {
        diagnostics.Add(Detail(ClassModelDiagnostics.DuplicateMemberDiagnosticDescriptor, classModelModel, "enumeration '" + enumerationClassModelEnum.Name + "' reuses a classifier name"));
      }

      HashSet<string> literals = new(StringComparer.Ordinal);
      foreach (string literal in enumerationClassModelEnum.LiteralsEquatableArray)
      {
        if (!literals.Add(literal))
        {
          diagnostics.Add(Detail(ClassModelDiagnostics.DuplicateMemberDiagnosticDescriptor, classModelModel, $"Enumeration '{enumerationClassModelEnum.Name}' already has a literal '{literal}'."));
        }
      }
    }

    foreach (ClassModelClass classModelClass in classModelModel.ClassesEquatableArray)
    {
      foreach (ClassModelAttribute classModelAttribute in classModelClass.AttributesEquatableArray)
      {
        if (!IsMultiplicity(classModelAttribute.Multiplicity))
        {
          diagnostics.Add(Multiplicity(classModelModel, classModelAttribute.Multiplicity, classModelClass.Name + "." + classModelAttribute.Name));
        }
      }
    }

    Dictionary<string, int> parts = new(StringComparer.Ordinal);
    ClassMembers classMembers = new();
    foreach (ClassModelClass classModelClass in classes.Values)
    {
      foreach (ClassModelAttribute classModelAttribute in classModelClass.AttributesEquatableArray)
      {
        classMembers.Add(classModelClass.Name, classModelAttribute.Name, MemberKind.Attribute);
      }

      foreach (ClassModelInvariant classModelInvariant in classModelClass.InvariantsEquatableArray)
      {
        classMembers.Add(classModelClass.Name, classModelInvariant.Name, MemberKind.Invariant);
      }

      foreach (ClassModelOperation classModelOperation in classModelClass.OperationsEquatableArray)
      {
        classMembers.Add(classModelClass.Name, classModelOperation.Name, MemberKind.Operation);
      }
    }

    foreach (ClassModelAssociation classModelAssociation in classModelModel.AssociationsEquatableArray)
    {
      if (!IsMultiplicity(classModelAssociation.Multiplicity1))
      {
        diagnostics.Add(Multiplicity(classModelModel, classModelAssociation.Multiplicity1, classModelAssociation.Type1 + "." + classModelAssociation.Role1));
      }

      if (!IsMultiplicity(classModelAssociation.Multiplicity2))
      {
        diagnostics.Add(Multiplicity(classModelModel, classModelAssociation.Multiplicity2, classModelAssociation.Type2 + "." + classModelAssociation.Role2));
      }

      RequireClass(diagnostics, classModelModel, classes, enumerations, classModelAssociation.Type1);
      RequireClass(diagnostics, classModelModel, classes, enumerations, classModelAssociation.Type2);
      classMembers.Add(classModelAssociation.Type1, classModelAssociation.Role1, MemberKind.Role);
      classMembers.Add(classModelAssociation.Type2, classModelAssociation.Role2, MemberKind.Role);
      if (classModelAssociation.Kind == "Composite")
      {
        if (IsMultiplicity(classModelAssociation.Multiplicity2) && OwnerEndAllowsMany(classModelAssociation.Multiplicity2))
        {
          diagnostics.Add
          (
            Detail
            (
              ClassModelDiagnostics.CompositeOwnerDiagnosticDescriptor,
              classModelModel,
              "the part-to-whole end '" + classModelAssociation.Type2 + "." + classModelAssociation.Role2 + "' has multiplicity '" + classModelAssociation.Multiplicity2 + "'. Its upper bound must be at most 1 (UML 2.5.1 Property::multiplicity_of_composite)"
            )
          );
        }

        parts.TryGetValue(classModelAssociation.Type2, out int count);
        parts[classModelAssociation.Type2] = count + 1;
      }
    }

    Dictionary<string, string> parent = new(StringComparer.Ordinal);
    foreach (ClassModelGeneralization classModelGeneralization in classModelModel.GeneralizationsEquatableArray)
    {
      if (!classes.ContainsKey(classModelGeneralization.Specific) || !classes.ContainsKey(classModelGeneralization.General))
      {
        diagnostics.Add(Detail(ClassModelDiagnostics.UnknownClassifierDiagnosticDescriptor, classModelModel, "generalization '" + classModelGeneralization.Specific + "' → '" + classModelGeneralization.General + "' must name declared classes"));
        continue;
      }

      if (parent.ContainsKey(classModelGeneralization.Specific))
      {
        diagnostics.Add(Detail(ClassModelDiagnostics.MultipleGeneralsDiagnosticDescriptor, classModelModel, "'" + classModelGeneralization.Specific + "' specializes more than one general. A generated record has one general"));
        continue;
      }

      parent.Add(classModelGeneralization.Specific, classModelGeneralization.General);
    }

    ReportCycles(diagnostics, classModelModel, parent);
    foreach (string part in parts.Keys)
    {
      int count = GeneratorOperationValidator.Lineage(part, parent).Sum(owner => parts.GetValueOrDefault(owner));
      if (count > 1)
      {
        diagnostics.Add
        (
          Detail
          (
            ClassModelDiagnostics.CompositeOwnerDiagnosticDescriptor,
            classModelModel,
            "'" + part + "' is the part of " + count.ToString(System.Globalization.CultureInfo.InvariantCulture) + " compositions. Ramani allows a part type in at most one composition, which is stricter than UML 2.5.1"
          )
        );
      }
    }

    foreach (string owner in classes.Keys)
    {
      foreach ((string id, string message) in classMembers.Conflicts(GeneratorOperationValidator.Lineage(owner, parent)))
      {
        diagnostics.Add(Detail(id == "CM007" ? ClassModelDiagnostics.DuplicateMemberDiagnosticDescriptor : ClassModelDiagnostics.DuplicateOperationDiagnosticDescriptor, classModelModel, message));
      }
    }

    GeneratorOperationValidator.Validate(diagnostics, classModelModel, classes, enumerations, parent);
    GeneratorProfileValidator.Validate(classModelModel, diagnostics);

    HashSet<string> generals = new(StringComparer.Ordinal);
    foreach (ClassModelGeneralization classModelGeneralization in classModelModel.GeneralizationsEquatableArray)
    {
      generals.Add(classModelGeneralization.General);
    }

    foreach (ClassModelClass classModelClass in classModelModel.ClassesEquatableArray)
    {
      if (classModelClass.IsAbstract && !generals.Contains(classModelClass.Name))
      {
        diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.AbstractLeafDiagnosticDescriptor, classModelModel.LocationInfo, classModelModel.Name, classModelClass.Name));
      }
    }

    return diagnostics;
  }

  private static void RequireClass
  (
    List<DiagnosticInfo> diagnostics,
    ClassModelModel classModelModel,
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
    diagnostics.Add(Detail(ClassModelDiagnostics.UnknownClassifierDiagnosticDescriptor, classModelModel, "association end '" + typeName + "' is " + kind));
  }

  private static DiagnosticInfo Multiplicity(ClassModelModel classModelModel, string multiplicity, string owner) =>
    DiagnosticInfo.Create(ClassModelDiagnostics.MultiplicityDiagnosticDescriptor, classModelModel.LocationInfo, classModelModel.Name, multiplicity, owner);

  private static DiagnosticInfo Detail(DiagnosticDescriptor diagnosticDescriptor, ClassModelModel classModelModel, string detail) =>
    DiagnosticInfo.Create(diagnosticDescriptor, classModelModel.LocationInfo, classModelModel.Name, detail);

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

  private static void CheckNames(ClassModelModel classModelModel, List<DiagnosticInfo> diagnostics)
  {
    foreach (ClassModelClass classModelClass in classModelModel.ClassesEquatableArray)
    {
      RequireIdentifier(diagnostics, classModelModel, classModelClass.Name, "class");
      foreach (ClassModelAttribute classModelAttribute in classModelClass.AttributesEquatableArray)
      {
        RequireIdentifier(diagnostics, classModelModel, classModelAttribute.Name, "attribute");
      }

      foreach (ClassModelInvariant classModelInvariant in classModelClass.InvariantsEquatableArray)
      {
        RequireIdentifier(diagnostics, classModelModel, classModelInvariant.Name, "invariant");
      }
    }

    foreach (ClassModelEnum enumerationClassModelEnum in classModelModel.EnumerationsEquatableArray)
    {
      RequireIdentifier(diagnostics, classModelModel, enumerationClassModelEnum.Name, "enumeration");
      foreach (string literal in enumerationClassModelEnum.LiteralsEquatableArray)
      {
        RequireIdentifier(diagnostics, classModelModel, literal, "literal");
      }
    }

    foreach (ClassModelAssociation classModelAssociation in classModelModel.AssociationsEquatableArray)
    {
      RequireIdentifier(diagnostics, classModelModel, classModelAssociation.Role1, "role");
      RequireIdentifier(diagnostics, classModelModel, classModelAssociation.Role2, "role");
    }
  }

  private static void RequireIdentifier
  (
    List<DiagnosticInfo> diagnostics,
    ClassModelModel classModelModel,
    string name,
    string kind
  )
  {
    if (CSharpNames.IsIdentifier(name))
    {
      return;
    }

    diagnostics.Add(Detail(ClassModelDiagnostics.DuplicateMemberDiagnosticDescriptor, classModelModel, kind + " '" + name + "' is not a C# identifier"));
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
    ClassModelModel classModelModel,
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
            diagnostics.Add(Detail(ClassModelDiagnostics.GeneralizationCycleDiagnosticDescriptor, classModelModel, "generalization cycle through '" + path[found] + "'"));
          }

          break;
        }

        path.Add(current);
        current = next;
      }
    }
  }
}
