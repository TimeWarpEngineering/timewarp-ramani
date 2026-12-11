#region Purpose
// The generator's operation rules: OperationRules' CM001, CM007, CM008, CM009 and CM018, plus CM012.
#endregion
#region Design
// CM001, CM008 and CM009 match OperationRules in TimeWarp.Ramani.Classes, with ModelTypes linked in so
// a known C# type means the same thing. A name that is not a C# identifier is CM007, like the other names.
// CM012 is generator only, because it needs the lambda syntax: each param.A.B chain a Pre or Post lambda
// reads must name a declared attribute, role or operation of the class or a general. The walk follows a
// member whose type is a model class with an upper bound of 1 (1, 1..1 or 0..1), so e.Period.IsOpen checks IsOpen on the
// period's class. It stops at a collection, an operation, an enumeration or a C# type, where the member
// belongs to C# (e.Lines.Count) and the compiler checks it.
//
// CM018 matches OperationRules: an untyped operation is legal only when the model's records are off.
//
// CheckInheritedName:
// An operation named NameCore clashes too: the emitter writes NameCore beside it.
//
// Features:
// An invariant is a member name (CM007, CM008) but not something a lambda can read (CM012). A non-navigable
// end's role is the same: it names the end, but the generated record has no property for it.
//
// IsSingle:
// Single when the upper bound is 1, as Multiplicity parses it: 1, 1..1, 0..1, and digit spellings such as 01.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal static class GeneratorOperationValidator
{
  public static void Validate
  (
    List<DiagnosticInfo> diagnostics,
    ClassModelModel classModelModel,
    Dictionary<string, ClassModelClass> classes,
    HashSet<string> enumerations,
    Dictionary<string, string> parent
  )
  {
    Dictionary<string, Dictionary<string, Feature>> features = Features(classModelModel, classes);
    foreach (ClassModelClass classModelClass in classes.Values)
    {
      HashSet<string> own = new(StringComparer.Ordinal);
      foreach (ClassModelOperation classModelOperation in classModelClass.OperationsEquatableArray)
      {
        string where = classModelClass.Name + "." + classModelOperation.Name;
        RequireIdentifier(diagnostics, classModelModel, classModelOperation.Name, "operation");
        if (!own.Add(classModelOperation.Name))
        {
          diagnostics.Add(Detail(ClassModelDiagnostics.DuplicateOperationDiagnosticDescriptor, classModelModel, "'" + classModelClass.Name + "' declares operation '" + classModelOperation.Name + "' more than once. Ramani operations are not overloaded"));
        }
        else
        {
          CheckInheritedName(diagnostics, classModelModel, classModelClass.Name, classModelOperation, features, parent);
        }

        CheckSignature(diagnostics, classModelModel, classModelOperation, where, classes, enumerations);
        if (classModelOperation.IsUntyped && classModelModel.ClassModelRecordEmission == ClassModelRecordEmission.On)
        {
          diagnostics.Add(Detail(ClassModelDiagnostics.UntypedOperationDiagnosticDescriptor, classModelModel, "operation '" + where + "' is untyped, and the model emits records. Use Operation<" + classModelClass.Name + "> or call .Records(RecordEmission.Off)"));
        }

        HashSet<string> conditionNames = new(StringComparer.Ordinal);
        foreach (ClassModelCondition classModelCondition in classModelOperation.ConditionsEquatableArray)
        {
          RequireIdentifier(diagnostics, classModelModel, classModelCondition.Name, "condition");
          if (!conditionNames.Add(classModelCondition.Name))
          {
            diagnostics.Add(Detail(ClassModelDiagnostics.DuplicateOperationDiagnosticDescriptor, classModelModel, "operation '" + where + "' has more than one condition named '" + classModelCondition.Name + "'"));
          }

          foreach (ClassModelMemberPath classModelMemberPath in classModelCondition.ReferencesEquatableArray)
          {
            CheckPath(diagnostics, classModelModel, classModelClass.Name, where, classModelCondition, classModelMemberPath, features, classes, parent);
          }
        }
      }
    }
  }

  private static void CheckInheritedName
  (
    List<DiagnosticInfo> diagnostics,
    ClassModelModel classModelModel,
    string className,
    ClassModelOperation classModelOperation,
    Dictionary<string, Dictionary<string, Feature>> features,
    Dictionary<string, string> parent
  )
  {
    string where = className + "." + classModelOperation.Name;
    foreach (string owner in Lineage(className, parent))
    {
      if (!features.TryGetValue(owner, out Dictionary<string, Feature>? members))
      {
        continue;
      }

      if (members.TryGetValue(classModelOperation.Name, out Feature? feature) && (!feature.IsOperation || owner != className))
      {
        string detail = feature.IsOperation
          ? "operation '" + where + "' redeclares an operation of '" + owner + "'. Ramani operations are not overridden"
          : "operation '" + where + "' reuses the name of a member of '" + owner + "'";
        diagnostics.Add(Detail(ClassModelDiagnostics.DuplicateOperationDiagnosticDescriptor, classModelModel, detail));
        return;
      }

      if (members.ContainsKey(classModelOperation.Name + "Core"))
      {
        diagnostics.Add(Detail(ClassModelDiagnostics.DuplicateOperationDiagnosticDescriptor, classModelModel, "operation '" + where + "' is implemented by '" + classModelOperation.Name + "Core', which is a member of '" + owner + "'"));
        return;
      }
    }
  }

  private static void CheckSignature
  (
    List<DiagnosticInfo> diagnostics,
    ClassModelModel classModelModel,
    ClassModelOperation classModelOperation,
    string where,
    Dictionary<string, ClassModelClass> classes,
    HashSet<string> enumerations
  )
  {
    HashSet<string> parameterNames = new(StringComparer.Ordinal);
    foreach (ClassModelParameter classModelParameter in classModelOperation.ParametersEquatableArray)
    {
      string owner = "parameter '" + classModelParameter.Name + "' of '" + where + "'";
      RequireIdentifier(diagnostics, classModelModel, classModelParameter.Name, "parameter");
      if (!parameterNames.Add(classModelParameter.Name))
      {
        diagnostics.Add(Detail(ClassModelDiagnostics.DuplicateOperationDiagnosticDescriptor, classModelModel, "operation '" + where + "' has more than one parameter named '" + classModelParameter.Name + "'"));
      }

      RequireType(diagnostics, classModelModel, classModelParameter.TypeName, owner, classes, enumerations);
      if (!GeneratorModelValidator.IsMultiplicity(classModelParameter.Multiplicity))
      {
        diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.MultiplicityDiagnosticDescriptor, classModelModel.LocationInfo, classModelModel.Name, classModelParameter.Multiplicity, owner));
      }
    }

    if (classModelOperation.ReturnType is string returnType)
    {
      string owner = "the return of '" + where + "'";
      RequireType(diagnostics, classModelModel, returnType, owner, classes, enumerations);
      if (!GeneratorModelValidator.IsMultiplicity(classModelOperation.ReturnMultiplicity))
      {
        diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.MultiplicityDiagnosticDescriptor, classModelModel.LocationInfo, classModelModel.Name, classModelOperation.ReturnMultiplicity, owner));
      }
    }
  }

  private static void CheckPath
  (
    List<DiagnosticInfo> diagnostics,
    ClassModelModel classModelModel,
    string className,
    string where,
    ClassModelCondition classModelCondition,
    ClassModelMemberPath classModelMemberPath,
    Dictionary<string, Dictionary<string, Feature>> features,
    Dictionary<string, ClassModelClass> classes,
    Dictionary<string, string> parent
  )
  {
    string current = className;
    string read = classModelMemberPath.Parameter;
    foreach (string member in classModelMemberPath.MembersEquatableArray)
    {
      read += "." + member;
      Feature? feature = Find(current, member, features, parent);
      if (feature is null || feature.IsInvariant || feature.IsNonNavigable)
      {
        string kind = classModelCondition.Kind == "Pre" ? "precondition" : "postcondition";
        diagnostics.Add
        (
          DiagnosticInfo.Create
          (
            ClassModelDiagnostics.UndeclaredMemberDiagnosticDescriptor,
            classModelMemberPath.LocationInfo,
            classModelModel.Name,
            kind + " '" + classModelCondition.Name + "' of '" + where + "' reads '" + read + "', and '" + current + "' declares no attribute, role or operation '" + member + "'"
              + (feature is { IsNonNavigable: true } ? ". '" + member + "' is a non-navigable end, so '" + current + "' has no property for it" : "")
          )
        );
        return;
      }

      if (feature.IsOperation || feature.TypeName is null || !feature.IsSingle || !classes.ContainsKey(ModelTypes.Bare(feature.TypeName)))
      {
        return;
      }

      current = ModelTypes.Bare(feature.TypeName);
    }
  }

  private static Feature? Find(string className, string member, Dictionary<string, Dictionary<string, Feature>> features, Dictionary<string, string> parent)
  {
    foreach (string owner in Lineage(className, parent))
    {
      if (features.TryGetValue(owner, out Dictionary<string, Feature>? members) && members.TryGetValue(member, out Feature? feature))
      {
        return feature;
      }
    }

    return null;
  }

  private static List<string> Lineage(string className, Dictionary<string, string> parent)
  {
    List<string> lineage = [];
    HashSet<string> seen = new(StringComparer.Ordinal);
    string? current = className;
    while (current is not null && seen.Add(current))
    {
      lineage.Add(current);
      current = parent.TryGetValue(current, out string? general) ? general : null;
    }

    return lineage;
  }

  private static Dictionary<string, Dictionary<string, Feature>> Features(ClassModelModel classModelModel, Dictionary<string, ClassModelClass> classes)
  {
    Dictionary<string, Dictionary<string, Feature>> features = new(StringComparer.Ordinal);
    foreach (ClassModelClass classModelClass in classes.Values)
    {
      Dictionary<string, Feature> members = new(StringComparer.Ordinal);
      foreach (ClassModelAttribute classModelAttribute in classModelClass.AttributesEquatableArray)
      {
        members[classModelAttribute.Name] = new Feature(classModelAttribute.TypeName, IsSingle(classModelAttribute.Multiplicity), IsOperation: false);
      }

      foreach (ClassModelInvariant classModelInvariant in classModelClass.InvariantsEquatableArray)
      {
        members[classModelInvariant.Name] = new Feature(null, IsSingle: false, IsOperation: false, IsInvariant: true);
      }

      foreach (ClassModelOperation classModelOperation in classModelClass.OperationsEquatableArray)
      {
        if (!members.ContainsKey(classModelOperation.Name))
        {
          members[classModelOperation.Name] = new Feature(classModelOperation.ReturnType, IsSingle(classModelOperation.ReturnMultiplicity), IsOperation: true);
        }
      }

      features[classModelClass.Name] = members;
    }

    foreach (ClassModelAssociation classModelAssociation in classModelModel.AssociationsEquatableArray)
    {
      if (features.TryGetValue(classModelAssociation.Type1, out Dictionary<string, Feature>? first))
      {
        first[classModelAssociation.Role1] = new Feature(classModelAssociation.Type2, IsSingle(classModelAssociation.Multiplicity1), IsOperation: false, IsNonNavigable: !classModelAssociation.IsNavigable1);
      }

      if (features.TryGetValue(classModelAssociation.Type2, out Dictionary<string, Feature>? second))
      {
        second[classModelAssociation.Role2] = new Feature(classModelAssociation.Type1, IsSingle(classModelAssociation.Multiplicity2), IsOperation: false, IsNonNavigable: !classModelAssociation.IsNavigable2);
      }
    }

    return features;
  }

  private static bool IsSingle(string multiplicity)
  {
    if (!GeneratorModelValidator.IsMultiplicity(multiplicity))
    {
      return false;
    }

    string trimmed = multiplicity.Trim();
    int separator = trimmed.IndexOf("..", StringComparison.Ordinal);
    string upper = separator < 0 ? trimmed : trimmed.Substring(separator + 2);
    return int.TryParse(upper, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int bound)
      && bound == 1;
  }

  private static void RequireType
  (
    List<DiagnosticInfo> diagnostics,
    ClassModelModel classModelModel,
    string typeName,
    string owner,
    Dictionary<string, ClassModelClass> classes,
    HashSet<string> enumerations
  )
  {
    string bare = ModelTypes.Bare(typeName);
    if (classes.ContainsKey(bare) || enumerations.Contains(bare) || ModelTypes.IsBuiltIn(typeName))
    {
      return;
    }

    diagnostics.Add(Detail(ClassModelDiagnostics.UnresolvedTypeDiagnosticDescriptor, classModelModel, owner + " has type '" + typeName + "', which is not a classifier of the model or a known C# type"));
  }

  private static void RequireIdentifier(List<DiagnosticInfo> diagnostics, ClassModelModel classModelModel, string name, string kind)
  {
    if (!CSharpNames.IsIdentifier(name))
    {
      diagnostics.Add(Detail(ClassModelDiagnostics.DuplicateMemberDiagnosticDescriptor, classModelModel, kind + " '" + name + "' is not a C# identifier"));
    }
  }

  private static DiagnosticInfo Detail(DiagnosticDescriptor diagnosticDescriptor, ClassModelModel classModelModel, string detail) =>
    DiagnosticInfo.Create(diagnosticDescriptor, classModelModel.LocationInfo, classModelModel.Name, detail);

  private sealed record Feature(string? TypeName, bool IsSingle, bool IsOperation, bool IsInvariant = false, bool IsNonNavigable = false);
}
