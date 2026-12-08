#region Purpose
// The generator's operation rules: OperationRules' CM001, CM007, CM008 and CM009, plus CM012.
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
// CheckInheritedName:
// An operation named NameCore clashes too: the emitter writes NameCore beside it.
//
// Features:
// An invariant is a member name (CM007, CM008) but not something a lambda can read (CM012).
//
// IsSingle:
// Single when the upper bound is 1, as Multiplicity parses it: 1, 1..1, 0..1, and digit spellings such as 01.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

using TimeWarp.Ramani.Classes;

internal static class GeneratorOperationValidator
{
  public static void Validate
  (
    List<DiagnosticInfo> diagnostics,
    ClassModelModel model,
    Dictionary<string, ClassModelClass> classes,
    HashSet<string> enumerations,
    Dictionary<string, string> parent
  )
  {
    Dictionary<string, Dictionary<string, Feature>> features = Features(model, classes);
    foreach (ClassModelClass modelClass in classes.Values)
    {
      HashSet<string> own = new(StringComparer.Ordinal);
      foreach (ClassModelOperation operation in modelClass.Operations)
      {
        string where = modelClass.Name + "." + operation.Name;
        RequireIdentifier(diagnostics, model, operation.Name, "operation");
        if (!own.Add(operation.Name))
        {
          diagnostics.Add(Detail(ClassModelDiagnostics.DuplicateOperation, model, "'" + modelClass.Name + "' declares operation '" + operation.Name + "' more than once. Ramani operations are not overloaded"));
        }
        else
        {
          CheckInheritedName(diagnostics, model, modelClass.Name, operation, features, parent);
        }

        CheckSignature(diagnostics, model, operation, where, classes, enumerations);
        HashSet<string> conditionNames = new(StringComparer.Ordinal);
        foreach (ClassModelCondition condition in operation.Conditions)
        {
          RequireIdentifier(diagnostics, model, condition.Name, "condition");
          if (!conditionNames.Add(condition.Name))
          {
            diagnostics.Add(Detail(ClassModelDiagnostics.DuplicateOperation, model, "operation '" + where + "' has more than one condition named '" + condition.Name + "'"));
          }

          foreach (ClassModelMemberPath path in condition.References)
          {
            CheckPath(diagnostics, model, modelClass.Name, where, condition, path, features, classes, parent);
          }
        }
      }
    }
  }

  private static void CheckInheritedName
  (
    List<DiagnosticInfo> diagnostics,
    ClassModelModel model,
    string className,
    ClassModelOperation operation,
    Dictionary<string, Dictionary<string, Feature>> features,
    Dictionary<string, string> parent
  )
  {
    string where = className + "." + operation.Name;
    foreach (string owner in Lineage(className, parent))
    {
      if (!features.TryGetValue(owner, out Dictionary<string, Feature>? members))
      {
        continue;
      }

      if (members.TryGetValue(operation.Name, out Feature? feature) && (!feature.IsOperation || owner != className))
      {
        string detail = feature.IsOperation
          ? "operation '" + where + "' redeclares an operation of '" + owner + "'. Ramani operations are not overridden"
          : "operation '" + where + "' reuses the name of a member of '" + owner + "'";
        diagnostics.Add(Detail(ClassModelDiagnostics.DuplicateOperation, model, detail));
        return;
      }

      if (members.ContainsKey(operation.Name + "Core"))
      {
        diagnostics.Add(Detail(ClassModelDiagnostics.DuplicateOperation, model, "operation '" + where + "' is implemented by '" + operation.Name + "Core', which is a member of '" + owner + "'"));
        return;
      }
    }
  }

