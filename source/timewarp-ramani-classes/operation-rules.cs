#region Purpose
// DefinitionValidator's operation rules (UML 2.5.1 9.6): unique names, resolvable types, multiplicities.
#endregion
#region Design
// CM008: an operation name is unique in its class. It may not repeat another operation of the class or a
// general (Ramani has no overriding or overloading), an attribute, a role or an invariant of the class
// or a general, and its NameCore implementation method may not repeat a member either, an operation
// included, because the emitter writes NameCore beside the operation's public method. Parameter names
// and condition names are unique within the operation.
// CM009: a parameter type and a return type name a model class or enumeration, or a C# type in
// ModelTypes. Attribute types stay unchecked, as task 001 decided.
// CM001: parameter and return multiplicities are well-formed.
// The rule that pre and post read only declared members needs the lambda syntax, which a compiled
// delegate does not keep, so the generator owns it (CM012 in GeneratorOperationValidator).
#endregion

namespace TimeWarp.Ramani.Classes;

internal static class OperationRules
{
  public static void Check(ClassModelDefinition definition, List<ConformanceDiagnostic> diagnostics)
  {
    ClassHierarchy hierarchy = new(definition);
    Dictionary<string, HashSet<string>> members = Members(definition);
    foreach (ModelClass modelClass in definition.Classes)
    {
      HashSet<string> own = new(StringComparer.Ordinal);
      foreach (ModelOperation operation in modelClass.Operations)
      {
        CheckName(modelClass, operation, own, hierarchy, members, diagnostics);
        CheckSignature(modelClass, operation, hierarchy, diagnostics);
        CheckConditions(modelClass, operation, diagnostics);
      }
    }
  }

  private static void CheckName
  (
    ModelClass modelClass,
    ModelOperation operation,
    HashSet<string> own,
    ClassHierarchy hierarchy,
    Dictionary<string, HashSet<string>> members,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    string where = $"{modelClass.Name}.{operation.Name}";
    if (!own.Add(operation.Name))
    {
      diagnostics.Add(Error($"'{modelClass.Name}' declares operation '{operation.Name}' more than once. Ramani operations are not overloaded."));
      return;
    }

    foreach (string owner in hierarchy.Ancestry(modelClass.Name))
    {
      HashSet<string> names = members.GetValueOrDefault(owner) ?? [];
      if (names.Contains(operation.Name))
      {
        diagnostics.Add(Error($"operation '{where}' reuses the name of a member of '{owner}'."));
        return;
      }

      string core = operation.Name + "Core";
      if (names.Contains(core) || hierarchy.Class(owner)?.Operations.Any(other => other.Name == core) == true)
      {
        diagnostics.Add(Error($"operation '{where}' is implemented by '{operation.Name}Core', which is a member of '{owner}'."));
        return;
      }

      if (owner != modelClass.Name && hierarchy.Class(owner)?.Operations.Any(inherited => inherited.Name == operation.Name) == true)
      {
        diagnostics.Add(Error($"operation '{where}' redeclares an operation of '{owner}'. Ramani operations are not overridden."));
        return;
      }
    }
  }

  private static void CheckSignature
  (
    ModelClass modelClass,
    ModelOperation operation,
    ClassHierarchy hierarchy,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    string where = $"{modelClass.Name}.{operation.Name}";
    HashSet<string> parameterNames = new(StringComparer.Ordinal);
    foreach (OperationParameter parameter in operation.Parameters)
    {
      if (!parameterNames.Add(parameter.Name))
      {
        diagnostics.Add(Error($"operation '{where}' has more than one parameter named '{parameter.Name}'."));
      }

      RequireType(diagnostics, hierarchy, parameter.TypeName, $"parameter '{parameter.Name}' of '{where}'");
      RequireMultiplicity(diagnostics, parameter.Multiplicity, $"parameter '{parameter.Name}' of '{where}'");
    }

    if (operation.ReturnTypeName is string returnType)
    {
      RequireType(diagnostics, hierarchy, returnType, $"the return of '{where}'");
      RequireMultiplicity(diagnostics, operation.ReturnMultiplicity, $"the return of '{where}'");
    }
  }

  private static void CheckConditions(ModelClass modelClass, ModelOperation operation, List<ConformanceDiagnostic> diagnostics)
  {
    HashSet<string> names = new(StringComparer.Ordinal);
    foreach (OperationCondition condition in operation.Preconditions.Concat(operation.Postconditions))
    {
      if (!names.Add(condition.Name))
      {
        diagnostics.Add(Error($"operation '{modelClass.Name}.{operation.Name}' has more than one condition named '{condition.Name}'."));
      }
    }
  }

  private static void RequireType(List<ConformanceDiagnostic> diagnostics, ClassHierarchy hierarchy, string typeName, string owner)
  {
    string bare = ModelTypes.Bare(typeName);
    if (hierarchy.Class(bare) is not null || hierarchy.Enumeration(bare) is not null || ModelTypes.IsBuiltIn(typeName))
    {
      return;
    }

    diagnostics.Add
    (
      new ConformanceDiagnostic
      (
        "CM009",
        ConformanceSeverity.Error,
        $"CM009: {owner} has type '{typeName}', which is not a classifier of the model or a known C# type."
      )
    );
  }

  private static void RequireMultiplicity(List<ConformanceDiagnostic> diagnostics, string multiplicity, string owner)
  {
    if (Multiplicity.TryParse(multiplicity) is null)
    {
      diagnostics.Add
      (
        new ConformanceDiagnostic
        (
          "CM001",
          ConformanceSeverity.Error,
          $"CM001: '{multiplicity}' is not a multiplicity on {owner}. Use n, n..m, n..* or * (UML 2.5.1 7.5.4)."
        )
      );
    }
  }

  private static Dictionary<string, HashSet<string>> Members(ClassModelDefinition definition)
  {
    Dictionary<string, HashSet<string>> members = new(StringComparer.Ordinal);
    foreach (ModelClass modelClass in definition.Classes)
    {
      HashSet<string> names = new(StringComparer.Ordinal);
      foreach (ModelAttribute attribute in modelClass.Attributes)
      {
        names.Add(attribute.Name);
      }

      foreach (ClassInvariant invariant in modelClass.Invariants)
      {
        names.Add(invariant.Name);
      }

      members.TryAdd(modelClass.Name, names);
    }

    foreach (Association association in definition.Associations)
    {
      members.GetValueOrDefault(association.End1.TypeName)?.Add(association.End1.Role);
      members.GetValueOrDefault(association.End2.TypeName)?.Add(association.End2.Role);
    }

    return members;
  }

  private static ConformanceDiagnostic Error(string message) =>
    new("CM008", ConformanceSeverity.Error, "CM008: " + message);
}
