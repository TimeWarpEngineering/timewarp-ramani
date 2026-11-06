#region Purpose
// Reads Operation<T>(...) and its Parameter, Returns, Pre, Post and Guarded calls into the class model.
#endregion
#region Design
// Operation<T>("Name") leaves the operation open on the class until Done(). Operation<T>("Name", lambda)
// reads the lambda and closes the operation. The type argument must name the declaring class, the same
// check ClassBuilder makes at run time through IModelRecord.ClassName (CM010 otherwise).
// A Pre or Post predicate must be an inline static lambda with one parameter (Pre) or two (Post). Its
// text is pasted into the guarded wrapper, where a captured local would not exist. Every param.A.B
// member chain the body reads is kept with its location so GeneratorOperationValidator can check it
// against the model (CM012). A nested lambda that reuses the parameter name shadows it and is skipped.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal static class OperationInterpreter
{
  public static bool IsOperationCall(string? method) =>
    method is "Parameter" or "Returns" or "Pre" or "Post" or "Guarded";

  public static void ReadOperation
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
      diagnostics.Add(Unreadable(call, "Operation is outside a class"));
      return;
    }

    openClass.CloseOperation();
    string? name = ClassModelInterpreter.RequiredString(semanticModel, call, 0, location, diagnostics, cancellationToken);
    if (name is null || !CheckTypeArgument(call, openClass.Name, diagnostics))
    {
      return;
    }

    OpenOperation operation = new(name);
    if (call.ArgumentList.Arguments.Count < 2)
    {
      openClass.Operation = operation;
      return;
    }

    if (!ClassModelSyntax.TryReadConfigure(call.ArgumentList.Arguments[1].Expression, diagnostics, "Operation", out List<InvocationExpressionSyntax> calls))
    {
      return;
    }

    foreach (InvocationExpressionSyntax inner in calls)
    {
      string? method = ClassModelSyntax.MethodName(inner);
      if (IsOperationCall(method))
      {
        Apply(semanticModel, inner, method!, location, diagnostics, operation, cancellationToken);
      }
      else if (method == "Done")
      {
        diagnostics.Add(Unreadable(inner, "Done is not called inside a configure lambda"));
      }
      else
      {
        diagnostics.Add(Unreadable(inner, "unrecognized call '" + (method ?? "?") + "' in an operation lambda"));
      }
    }

    openClass.Operations.Add(operation.ToModel());
  }

  public static void Apply
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax call,
    string method,
    LocationInfo location,
    List<DiagnosticInfo> diagnostics,
    OpenOperation? operation,
    CancellationToken cancellationToken
  )
  {
    if (operation is null)
    {
      diagnostics.Add(Unreadable(call, method + " is outside an operation"));
      return;
    }

    switch (method)
    {
      case "Parameter":
        string? name = ClassModelInterpreter.RequiredString(semanticModel, call, 0, location, diagnostics, cancellationToken);
        string? typeName = ClassModelInterpreter.RequiredString(semanticModel, call, 1, location, diagnostics, cancellationToken);
        string multiplicity = OptionalMultiplicity(semanticModel, call, 2, location, diagnostics, cancellationToken);
        if (name is not null && typeName is not null)
        {
          operation.Parameters.Add(new ClassModelParameter(name, typeName, multiplicity));
        }

        break;
      case "Returns":
        string? returnType = ClassModelInterpreter.RequiredString(semanticModel, call, 0, location, diagnostics, cancellationToken);
        if (returnType is not null)
        {
          operation.ReturnType = returnType;
          operation.ReturnMultiplicity = OptionalMultiplicity(semanticModel, call, 1, location, diagnostics, cancellationToken);
        }

        break;
      case "Guarded":
        operation.IsGuarded = true;
        break;
      default:
        ReadCondition(semanticModel, call, method, location, diagnostics, operation, cancellationToken);
        break;
    }
  }

  private static void ReadCondition
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax call,
    string kind,
    LocationInfo location,
    List<DiagnosticInfo> diagnostics,
    OpenOperation operation,
    CancellationToken cancellationToken
  )
  {
    string? name = ClassModelInterpreter.RequiredString(semanticModel, call, 0, location, diagnostics, cancellationToken);
    if (name is null)
    {
      return;
    }

    int expected = kind == "Pre" ? 1 : 2;
    if (call.ArgumentList.Arguments.Count < 2 || ClassModelSyntax.AsLambda(call.ArgumentList.Arguments[1].Expression) is not LambdaExpressionSyntax lambda)
    {
      diagnostics.Add(Unreadable(call, kind + " '" + name + "' predicate must be an inline lambda"));
      return;
    }

    if (!lambda.Modifiers.Any(SyntaxKind.StaticKeyword))
    {
      diagnostics.Add(Unreadable(lambda, kind + " '" + name + "' lambda must be static, because the generator pastes it into the record"));
      return;
    }

    List<string> parameters = Parameters(lambda);
    if (parameters.Count != expected)
    {
      string shape = expected == 1 ? "one parameter, the pre-state" : "two parameters, the pre-state and the post-state";
      diagnostics.Add(Unreadable(lambda, kind + " '" + name + "' lambda must take " + shape));
      return;
    }

    operation.Conditions.Add(new ClassModelCondition(kind, name, lambda.ToString(), References(lambda, parameters)));
  }

  private static List<string> Parameters(LambdaExpressionSyntax lambda) => lambda switch
  {
    SimpleLambdaExpressionSyntax simple => [simple.Parameter.Identifier.ValueText],
    ParenthesizedLambdaExpressionSyntax parenthesized => [.. parenthesized.ParameterList.Parameters.Select(static parameter => parameter.Identifier.ValueText)],
    _ => [],
  };

  private static EquatableArray<ClassModelMemberPath> References(LambdaExpressionSyntax lambda, List<string> parameters)
  {
    List<ClassModelMemberPath> paths = [];
    foreach (IdentifierNameSyntax identifier in lambda.Body.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>())
    {
      string name = identifier.Identifier.ValueText;
      if (!parameters.Contains(name)
        || identifier.Parent is not MemberAccessExpressionSyntax access
        || !access.IsKind(SyntaxKind.SimpleMemberAccessExpression)
        || access.Expression != identifier
        || Shadowed(identifier, lambda, name))
      {
        continue;
      }

      List<string> members = [];
      ExpressionSyntax node = identifier;
      while (node.Parent is MemberAccessExpressionSyntax parent && parent.IsKind(SyntaxKind.SimpleMemberAccessExpression) && parent.Expression == node)
      {
        members.Add(parent.Name.Identifier.ValueText);
        node = parent;
      }

      paths.Add(new ClassModelMemberPath(name, new EquatableArray<string>(members.ToImmutableArray()), LocationInfo.From(access)));
    }

    return new EquatableArray<ClassModelMemberPath>(paths.ToImmutableArray());
  }

  private static bool Shadowed(SyntaxNode identifier, LambdaExpressionSyntax root, string name)
  {
    for (SyntaxNode? node = identifier.Parent; node is not null && node != root; node = node.Parent)
    {
      if (node is LambdaExpressionSyntax nested && Parameters(nested).Contains(name))
      {
        return true;
      }
    }

    return false;
  }

  private static bool CheckTypeArgument(InvocationExpressionSyntax call, string className, List<DiagnosticInfo> diagnostics)
  {
    if (call.Expression is MemberAccessExpressionSyntax { Name: GenericNameSyntax generic } && generic.TypeArgumentList.Arguments.Count == 1)
    {
      string named = Rightmost(generic.TypeArgumentList.Arguments[0]);
      if (named == className)
      {
        return true;
      }

      diagnostics.Add(Unreadable(call, "Operation<" + named + "> on class '" + className + "' must name that class's record, Operation<" + className + ">"));
      return false;
    }

    diagnostics.Add(Unreadable(call, "Operation on class '" + className + "' needs the class's record as its type argument, Operation<" + className + ">"));
    return false;
  }

  private static string Rightmost(TypeSyntax type) => type switch
  {
    QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
    AliasQualifiedNameSyntax alias => alias.Name.Identifier.ValueText,
    SimpleNameSyntax simple => simple.Identifier.ValueText,
    _ => type.ToString(),
  };

  private static string OptionalMultiplicity
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax call,
    int index,
    LocationInfo location,
    List<DiagnosticInfo> diagnostics,
    CancellationToken cancellationToken
  )
  {
    if (call.ArgumentList.Arguments.Count <= index)
    {
      return "1";
    }

    return ClassModelInterpreter.RequiredString(semanticModel, call, index, location, diagnostics, cancellationToken) ?? "1";
  }

  private static DiagnosticInfo Unreadable(SyntaxNode node, string message) =>
    DiagnosticInfo.Create(ClassModelDiagnostics.UnreadableChain, LocationInfo.From(node), message);
}
