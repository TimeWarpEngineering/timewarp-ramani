#region Purpose
// DefinitionValidator's operation rules (UML 2.5.1 9.6): unique names, resolvable types, multiplicities.
#endregion
#region Design
// ClassMembers handles CM008 for operation names. An operation name is unique in its class. It may not repeat another operation of the class or a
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
  public static void Check(ClassHierarchy classHierarchy, List<ConformanceDiagnostic> diagnostics)
  {
    ClassModelDefinition classModelDefinition = classHierarchy.ClassModelDefinition;
    foreach (ModelClass modelClass in classModelDefinition.Classes)
    {
      foreach (ModelOperation modelOperation in modelClass.Operations)
      {
        CheckSignature(modelClass, modelOperation, classHierarchy, diagnostics);
        CheckConditions(modelClass, modelOperation, diagnostics);
        CheckUntyped(classModelDefinition, modelClass, modelOperation, diagnostics);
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

  private static ConformanceDiagnostic Error(string message) =>
    new("CM008", ConformanceSeverity.Error, "CM008: " + message);
}
