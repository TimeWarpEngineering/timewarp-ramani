#region Purpose
// Reads a ClassModel.Named(...).Build() chain into a ClassModelModel.
#endregion
#region Design
// The outer chain is one expression. Class("Name") leaves the class open until Done().
// Class("Name", lambda) reads attributes and invariants from the lambda and closes the class.
// The same split applies to Abstract and Enumeration. String arguments must be compile-time constants
// (CM010) because they become generated names and the invariant expression.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal static class ClassModelInterpreter
{
  public static InvocationExpressionSyntax? FindNamed(InvocationExpressionSyntax build)
  {
    foreach (InvocationExpressionSyntax call in Chain(build))
    {
      if (MethodName(call) == "Named")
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

    foreach (InvocationExpressionSyntax call in Chain(build))
    {
      string? method = MethodName(call);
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
      Hint(modelName),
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

    if (call.ArgumentList.Arguments.Count >= 2 && AsLambda(call.ArgumentList.Arguments[1].Expression) is LambdaExpressionSyntax lambda)
    {
      OpenClass drafted = new(name, isAbstract);
      foreach (InvocationExpressionSyntax inner in LambdaCalls(lambda))
      {
        switch (MethodName(inner))
        {
          case "Attribute":
            ReadAttribute(semanticModel, inner, location, diagnostics, drafted, cancellationToken);
            break;
          case "Invariant":
            ReadInvariant(semanticModel, inner, location, diagnostics, drafted, cancellationToken);
            break;
          case "Done":
            break;
          default:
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

    if (call.ArgumentList.Arguments.Count >= 2 && AsLambda(call.ArgumentList.Arguments[1].Expression) is LambdaExpressionSyntax lambda)
    {
      OpenEnum drafted = new(name);
      foreach (InvocationExpressionSyntax inner in LambdaCalls(lambda))
      {
        if (MethodName(inner) == "Literal")
        {
          ReadLiteral(semanticModel, inner, location, diagnostics, drafted, cancellationToken);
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

  private static string? RequiredString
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
      diagnostics.Add(DiagnosticInfo.Create(ClassModelDiagnostics.UnreadableChain, location, MethodName(call) + " is missing an argument"));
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
        MethodName(call) + " argument " + (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + " must be a non-empty constant string"
      )
    );
    return null;
  }

  private static IEnumerable<InvocationExpressionSyntax> Chain(InvocationExpressionSyntax start)
  {
    List<InvocationExpressionSyntax> calls = [];
    ExpressionSyntax? current = start;
    while (current is InvocationExpressionSyntax invocation)
    {
      calls.Add(invocation);
      current = Receiver(invocation);
    }

    calls.Reverse();
    return calls;
  }

  private static IEnumerable<InvocationExpressionSyntax> LambdaCalls(LambdaExpressionSyntax lambda)
  {
    if (lambda.Body is BlockSyntax block)
    {
      foreach (StatementSyntax statement in block.Statements)
      {
        if (statement is ExpressionStatementSyntax expressionStatement && expressionStatement.Expression is InvocationExpressionSyntax invocation)
        {
          foreach (InvocationExpressionSyntax call in Chain(invocation))
          {
            yield return call;
          }
        }
      }

      yield break;
    }

    if (lambda.Body is InvocationExpressionSyntax body)
    {
      foreach (InvocationExpressionSyntax call in Chain(body))
      {
        yield return call;
      }
    }
  }

  private static ExpressionSyntax? Receiver(InvocationExpressionSyntax invocation)
  {
    if (Unwrap(invocation.Expression) is MemberAccessExpressionSyntax member)
    {
      return Unwrap(member.Expression);
    }

    return null;
  }

  private static ExpressionSyntax Unwrap(ExpressionSyntax expression)
  {
    while (expression is ParenthesizedExpressionSyntax parenthesized)
    {
      expression = parenthesized.Expression;
    }

    if (expression is PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } postfix)
    {
      return Unwrap(postfix.Operand);
    }

    return expression;
  }

  private static LambdaExpressionSyntax? AsLambda(ExpressionSyntax expression)
  {
    ExpressionSyntax unwrapped = Unwrap(expression);
    return unwrapped as LambdaExpressionSyntax;
  }

  private static string? MethodName(InvocationExpressionSyntax invocation)
  {
    if (Unwrap(invocation.Expression) is MemberAccessExpressionSyntax member)
    {
      return member.Name.Identifier.ValueText;
    }

    return null;
  }

  private static string Hint(string modelName)
  {
    StringBuilder hint = new();
    foreach (char character in modelName)
    {
      hint.Append(character is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or (>= '0' and <= '9') ? character : '_');
    }

    if (hint.Length == 0)
    {
      hint.Append("class-model");
    }

    hint.Append(".g.cs");
    return hint.ToString();
  }
}