  private static void CheckSignature
  (
    List<DiagnosticInfo> diagnostics,
    ClassModelModel model,
    ClassModelOperation operation,
    string where,
    Dictionary<string, ClassModelClass> classes,
    HashSet<string> enumerations
  )
  {
    HashSet<string> parameterNames = new(StringComparer.Ordinal);
    foreach (ClassModelParameter parameter in operation.Parameters)
    {
      string owner = "parameter '" + parameter.Name + "' of '" + where + "'";
      RequireIdentifier(diagnostics, model, parameter.Name, "parameter");
      if (!parameterNames.Add(parameter.Name))
      {
        diagnostics.Add(Detail(ClassModelDiagnostics.DuplicateOperation, model, "operation '" + where + "' has more than one parameter named '" + parameter.Name + "'"));
      }

      RequireType(diagnostics, model, parameter.TypeName, owner, classes, enumerations);
      if (!GeneratorModelValidator.IsMultiplicity(parameter.Multiplicity))
      {
        diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.Multiplicity, model.Location, model.Name, parameter.Multiplicity, owner));
      }
    }

    if (operation.ReturnType is string returnType)
    {
      string owner = "the return of '" + where + "'";
      RequireType(diagnostics, model, returnType, owner, classes, enumerations);
      if (!GeneratorModelValidator.IsMultiplicity(operation.ReturnMultiplicity))
      {
        diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.Multiplicity, model.Location, model.Name, operation.ReturnMultiplicity, owner));
      }
    }
  }

  private static void CheckPath
  (
    List<DiagnosticInfo> diagnostics,
    ClassModelModel model,
    string className,
    string where,
    ClassModelCondition condition,
    ClassModelMemberPath path,
    Dictionary<string, Dictionary<string, Feature>> features,
    Dictionary<string, ClassModelClass> classes,
    Dictionary<string, string> parent
  )
  {
    string current = className;
    string read = path.Parameter;
    foreach (string member in path.Members)
    {
      read += "." + member;
      Feature? feature = Find(current, member, features, parent);
      if (feature is null || feature.IsInvariant)
      {
        string kind = condition.Kind == "Pre" ? "precondition" : "postcondition";
        diagnostics.Add
        (
          DiagnosticInfo.Create
          (
            ClassModelDiagnostics.UndeclaredMember,
            path.Location,
            model.Name,
            kind + " '" + condition.Name + "' of '" + where + "' reads '" + read + "', and '" + current + "' declares no attribute, role or operation '" + member + "'"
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

  private static Dictionary<string, Dictionary<string, Feature>> Features(ClassModelModel model, Dictionary<string, ClassModelClass> classes)
  {
    Dictionary<string, Dictionary<string, Feature>> features = new(StringComparer.Ordinal);
    foreach (ClassModelClass modelClass in classes.Values)
    {
      Dictionary<string, Feature> members = new(StringComparer.Ordinal);
      foreach (ClassModelAttribute attribute in modelClass.Attributes)
      {
        members[attribute.Name] = new Feature(attribute.TypeName, IsSingle(attribute.Multiplicity), IsOperation: false);
      }

      foreach (ClassModelInvariant invariant in modelClass.Invariants)
      {
        members[invariant.Name] = new Feature(null, IsSingle: false, IsOperation: false, IsInvariant: true);
      }

      foreach (ClassModelOperation operation in modelClass.Operations)
      {
        if (!members.ContainsKey(operation.Name))
        {
          members[operation.Name] = new Feature(operation.ReturnType, IsSingle(operation.ReturnMultiplicity), IsOperation: true);
        }
      }

      features[modelClass.Name] = members;
    }

    foreach (ClassModelAssociation association in model.Associations)
    {
      if (features.TryGetValue(association.Type1, out Dictionary<string, Feature>? first))
      {
        first[association.Role1] = new Feature(association.Type2, IsSingle(association.Multiplicity1), IsOperation: false);
      }

      if (features.TryGetValue(association.Type2, out Dictionary<string, Feature>? second))
      {
        second[association.Role2] = new Feature(association.Type1, IsSingle(association.Multiplicity2), IsOperation: false);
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
    ClassModelModel model,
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

    diagnostics.Add(Detail(ClassModelDiagnostics.UnresolvedType, model, owner + " has type '" + typeName + "', which is not a classifier of the model or a known C# type"));
  }

  private static void RequireIdentifier(List<DiagnosticInfo> diagnostics, ClassModelModel model, string name, string kind)
  {
    if (!CSharpNames.IsIdentifier(name))
    {
      diagnostics.Add(Detail(ClassModelDiagnostics.DuplicateMember, model, kind + " '" + name + "' is not a C# identifier"));
    }
  }

  private static DiagnosticInfo Detail(DiagnosticDescriptor descriptor, ClassModelModel model, string detail) =>
    DiagnosticInfo.Create(descriptor, model.Location, model.Name, detail);

  private sealed record Feature(string? TypeName, bool IsSingle, bool IsOperation, bool IsInvariant = false);
}
