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
// CM018: an untyped operation (ClassBuilder.Operation(name, configure)) is legal only when the model's
// records are off. A records-on model keeps Operation<T>, so the record emitter never has to choose
// between a signature written as strings and the record it generates.
// The rule that pre and post read only declared members needs the lambda syntax, which a compiled
// delegate does not keep, so the generator owns it (CM012 in GeneratorOperationValidator).
#endregion

namespace TimeWarp.Ramani.Classes;

internal static class OperationRules
{
  public static void Check(ClassModelDefinition classModelDefinition, List<ConformanceDiagnostic> diagnostics)
  {
    ClassHierarchy classHierarchy = new(classModelDefinition);
    Dictionary<string, HashSet<string>> members = Members(classModelDefinition);
    foreach (ModelClass modelClass in classModelDefinition.Classes)
    {
      HashSet<string> own = new(StringComparer.Ordinal);
      foreach (ModelOperation modelOperation in modelClass.Operations)
      {
        CheckName(modelClass, modelOperation, own, classHierarchy, members, diagnostics);
        CheckSignature(modelClass, modelOperation, classHierarchy, diagnostics);
        CheckConditions(modelClass, modelOperation, diagnostics);
        CheckUntyped(classModelDefinition, modelClass, modelOperation, diagnostics);
      }
    }
  }

  private static void CheckName
  (
    ModelClass modelClass,
    ModelOperation modelOperation,
    HashSet<string> own,
    ClassHierarchy classHierarchy,
    Dictionary<string, HashSet<string>> members,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    string where = $"{modelClass.Name}.{modelOperation.Name}";
    if (!own.Add(modelOperation.Name))
    {
      diagnostics.Add(Error($"'{modelClass.Name}' declares operation '{modelOperation.Name}' more than once. Ramani operations are not overloaded."));
      return;
    }

    foreach (string owner in classHierarchy.Ancestry(modelClass.Name))
    {
      HashSet<string> names = members.GetValueOrDefault(owner) ?? [];
      if (names.Contains(modelOperation.Name))
      {
        diagnostics.Add(Error($"operation '{where}' reuses the name of a member of '{owner}'."));
        return;
      }

      string core = modelOperation.Name + "Core";
      if (names.Contains(core) || classHierarchy.Class(owner)?.Operations.Any(otherModelOperation => otherModelOperation.Name == core) == true)
      {
        diagnostics.Add(Error($"operation '{where}' is implemented by '{modelOperation.Name}Core', which is a member of '{owner}'."));
        return;
      }

      if (owner != modelClass.Name && classHierarchy.Class(owner)?.Operations.Any(inheritedModelOperation => inheritedModelOperation.Name == modelOperation.Name) == true)
      {
        diagnostics.Add(Error($"operation '{where}' redeclares an operation of '{owner}'. Ramani operations are not overridden."));
        return;
      }
    }
  }

  private static void CheckSignature
  (
    ModelClass modelClass,
    ModelOperation modelOperation,
    ClassHierarchy classHierarchy,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    string where = $"{modelClass.Name}.{modelOperation.Name}";
    HashSet<string> parameterNames = new(StringComparer.Ordinal);
    foreach (OperationParameter operationParameter in modelOperation.Parameters)
    {
      if (!parameterNames.Add(operationParameter.Name))
      {
        diagnostics.Add(Error($"operation '{where}' has more than one parameter named '{operationParameter.Name}'."));
      }

      RequireType(diagnostics, classHierarchy, operationParameter.TypeName, $"parameter '{operationParameter.Name}' of '{where}'");
      RequireMultiplicity(diagnostics, operationParameter.Multiplicity, $"parameter '{operationParameter.Name}' of '{where}'");
    }

    if (modelOperation.ReturnTypeName is string returnType)
    {
      RequireType(diagnostics, classHierarchy, returnType, $"the return of '{where}'");
      RequireMultiplicity(diagnostics, modelOperation.ReturnMultiplicity, $"the return of '{where}'");
    }
  }

  private static void CheckConditions(ModelClass modelClass, ModelOperation modelOperation, List<ConformanceDiagnostic> diagnostics)
  {
    HashSet<string> names = new(StringComparer.Ordinal);
    foreach (OperationCondition operationCondition in modelOperation.Preconditions.Concat(modelOperation.Postconditions))
    {
      if (!names.Add(operationCondition.Name))
      {
        diagnostics.Add(Error($"operation '{modelClass.Name}.{modelOperation.Name}' has more than one condition named '{operationCondition.Name}'."));
      }
    }
  }

  private static void CheckUntyped
  (
    ClassModelDefinition classModelDefinition,
    ModelClass modelClass,
    ModelOperation modelOperation,
    List<ConformanceDiagnostic> diagnostics
  )
  {
    if (!modelOperation.IsUntyped || classModelDefinition.RecordEmission == RecordEmission.Off)
    {
      return;
    }

    diagnostics.Add
    (
      new ConformanceDiagnostic
      (
        "CM018",
        ConformanceSeverity.Error,
        $"CM018: operation '{modelClass.Name}.{modelOperation.Name}' is untyped, and model '{classModelDefinition.Name}' emits records. Use Operation<{modelClass.Name}> or call .Records(RecordEmission.Off)."
      )
    );
  }

  private static void RequireType(List<ConformanceDiagnostic> diagnostics, ClassHierarchy classHierarchy, string typeName, string owner)
  {
    string bare = ModelTypes.Bare(typeName);
    if (classHierarchy.Class(bare) is not null || classHierarchy.Enumeration(bare) is not null || ModelTypes.IsBuiltIn(typeName))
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

  private static Dictionary<string, HashSet<string>> Members(ClassModelDefinition classModelDefinition)
  {
    Dictionary<string, HashSet<string>> members = new(StringComparer.Ordinal);
    foreach (ModelClass modelClass in classModelDefinition.Classes)
    {
      HashSet<string> names = new(StringComparer.Ordinal);
      foreach (ModelAttribute modelAttribute in modelClass.Attributes)
      {
        names.Add(modelAttribute.Name);
      }

      foreach (ClassInvariant classInvariant in modelClass.Invariants)
      {
        names.Add(classInvariant.Name);
      }

      members.TryAdd(modelClass.Name, names);
    }

    foreach (Association association in classModelDefinition.Associations)
    {
      members.GetValueOrDefault(association.End1AssociationEnd.TypeName)?.Add(association.End1AssociationEnd.Role);
      members.GetValueOrDefault(association.End2AssociationEnd.TypeName)?.Add(association.End2AssociationEnd.Role);
    }

    return members;
  }

  private static ConformanceDiagnostic Error(string message) =>
    new("CM008", ConformanceSeverity.Error, "CM008: " + message);
}
