#region Purpose
// The generator's copy of DefinitionValidator, so a broken chain is not emitted.
#endregion
#region Design
// The generator cannot reference TimeWarp.Ramani.Classes (it is loaded into the compiler). The rule
// ids match DefinitionValidator. CSharpNames is the same source file, compiled into this assembly, so
// a name the runtime rejects is CM007 here and emission stops.
// CM002 checks the part-to-whole upper bound and the stricter one-composition rule.
// CM003 reports each cycle once. CM006 is a class with more than one general.
// CM007 also rejects a specific class that reuses an attribute or role name its general declares, so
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
    Dictionary<string, HashSet<string>> members = new(StringComparer.Ordinal);
    foreach (ClassModelClass classModelClass in classes.Values)
    {
      HashSet<string> names = new(StringComparer.Ordinal);
      members[classModelClass.Name] = names;
      foreach (ClassModelAttribute classModelAttribute in classModelClass.AttributesEquatableArray)
      {
        AddMember(diagnostics, classModelModel, names, classModelClass.Name, classModelAttribute.Name);
      }

      foreach (ClassModelInvariant classModelInvariant in classModelClass.InvariantsEquatableArray)
      {
        AddMember(diagnostics, classModelModel, names, classModelClass.Name, classModelInvariant.Name);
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
      if (members.TryGetValue(classModelAssociation.Type1, out HashSet<string>? first))
      {
        AddMember(diagnostics, classModelModel, first, classModelAssociation.Type1, classModelAssociation.Role1);
      }

      if (members.TryGetValue(classModelAssociation.Type2, out HashSet<string>? second))
      {
        AddMember(diagnostics, classModelModel, second, classModelAssociation.Type2, classModelAssociation.Role2);
      }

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

    foreach (ClassModelClass classModelClass in classes.Values)
    {
      IEnumerable<string> operations = classModelClass.OperationsEquatableArray.Select(static classModelOperation => classModelOperation.Name);
      foreach (string member in members[classModelClass.Name].Concat(operations))
      {
        if (CSharpNames.MemberConflict(classModelClass.Name, member, classModelClass.InvariantsEquatableArray.Length > 0) is string conflict)
        {
          diagnostics.Add(Detail(ClassModelDiagnostics.DuplicateMemberDiagnosticDescriptor, classModelModel, conflict));
        }
      }
    }

    foreach (KeyValuePair<string, int> partKeyValuePair in parts)
    {
      if (partKeyValuePair.Value > 1)
      {
        diagnostics.Add
        (
          Detail
          (
            ClassModelDiagnostics.CompositeOwnerDiagnosticDescriptor,
            classModelModel,
            "'" + partKeyValuePair.Key + "' is the part of " + partKeyValuePair.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) + " compositions. Ramani allows a part type in at most one composition, which is stricter than UML 2.5.1"
          )
        );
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
    ReportInheritedMembers(diagnostics, classModelModel, classes, parent);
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

  private static void ReportInheritedMembers
  (
    List<DiagnosticInfo> diagnostics,
    ClassModelModel classModelModel,
    Dictionary<string, ClassModelClass> classes,
    Dictionary<string, string> parent
  )
  {
    Dictionary<string, List<string>> features = new(StringComparer.Ordinal);
    foreach (ClassModelClass classModelClass in classes.Values)
    {
      List<string> names = [];
      foreach (ClassModelAttribute classModelAttribute in classModelClass.AttributesEquatableArray)
      {
        names.Add(classModelAttribute.Name);
      }

      features[classModelClass.Name] = names;
    }

    foreach (ClassModelAssociation classModelAssociation in classModelModel.AssociationsEquatableArray)
    {
      if (features.TryGetValue(classModelAssociation.Type1, out List<string>? first))
      {
        first.Add(classModelAssociation.Role1);
      }

      if (features.TryGetValue(classModelAssociation.Type2, out List<string>? second))
      {
        second.Add(classModelAssociation.Role2);
      }
    }

    foreach (KeyValuePair<string, List<string>> ownerKeyValuePair in features)
    {
      HashSet<string> reported = new(StringComparer.Ordinal);
      foreach (string member in ownerKeyValuePair.Value)
      {
        if (!reported.Add(member))
        {
          continue;
        }

        HashSet<string> seen = new(StringComparer.Ordinal) { ownerKeyValuePair.Key };
        string current = ownerKeyValuePair.Key;
        while (parent.TryGetValue(current, out string? general) && seen.Add(general))
        {
          if (features.TryGetValue(general, out List<string>? inherited) && inherited.Contains(member))
          {
            diagnostics.Add(Detail(ClassModelDiagnostics.DuplicateMemberDiagnosticDescriptor, classModelModel, "'" + ownerKeyValuePair.Key + "' redeclares '" + member + "', which it inherits from '" + general + "'. Inherited members must stay distinguishable (UML 2.5.1 7.8.10)"));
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

  private static void AddMember
  (
    List<DiagnosticInfo> diagnostics,
    ClassModelModel classModelModel,
    HashSet<string> names,
    string owner,
    string member
  )
  {
    if (!names.Add(member))
    {
      diagnostics.Add(Detail(ClassModelDiagnostics.DuplicateMemberDiagnosticDescriptor, classModelModel, "'" + owner + "' already has a member named '" + member + "'"));
    }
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
