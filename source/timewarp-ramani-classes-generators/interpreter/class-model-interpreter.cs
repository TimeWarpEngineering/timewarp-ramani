#region Purpose
// Reads a ClassModel.Named(...).Build() chain into a ClassModelModel.
#endregion
#region Design
// The outer chain is one expression. Class("Name") leaves the class open until Done().
// Class("Name", lambda) reads attributes, invariants and operations from the lambda and closes the class.
// Inside a class, Done() closes an open Operation("Name") first (OperationInterpreter, task 004).
// The same split applies to Abstract and Enumeration. String arguments must be compile-time constants
// (CM010) because they become generated names and the invariant expression.
// A configure argument that is not an inline lambda, a statement in that lambda that is not a call
// chain, and a call the interpreter does not read are CM010. The hint name is the containing type
// plus the model name. Roslyn compares those names without regard to case, so an uppercase letter
// is written as an underscore plus four hex digits, the same form used for every other character
// outside lowercase letters and digits. An underscore is written as two underscores. Distinct keys
// stay distinct under that comparison: a dotted key and an underscored key cannot share a hint,
// and neither can two keys that differ only by letter case.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal static class ClassModelInterpreter
{
  public static InvocationExpressionSyntax? FindNamed(InvocationExpressionSyntax build)
  {
    foreach (InvocationExpressionSyntax call in ClassModelSyntax.Chain(build))
    {
      if (ClassModelSyntax.MethodName(call) == "Named")
      {
        return call;
      }
    }

    return null;
  }

  public static ClassModelExtraction Read
  (
    InvocationExpressionSyntax build,
    SemanticModel semanticModel,
    string namespaceName,
    string typeKey,
    string filePath,
    int position,
    LocationInfo location,
    CancellationToken cancellationToken
  )
  {
    List<DiagnosticInfo> diagnostics = [];
    List<ClassModelClass> classes = [];
    List<ClassModelEnum> enumerations = [];
    List<ClassModelAssociation> associations = [];
    List<ClassModelGeneralization> generalizations = [];
    string modelName = string.Empty;
    OpenClass? openClass = null;
    OpenEnum? openEnum = null;

    foreach (InvocationExpressionSyntax call in ClassModelSyntax.Chain(build))
    {
      string? method = ClassModelSyntax.MethodName(call);
      switch (method)
      {
        case "Named":
          modelName = RequiredString(semanticModel, call, 0, location, diagnostics, cancellationToken) ?? string.Empty;
          break;
        case "Class":
          Close(classes, enumerations, ref openClass, ref openEnum);
          ReadClass(semanticModel, call, isAbstract: false, location, diagnostics, classes, ref openClass, cancellationToken);
          break;
        case "Abstract":
          Close(classes, enumerations, ref openClass, ref openEnum);
          ReadClass(semanticModel, call, isAbstract: true, location, diagnostics, classes, ref openClass, cancellationToken);
          break;
        case "Enumeration":
          Close(classes, enumerations, ref openClass, ref openEnum);
          ReadEnumeration(semanticModel, call, location, diagnostics, enumerations, ref openEnum, cancellationToken);
          break;
        case "Attribute":
          ReadAttribute(semanticModel, call, location, diagnostics, openClass, cancellationToken);
          break;
        case "Invariant":
          ReadInvariant(semanticModel, call, location, diagnostics, openClass, cancellationToken);
          break;
        case "Literal":
          ReadLiteral(semanticModel, call, location, diagnostics, openEnum, cancellationToken);
          break;
        case "Operation":
          OperationInterpreter.ReadOperation(semanticModel, call, location, diagnostics, openClass, cancellationToken);
          break;
        case "Parameter" or "Returns" or "Pre" or "Post" or "Guarded":
          OperationInterpreter.Apply(semanticModel, call, method, location, diagnostics, openClass?.Operation, cancellationToken);
          break;
        case "Done" when openClass?.Operation is not null:
          openClass.CloseOperation();
          break;
        case "Done":
          Close(classes, enumerations, ref openClass, ref openEnum);
          break;
        case "Association":
          Close(classes, enumerations, ref openClass, ref openEnum);
          ReadAssociation(semanticModel, call, "None", location, diagnostics, associations, cancellationToken);
          break;
        case "Aggregation":
          Close(classes, enumerations, ref openClass, ref openEnum);
          ReadAssociation(semanticModel, call, "Shared", location, diagnostics, associations, cancellationToken);
          break;
        case "Composition":
          Close(classes, enumerations, ref openClass, ref openEnum);
          ReadAssociation(semanticModel, call, "Composite", location, diagnostics, associations, cancellationToken);
          break;
        case "Generalization":
          Close(classes, enumerations, ref openClass, ref openEnum);
          ReadGeneralization(semanticModel, call, location, diagnostics, generalizations, cancellationToken);
          break;
        case "Build":
          Close(classes, enumerations, ref openClass, ref openEnum);
          break;
        default:
          diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.UnreadableChain, LocationInfo.From(call), "unrecognized call '" + (method ?? "?") + "'"));
          break;
      }
    }

    if (modelName.Length == 0)
    {
      return new ClassModelExtraction(typeKey, filePath, position, null, new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutableArray()));
    }

    ClassModelModel model = new
    (
      modelName,
      namespaceName,
      Hint(typeKey, modelName),
      new EquatableArray<ClassModelClass>(classes.ToImmutableArray()),
      new EquatableArray<ClassModelEnum>(enumerations.ToImmutableArray()),
      new EquatableArray<ClassModelAssociation>(associations.ToImmutableArray()),
      new EquatableArray<ClassModelGeneralization>(generalizations.ToImmutableArray()),
      location
    );
    return new ClassModelExtraction(typeKey, filePath, position, model, new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutableArray()));
  }

  private static void ReadClass
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax call,
    bool isAbstract,
    LocationInfo location,
    List<DiagnosticInfo> diagnostics,
    List<ClassModelClass> classes,
    ref OpenClass? openClass,
    CancellationToken cancellationToken
  )
  {
    string? name = RequiredString(semanticModel, call, 0, location, diagnostics, cancellationToken);
    if (name is null)
    {
      return;
    }

    if (call.ArgumentList.Arguments.Count >= 2)
    {
      string kind = isAbstract ? "Abstract" : "Class";
      if (!ClassModelSyntax.TryReadConfigure(call.ArgumentList.Arguments[1].Expression, diagnostics, kind, out List<InvocationExpressionSyntax> calls))
      {
        return;
      }

      OpenClass drafted = new(name, isAbstract);
      foreach (InvocationExpressionSyntax inner in calls)
      {
        switch (ClassModelSyntax.MethodName(inner))
        {
          case "Attribute":
            ReadAttribute(semanticModel, inner, location, diagnostics, drafted, cancellationToken);
            break;
          case "Invariant":
            ReadInvariant(semanticModel, inner, location, diagnostics, drafted, cancellationToken);
            break;
          case "Operation":
            OperationInterpreter.ReadOperation(semanticModel, inner, location, diagnostics, drafted, cancellationToken);
            break;
          case string operationCall when OperationInterpreter.IsOperationCall(operationCall):
            OperationInterpreter.Apply(semanticModel, inner, operationCall, location, diagnostics, drafted.Operation, cancellationToken);
            break;
          case "Done" when drafted.Operation is not null:
            drafted.CloseOperation();
            break;
          case "Done":
            diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.UnreadableChain, LocationInfo.From(inner), "Done is not called inside a configure lambda"));
            break;
          default:
            diagnostics.Add
            (
              DiagnosticInfo.Create
              (
                ClassModelDiagnostics.UnreadableChain,
                LocationInfo.From(inner),
                "unrecognized call '" + (ClassModelSyntax.MethodName(inner) ?? "?") + "' in a configure lambda"
              )
            );
            break;
        }
      }

      classes.Add(drafted.ToModel());
      return;
    }

    openClass = new OpenClass(name, isAbstract);
  }

  private static void ReadEnumeration
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax call,
    LocationInfo location,
    List<DiagnosticInfo> diagnostics,
    List<ClassModelEnum> enumerations,
    ref OpenEnum? openEnum,
    CancellationToken cancellationToken
  )
  {
    string? name = RequiredString(semanticModel, call, 0, location, diagnostics, cancellationToken);
    if (name is null)
    {
      return;
    }

    if (call.ArgumentList.Arguments.Count >= 2)
    {
      if (!ClassModelSyntax.TryReadConfigure(call.ArgumentList.Arguments[1].Expression, diagnostics, "Enumeration", out List<InvocationExpressionSyntax> calls))
      {
        return;
      }

      OpenEnum drafted = new(name);
      foreach (InvocationExpressionSyntax inner in calls)
      {
        switch (ClassModelSyntax.MethodName(inner))
        {
          case "Literal":
            ReadLiteral(semanticModel, inner, location, diagnostics, drafted, cancellationToken);
            break;
          case "Done":
            diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.UnreadableChain, LocationInfo.From(inner), "Done is not called inside a configure lambda"));
            break;
          default:
            diagnostics.Add
            (
              DiagnosticInfo.Create
              (
                ClassModelDiagnostics.UnreadableChain,
                LocationInfo.From(inner),
                "unrecognized call '" + (ClassModelSyntax.MethodName(inner) ?? "?") + "' in a configure lambda"
              )
            );
            break;
        }
      }

      enumerations.Add(drafted.ToModel());
      return;
    }

    openEnum = new OpenEnum(name);
  }

  private static void ReadAttribute
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax call,
    LocationInfo location,
    List<DiagnosticInfo> diagnostics,
    OpenClass? openClass,
    CancellationToken cancellationToken
  )
  {
    if (openClass is null)
    {
      diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.UnreadableChain, LocationInfo.From(call), "Attribute is outside a class"));
      return;
    }

    string? name = RequiredString(semanticModel, call, 0, location, diagnostics, cancellationToken);
    string? typeName = RequiredString(semanticModel, call, 1, location, diagnostics, cancellationToken);
    if (name is null || typeName is null)
    {
      return;
    }

    string multiplicity = "1";
    if (call.ArgumentList.Arguments.Count >= 3)
    {
      multiplicity = RequiredString(semanticModel, call, 2, location, diagnostics, cancellationToken) ?? "1";
    }

    openClass.Attributes.Add(new ClassModelAttribute(name, typeName, multiplicity));
  }

  private static void ReadInvariant
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax call,
    LocationInfo location,
    List<DiagnosticInfo> diagnostics,
    OpenClass? openClass,
    CancellationToken cancellationToken
  )
  {
    if (openClass is null)
    {
      diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.UnreadableChain, LocationInfo.From(call), "Invariant is outside a class"));
      return;
    }

    string? name = RequiredString(semanticModel, call, 0, location, diagnostics, cancellationToken);
    string? predicate = RequiredString(semanticModel, call, 1, location, diagnostics, cancellationToken);
    if (name is null || predicate is null)
    {
      return;
    }

    openClass.Invariants.Add(new ClassModelInvariant(name, predicate));
  }

  private static void ReadLiteral
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax call,
    LocationInfo location,
    List<DiagnosticInfo> diagnostics,
    OpenEnum? openEnum,
    CancellationToken cancellationToken
  )
  {
    if (openEnum is null)
    {
      diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.UnreadableChain, LocationInfo.From(call), "Literal is outside an enumeration"));
      return;
    }

    string? name = RequiredString(semanticModel, call, 0, location, diagnostics, cancellationToken);
    if (name is not null)
    {
      openEnum.Literals.Add(name);
    }
  }

  private static void ReadAssociation
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax call,
    string kind,
    LocationInfo location,
    List<DiagnosticInfo> diagnostics,
    List<ClassModelAssociation> associations,
    CancellationToken cancellationToken
  )
  {
    string? type1 = RequiredString(semanticModel, call, 0, location, diagnostics, cancellationToken);
    string? role1 = RequiredString(semanticModel, call, 1, location, diagnostics, cancellationToken);
    string? multiplicity1 = RequiredString(semanticModel, call, 2, location, diagnostics, cancellationToken);
    string? type2 = RequiredString(semanticModel, call, 3, location, diagnostics, cancellationToken);
    string? role2 = RequiredString(semanticModel, call, 4, location, diagnostics, cancellationToken);
    string? multiplicity2 = RequiredString(semanticModel, call, 5, location, diagnostics, cancellationToken);
    if (type1 is null || role1 is null || multiplicity1 is null || type2 is null || role2 is null || multiplicity2 is null)
    {
      return;
    }

    associations.Add(new ClassModelAssociation(kind, type1, role1, multiplicity1, type2, role2, multiplicity2));
  }

  private static void ReadGeneralization
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax call,
    LocationInfo location,
    List<DiagnosticInfo> diagnostics,
    List<ClassModelGeneralization> generalizations,
    CancellationToken cancellationToken
  )
  {
    string? specific = RequiredString(semanticModel, call, 0, location, diagnostics, cancellationToken);
    string? general = RequiredString(semanticModel, call, 1, location, diagnostics, cancellationToken);
    if (specific is null || general is null)
    {
      return;
    }

    generalizations.Add(new ClassModelGeneralization(specific, general));
  }

  private static void Close
  (
    List<ClassModelClass> classes,
    List<ClassModelEnum> enumerations,
    ref OpenClass? openClass,
    ref OpenEnum? openEnum
  )
  {
    if (openClass is not null)
    {
      classes.Add(openClass.ToModel());
      openClass = null;
    }

    if (openEnum is not null)
    {
      enumerations.Add(openEnum.ToModel());
      openEnum = null;
    }
  }

  internal static string? RequiredString
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax call,
    int index,
    LocationInfo location,
    List<DiagnosticInfo> diagnostics,
    CancellationToken cancellationToken
  )
  {
    if (index >= call.ArgumentList.Arguments.Count)
    {
      diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.UnreadableChain, location, ClassModelSyntax.MethodName(call) + " is missing an argument"));
      return null;
    }

    Optional<object?> value = semanticModel.GetConstantValue(call.ArgumentList.Arguments[index].Expression, cancellationToken);
    if (value.HasValue && value.Value is string text && text.Length > 0)
    {
      return text;
    }

    diagnostics.Add
    (
      DiagnosticInfo.Create
      (
        ClassModelDiagnostics.UnreadableChain,
        LocationInfo.From(call),
        ClassModelSyntax.MethodName(call) + " argument " + (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + " must be a non-empty constant string"
      )
    );
    return null;
  }

  private static string Hint(string typeKey, string modelName)
  {
    string combined = typeKey.Length == 0 ? modelName : typeKey + "." + modelName;
    StringBuilder hint = new(combined.Length);
    foreach (char character in combined)
    {
      if (character is (>= 'a' and <= 'z') or (>= '0' and <= '9'))
      {
        hint.Append(character);
      }
      else if (character == '_')
      {
        // Two underscores cannot start a four-digit escape, so '_' stays distinct from '.' and the rest.
        hint.Append("__");
      }
      else
      {
        // Uppercase letters share this form so a case-only pair cannot collide.
        hint.Append('_');
        hint.Append(((ushort)character).ToString("X4", System.Globalization.CultureInfo.InvariantCulture));
      }
    }

    if (hint.Length == 0)
    {
      hint.Append("class-model");
    }

    hint.Append(".g.cs");
    return hint.ToString();
  }
}
