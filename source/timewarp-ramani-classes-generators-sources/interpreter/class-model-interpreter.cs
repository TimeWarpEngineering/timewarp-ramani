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
// ApplyProfile<T>() and Apply(new X(...)) go to ProfileInterpreter. A second ApplyProfile<T>() of the same
// profile is CM010 and is skipped, because ClassModelBuilder.ApplyProfile throws on it. Apply in the chain
// belongs to the open class or enumeration. Association, Aggregation, Composition and Generalization read
// Apply calls from their configure lambda, the argument after the strings.
// Attribute may end with a configure lambda that calls Apply and Derived. Association, Aggregation and
// Composition may also take one lambda per end (end1 and end2, or wholeEnd and partEnd) that calls Apply
// and NonNavigable. Arguments after the strings are matched to parameters through the bound method, so
// named and positional forms read the same.
// Records(RecordEmission.X) is read from the argument's constant value (the enum's underlying integer),
// so it reads the same when a later call in the chain is unbound. A non-constant argument is CM010 and
// leaves the setting as it was. The last Records call wins, as it does in ClassModelBuilder.
//
// Hint:
// Two underscores cannot start a four-digit escape, so '_' stays distinct from '.' and the rest.
// Uppercase letters share this form so a case-only pair cannot collide.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal static partial class ClassModelInterpreter
{
  public static InvocationExpressionSyntax? FindNamed(InvocationExpressionSyntax buildInvocationExpressionSyntax)
  {
    foreach (InvocationExpressionSyntax callInvocationExpressionSyntax in ClassModelSyntax.Chain(buildInvocationExpressionSyntax))
    {
      if (ClassModelSyntax.MethodName(callInvocationExpressionSyntax) == "Named")
      {
        return callInvocationExpressionSyntax;
      }
    }

    return null;
  }

  public static ClassModelExtraction Read
  (
    InvocationExpressionSyntax buildInvocationExpressionSyntax,
    SemanticModel semanticModel,
    string namespaceName,
    string typeKey,
    string filePath,
    int position,
    LocationInfo locationInfo,
    CancellationToken cancellationToken
  )
  {
    List<DiagnosticInfo> diagnostics = [];
    List<ClassModelClass> classes = [];
    List<ClassModelEnum> enumerations = [];
    List<ClassModelAssociation> associations = [];
    List<ClassModelGeneralization> generalizations = [];
    List<ClassModelProfile> profiles = [];
    string modelName = string.Empty;
    ClassModelRecordEmission classModelRecordEmission = ClassModelRecordEmission.On;
    OpenClass? openClass = null;
    OpenEnum? openEnum = null;

    foreach (InvocationExpressionSyntax callInvocationExpressionSyntax in ClassModelSyntax.Chain(buildInvocationExpressionSyntax))
    {
      string? method = ClassModelSyntax.MethodName(callInvocationExpressionSyntax);
      switch (method)
      {
        case "Named":
          modelName = RequiredString(semanticModel, callInvocationExpressionSyntax, 0, locationInfo, diagnostics, cancellationToken) ?? string.Empty;
          break;
        case "Class":
          Close(classes, enumerations, ref openClass, ref openEnum);
          ReadClass(semanticModel, callInvocationExpressionSyntax, isAbstract: false, locationInfo, diagnostics, classes, ref openClass, cancellationToken);
          break;
        case "Abstract":
          Close(classes, enumerations, ref openClass, ref openEnum);
          ReadClass(semanticModel, callInvocationExpressionSyntax, isAbstract: true, locationInfo, diagnostics, classes, ref openClass, cancellationToken);
          break;
        case "Enumeration":
          Close(classes, enumerations, ref openClass, ref openEnum);
          ReadEnumeration(semanticModel, callInvocationExpressionSyntax, locationInfo, diagnostics, enumerations, ref openEnum, cancellationToken);
          break;
        case "Attribute":
          ReadAttribute(semanticModel, callInvocationExpressionSyntax, locationInfo, diagnostics, openClass, cancellationToken);
          break;
        case "Invariant":
          ReadInvariant(semanticModel, callInvocationExpressionSyntax, locationInfo, diagnostics, openClass, cancellationToken);
          break;
        case "Literal":
          ReadLiteral(semanticModel, callInvocationExpressionSyntax, locationInfo, diagnostics, openEnum, cancellationToken);
          break;
        case "Operation":
          OperationInterpreter.ReadOperation(semanticModel, callInvocationExpressionSyntax, locationInfo, diagnostics, openClass, cancellationToken);
          break;
        case "ApplyProfile":
          if (ProfileInterpreter.ReadProfile(semanticModel, callInvocationExpressionSyntax, diagnostics, cancellationToken) is ClassModelProfile classModelProfile)
          {
            if (profiles.Exists(profileClassModelProfile => profileClassModelProfile.TypeName == classModelProfile.TypeName))
            {
              diagnostics.Add
              (
                DiagnosticInfo.Create
                (
                  ClassModelDiagnostics.UnreadableChainDiagnosticDescriptor,
                  LocationInfo.From(callInvocationExpressionSyntax),
                  "model '" + modelName + "' already applies profile '" + classModelProfile.Name + "'. Call ApplyProfile<" + classModelProfile.TypeName + ">() once"
                )
              );
            }
            else
            {
              profiles.Add(classModelProfile);
            }
          }

          break;
        case "Records":
          classModelRecordEmission = ReadRecordEmission(semanticModel, callInvocationExpressionSyntax, locationInfo, diagnostics, classModelRecordEmission, cancellationToken);
          break;
        case "Apply":
          ReadApply(semanticModel, callInvocationExpressionSyntax, diagnostics, openClass?.OpenOperation is null ? openClass?.Stereotypes ?? openEnum?.Stereotypes : null, cancellationToken);
          break;
        case "Parameter" or "Returns" or "Pre" or "Post" or "Guarded":
          OperationInterpreter.Apply(semanticModel, callInvocationExpressionSyntax, method, locationInfo, diagnostics, openClass?.OpenOperation, cancellationToken);
          break;
        case "Done" when openClass?.OpenOperation is not null:
          openClass.CloseOperation();
          break;
        case "Done":
          Close(classes, enumerations, ref openClass, ref openEnum);
          break;
        case "Association":
          Close(classes, enumerations, ref openClass, ref openEnum);
          ReadAssociation(semanticModel, callInvocationExpressionSyntax, "None", locationInfo, diagnostics, associations, cancellationToken);
          break;
        case "Aggregation":
          Close(classes, enumerations, ref openClass, ref openEnum);
          ReadAssociation(semanticModel, callInvocationExpressionSyntax, "Shared", locationInfo, diagnostics, associations, cancellationToken);
          break;
        case "Composition":
          Close(classes, enumerations, ref openClass, ref openEnum);
          ReadAssociation(semanticModel, callInvocationExpressionSyntax, "Composite", locationInfo, diagnostics, associations, cancellationToken);
          break;
        case "Generalization":
          Close(classes, enumerations, ref openClass, ref openEnum);
          ReadGeneralization(semanticModel, callInvocationExpressionSyntax, locationInfo, diagnostics, generalizations, cancellationToken);
          break;
        case "Build":
          Close(classes, enumerations, ref openClass, ref openEnum);
          break;
        default:
          diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.UnreadableChainDiagnosticDescriptor, LocationInfo.From(callInvocationExpressionSyntax), "unrecognized call '" + (method ?? "?") + "'"));
          break;
      }
    }

    if (modelName.Length == 0)
    {
      return new ClassModelExtraction(typeKey, filePath, position, null, new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutableArray()));
    }

    ClassModelModel classModelModel = new
    (
      modelName,
      namespaceName,
      Hint(typeKey, modelName),
      new EquatableArray<ClassModelClass>(classes.ToImmutableArray()),
      new EquatableArray<ClassModelEnum>(enumerations.ToImmutableArray()),
      new EquatableArray<ClassModelAssociation>(associations.ToImmutableArray()),
      new EquatableArray<ClassModelGeneralization>(generalizations.ToImmutableArray()),
      new EquatableArray<ClassModelProfile>(profiles.ToImmutableArray()),
      classModelRecordEmission,
      locationInfo
    );
    return new ClassModelExtraction(typeKey, filePath, position, classModelModel, new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutableArray()));
  }

  private static void ReadClass
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax callInvocationExpressionSyntax,
    bool isAbstract,
    LocationInfo locationInfo,
    List<DiagnosticInfo> diagnostics,
    List<ClassModelClass> classes,
    ref OpenClass? openClass,
    CancellationToken cancellationToken
  )
  {
    string? name = RequiredString(semanticModel, callInvocationExpressionSyntax, 0, locationInfo, diagnostics, cancellationToken);
    if (name is null)
    {
      return;
    }

    if (callInvocationExpressionSyntax.ArgumentList.Arguments.Count >= 2)
    {
      string kind = isAbstract ? "Abstract" : "Class";
      if (!ClassModelSyntax.TryReadConfigure(callInvocationExpressionSyntax.ArgumentList.Arguments[1].Expression, diagnostics, kind, out List<InvocationExpressionSyntax> calls))
      {
        return;
      }

      OpenClass draftedOpenClass = new(name, isAbstract);
      foreach (InvocationExpressionSyntax invocationExpressionSyntax in calls)
      {
        switch (ClassModelSyntax.MethodName(invocationExpressionSyntax))
        {
          case "Attribute":
            ReadAttribute(semanticModel, invocationExpressionSyntax, locationInfo, diagnostics, draftedOpenClass, cancellationToken);
            break;
          case "Invariant":
            ReadInvariant(semanticModel, invocationExpressionSyntax, locationInfo, diagnostics, draftedOpenClass, cancellationToken);
            break;
          case "Operation":
            OperationInterpreter.ReadOperation(semanticModel, invocationExpressionSyntax, locationInfo, diagnostics, draftedOpenClass, cancellationToken);
            break;
          case string operationCall when OperationInterpreter.IsOperationCall(operationCall):
            OperationInterpreter.Apply(semanticModel, invocationExpressionSyntax, operationCall, locationInfo, diagnostics, draftedOpenClass.OpenOperation, cancellationToken);
            break;
          case "Apply":
            ReadApply(semanticModel, invocationExpressionSyntax, diagnostics, draftedOpenClass.OpenOperation is null ? draftedOpenClass.Stereotypes : null, cancellationToken);
            break;
          case "Done" when draftedOpenClass.OpenOperation is not null:
            draftedOpenClass.CloseOperation();
            break;
          case "Done":
            diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.UnreadableChainDiagnosticDescriptor, LocationInfo.From(invocationExpressionSyntax), "Done is not called inside a configure lambda"));
            break;
          default:
            diagnostics.Add
            (
              DiagnosticInfo.Create
              (
                ClassModelDiagnostics.UnreadableChainDiagnosticDescriptor,
                LocationInfo.From(invocationExpressionSyntax),
                "unrecognized call '" + (ClassModelSyntax.MethodName(invocationExpressionSyntax) ?? "?") + "' in a configure lambda"
              )
            );
            break;
        }
      }

      classes.Add(draftedOpenClass.ToModel());
      return;
    }

    openClass = new OpenClass(name, isAbstract);
  }

  private static void ReadEnumeration
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax callInvocationExpressionSyntax,
    LocationInfo locationInfo,
    List<DiagnosticInfo> diagnostics,
    List<ClassModelEnum> enumerations,
    ref OpenEnum? openEnum,
    CancellationToken cancellationToken
  )
  {
    string? name = RequiredString(semanticModel, callInvocationExpressionSyntax, 0, locationInfo, diagnostics, cancellationToken);
    if (name is null)
    {
      return;
    }

    if (callInvocationExpressionSyntax.ArgumentList.Arguments.Count >= 2)
    {
      if (!ClassModelSyntax.TryReadConfigure(callInvocationExpressionSyntax.ArgumentList.Arguments[1].Expression, diagnostics, "Enumeration", out List<InvocationExpressionSyntax> calls))
      {
        return;
      }

      OpenEnum draftedOpenEnum = new(name);
      foreach (InvocationExpressionSyntax invocationExpressionSyntax in calls)
      {
        switch (ClassModelSyntax.MethodName(invocationExpressionSyntax))
        {
          case "Literal":
            ReadLiteral(semanticModel, invocationExpressionSyntax, locationInfo, diagnostics, draftedOpenEnum, cancellationToken);
            break;
          case "Apply":
            ReadApply(semanticModel, invocationExpressionSyntax, diagnostics, draftedOpenEnum.Stereotypes, cancellationToken);
            break;
          case "Done":
            diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.UnreadableChainDiagnosticDescriptor, LocationInfo.From(invocationExpressionSyntax), "Done is not called inside a configure lambda"));
            break;
          default:
            diagnostics.Add
            (
              DiagnosticInfo.Create
              (
                ClassModelDiagnostics.UnreadableChainDiagnosticDescriptor,
                LocationInfo.From(invocationExpressionSyntax),
                "unrecognized call '" + (ClassModelSyntax.MethodName(invocationExpressionSyntax) ?? "?") + "' in a configure lambda"
              )
            );
            break;
        }
      }

      enumerations.Add(draftedOpenEnum.ToModel());
      return;
    }

    openEnum = new OpenEnum(name);
  }

  private static void ReadInvariant
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax callInvocationExpressionSyntax,
    LocationInfo locationInfo,
    List<DiagnosticInfo> diagnostics,
    OpenClass? openClass,
    CancellationToken cancellationToken
  )
  {
    if (openClass is null)
    {
      diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.UnreadableChainDiagnosticDescriptor, LocationInfo.From(callInvocationExpressionSyntax), "Invariant is outside a class"));
      return;
    }

    string? name = RequiredString(semanticModel, callInvocationExpressionSyntax, 0, locationInfo, diagnostics, cancellationToken);
    string? predicate = RequiredString(semanticModel, callInvocationExpressionSyntax, 1, locationInfo, diagnostics, cancellationToken);
    if (name is null || predicate is null)
    {
      return;
    }

    openClass.Invariants.Add(new ClassModelInvariant(name, predicate));
  }

  private static void ReadLiteral
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax callInvocationExpressionSyntax,
    LocationInfo locationInfo,
    List<DiagnosticInfo> diagnostics,
    OpenEnum? openEnum,
    CancellationToken cancellationToken
  )
  {
    if (openEnum is null)
    {
      diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.UnreadableChainDiagnosticDescriptor, LocationInfo.From(callInvocationExpressionSyntax), "Literal is outside an enumeration"));
      return;
    }

    string? name = RequiredString(semanticModel, callInvocationExpressionSyntax, 0, locationInfo, diagnostics, cancellationToken);
    if (name is not null)
    {
      openEnum.Literals.Add(name);
    }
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

  private static ClassModelRecordEmission ReadRecordEmission
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax callInvocationExpressionSyntax,
    LocationInfo locationInfo,
    List<DiagnosticInfo> diagnostics,
    ClassModelRecordEmission currentClassModelRecordEmission,
    CancellationToken cancellationToken
  )
  {
    if (callInvocationExpressionSyntax.ArgumentList.Arguments.Count != 1)
    {
      diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.UnreadableChainDiagnosticDescriptor, locationInfo, "Records takes one RecordEmission argument"));
      return currentClassModelRecordEmission;
    }

    ExpressionSyntax argumentExpressionSyntax = callInvocationExpressionSyntax.ArgumentList.Arguments[0].Expression;
    Optional<object?> optional = semanticModel.GetConstantValue(argumentExpressionSyntax, cancellationToken);
    if (optional.HasValue && optional.Value is int value && value is (int)ClassModelRecordEmission.On or (int)ClassModelRecordEmission.Off)
    {
      return (ClassModelRecordEmission)value;
    }

    diagnostics.Add
    (
      DiagnosticInfo.Create
      (
        ClassModelDiagnostics.UnreadableChainDiagnosticDescriptor,
        LocationInfo.From(callInvocationExpressionSyntax),
        "Records argument must be a constant RecordEmission.On or RecordEmission.Off"
      )
    );
    return currentClassModelRecordEmission;
  }

  internal static string? RequiredString
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax callInvocationExpressionSyntax,
    int index,
    LocationInfo locationInfo,
    List<DiagnosticInfo> diagnostics,
    CancellationToken cancellationToken
  )
  {
    if (index >= callInvocationExpressionSyntax.ArgumentList.Arguments.Count)
    {
      diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.UnreadableChainDiagnosticDescriptor, locationInfo, ClassModelSyntax.MethodName(callInvocationExpressionSyntax) + " is missing an argument"));
      return null;
    }

    Optional<object?> optional = semanticModel.GetConstantValue(callInvocationExpressionSyntax.ArgumentList.Arguments[index].Expression, cancellationToken);
    if (optional.HasValue && optional.Value is string text && text.Length > 0)
    {
      return text;
    }

    diagnostics.Add
    (
      DiagnosticInfo.Create
      (
        ClassModelDiagnostics.UnreadableChainDiagnosticDescriptor,
        LocationInfo.From(callInvocationExpressionSyntax),
        ClassModelSyntax.MethodName(callInvocationExpressionSyntax) + " argument " + (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + " must be a non-empty constant string"
      )
    );
    return null;
  }

  private static string Hint(string typeKey, string modelName)
  {
    string combined = typeKey.Length == 0 ? modelName : typeKey + "." + modelName;
    StringBuilder hintStringBuilder = new(combined.Length);
    foreach (char character in combined)
    {
      if (character is (>= 'a' and <= 'z') or (>= '0' and <= '9'))
      {
        hintStringBuilder.Append(character);
      }
      else if (character == '_')
      {
        hintStringBuilder.Append("__");
      }
      else
      {
        hintStringBuilder.Append('_');
        hintStringBuilder.Append(((ushort)character).ToString("X4", System.Globalization.CultureInfo.InvariantCulture));
      }
    }

    if (hintStringBuilder.Length == 0)
    {
      hintStringBuilder.Append("class-model");
    }

    hintStringBuilder.Append(".g.cs");
    return hintStringBuilder.ToString();
  }
}
