#region Purpose
// Reads Operation<T>(...) and Operation(name, lambda), and their Parameter, Returns, Pre, Post and Guarded calls.
#endregion
#region Design
// Operation<T>("Name") leaves the operation open on the class until Done(). Operation<T>("Name", lambda)
// reads the lambda and closes the operation. The type argument must name the declaring class, the same
// check ClassBuilder makes at run time through IModelRecord.ClassName (CM010 otherwise).
// Operation("Name", lambda) with no type argument is an untyped operation (ClassBuilder.Operation over
// OperationSignatureBuilder). Its lambda may call only Parameter and Returns; anything else is CM010,
// though the run-time builder has no other method, so such a chain does not compile either. It has no
// form without the lambda. Whether the model allows it (CM018) is GeneratorOperationValidator's rule.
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
    InvocationExpressionSyntax callInvocationExpressionSyntax,
    LocationInfo locationInfo,
    List<DiagnosticInfo> diagnostics,
    OpenClass? openClass,
    CancellationToken cancellationToken
  )
  {
    if (openClass is null)
    {
      diagnostics.Add(Unreadable(callInvocationExpressionSyntax, "Operation is outside a class"));
      return;
    }

    openClass.CloseOperation();
    string? name = ClassModelInterpreter.RequiredString(semanticModel, callInvocationExpressionSyntax, 0, locationInfo, diagnostics, cancellationToken);
    if (name is null)
    {
      return;
    }

    bool isUntyped = IsUntypedCall(callInvocationExpressionSyntax);
    if (isUntyped && callInvocationExpressionSyntax.ArgumentList.Arguments.Count < 2)
    {
      diagnostics.Add(Unreadable(callInvocationExpressionSyntax, "Operation '" + name + "' on class '" + openClass.Name + "' needs a configure lambda, or the class's record as its type argument, Operation<" + openClass.Name + ">"));
      return;
    }

    if (!isUntyped && !CheckTypeArgument(callInvocationExpressionSyntax, openClass.Name, diagnostics))
    {
      return;
    }

    OpenOperation openOperation = new(name, isUntyped);
    if (callInvocationExpressionSyntax.ArgumentList.Arguments.Count < 2)
    {
      openClass.OpenOperation = openOperation;
      return;
    }

    if (!ClassModelSyntax.TryReadConfigure(callInvocationExpressionSyntax.ArgumentList.Arguments[1].Expression, diagnostics, "Operation", out List<InvocationExpressionSyntax> calls))
    {
      return;
    }

    foreach (InvocationExpressionSyntax invocationExpressionSyntax in calls)
    {
      string? method = ClassModelSyntax.MethodName(invocationExpressionSyntax);
      if (isUntyped && method is "Pre" or "Post" or "Guarded")
      {
        diagnostics.Add(Unreadable(invocationExpressionSyntax, method + " needs the record: untyped operation '" + openClass.Name + "." + name + "' takes only Parameter and Returns"));
      }
      else if (IsOperationCall(method))
      {
        Apply(semanticModel, invocationExpressionSyntax, method!, locationInfo, diagnostics, openOperation, cancellationToken);
      }
      else if (method == "Done")
      {
        diagnostics.Add(Unreadable(invocationExpressionSyntax, "Done is not called inside a configure lambda"));
      }
      else
      {
        diagnostics.Add(Unreadable(invocationExpressionSyntax, "unrecognized call '" + (method ?? "?") + "' in an operation lambda"));
      }
    }

    openClass.Operations.Add(openOperation.ToModel());
  }

  public static void Apply
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax callInvocationExpressionSyntax,
    string method,
    LocationInfo locationInfo,
    List<DiagnosticInfo> diagnostics,
    OpenOperation? openOperation,
    CancellationToken cancellationToken
  )
  {
    if (openOperation is null)
    {
      diagnostics.Add(Unreadable(callInvocationExpressionSyntax, method + " is outside an operation"));
      return;
    }

    switch (method)
    {
      case "Parameter":
        string? name = ClassModelInterpreter.RequiredString(semanticModel, callInvocationExpressionSyntax, 0, locationInfo, diagnostics, cancellationToken);
        string? typeName = ClassModelInterpreter.RequiredString(semanticModel, callInvocationExpressionSyntax, 1, locationInfo, diagnostics, cancellationToken);
        string multiplicity = OptionalMultiplicity(semanticModel, callInvocationExpressionSyntax, 2, locationInfo, diagnostics, cancellationToken);
        if (name is not null && typeName is not null)
        {
          openOperation.Parameters.Add(new ClassModelParameter(name, typeName, multiplicity));
        }

        break;
      case "Returns":
        string? returnType = ClassModelInterpreter.RequiredString(semanticModel, callInvocationExpressionSyntax, 0, locationInfo, diagnostics, cancellationToken);
        if (returnType is not null)
        {
          openOperation.ReturnType = returnType;
          openOperation.ReturnMultiplicity = OptionalMultiplicity(semanticModel, callInvocationExpressionSyntax, 1, locationInfo, diagnostics, cancellationToken);
        }

        break;
      case "Guarded":
        openOperation.IsGuarded = true;
        break;
      default:
        ReadCondition(semanticModel, callInvocationExpressionSyntax, method, locationInfo, diagnostics, openOperation, cancellationToken);
        break;
    }
  }

  private static void ReadCondition
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax callInvocationExpressionSyntax,
    string kind,
    LocationInfo locationInfo,
    List<DiagnosticInfo> diagnostics,
    OpenOperation openOperation,
    CancellationToken cancellationToken
  )
  {
    string? name = ClassModelInterpreter.RequiredString(semanticModel, callInvocationExpressionSyntax, 0, locationInfo, diagnostics, cancellationToken);
    if (name is null)
    {
      return;
    }

    int expected = kind == "Pre" ? 1 : 2;
    if (callInvocationExpressionSyntax.ArgumentList.Arguments.Count < 2 || ClassModelSyntax.AsLambda(callInvocationExpressionSyntax.ArgumentList.Arguments[1].Expression) is not LambdaExpressionSyntax lambdaExpressionSyntax)
    {
      diagnostics.Add(Unreadable(callInvocationExpressionSyntax, kind + " '" + name + "' predicate must be an inline lambda"));
      return;
    }

    if (!lambdaExpressionSyntax.Modifiers.Any(SyntaxKind.StaticKeyword))
    {
      diagnostics.Add(Unreadable(lambdaExpressionSyntax, kind + " '" + name + "' lambda must be static, because the generator pastes it into the record"));
      return;
    }

    List<string> parameters = Parameters(lambdaExpressionSyntax);
    if (parameters.Count != expected)
    {
      string shape = expected == 1 ? "one parameter, the pre-state" : "two parameters, the pre-state and the post-state";
      diagnostics.Add(Unreadable(lambdaExpressionSyntax, kind + " '" + name + "' lambda must take " + shape));
      return;
    }

    openOperation.Conditions.Add(new ClassModelCondition(kind, name, lambdaExpressionSyntax.ToString(), References(lambdaExpressionSyntax, parameters)));
  }

  private static List<string> Parameters(LambdaExpressionSyntax lambdaExpressionSyntax) => lambdaExpressionSyntax switch
  {
    SimpleLambdaExpressionSyntax simpleLambdaExpressionSyntax => [simpleLambdaExpressionSyntax.Parameter.Identifier.ValueText],
    ParenthesizedLambdaExpressionSyntax parenthesizedLambdaExpressionSyntax => [.. parenthesizedLambdaExpressionSyntax.ParameterList.Parameters.Select(static parameterSyntax => parameterSyntax.Identifier.ValueText)],
    _ => [],
  };

  private static EquatableArray<ClassModelMemberPath> References(LambdaExpressionSyntax lambdaExpressionSyntax, List<string> parameters)
  {
    List<ClassModelMemberPath> paths = [];
    foreach (IdentifierNameSyntax identifierNameSyntax in lambdaExpressionSyntax.Body.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>())
    {
      string name = identifierNameSyntax.Identifier.ValueText;
      if (!parameters.Contains(name)
        || identifierNameSyntax.Parent is not MemberAccessExpressionSyntax accessMemberAccessExpressionSyntax
        || !accessMemberAccessExpressionSyntax.IsKind(SyntaxKind.SimpleMemberAccessExpression)
        || accessMemberAccessExpressionSyntax.Expression != identifierNameSyntax
        || Shadowed(identifierNameSyntax, lambdaExpressionSyntax, name))
      {
        continue;
      }

      List<string> members = [];
      ExpressionSyntax expressionSyntax = identifierNameSyntax;
      while (expressionSyntax.Parent is MemberAccessExpressionSyntax parentMemberAccessExpressionSyntax && parentMemberAccessExpressionSyntax.IsKind(SyntaxKind.SimpleMemberAccessExpression) && parentMemberAccessExpressionSyntax.Expression == expressionSyntax)
      {
        members.Add(parentMemberAccessExpressionSyntax.Name.Identifier.ValueText);
        expressionSyntax = parentMemberAccessExpressionSyntax;
      }

      paths.Add(new ClassModelMemberPath(name, new EquatableArray<string>(members.ToImmutableArray()), LocationInfo.From(accessMemberAccessExpressionSyntax)));
    }

    return new EquatableArray<ClassModelMemberPath>(paths.ToImmutableArray());
  }

  private static bool Shadowed(SyntaxNode identifierSyntaxNode, LambdaExpressionSyntax rootLambdaExpressionSyntax, string name)
  {
    for (SyntaxNode? syntaxNode = identifierSyntaxNode.Parent; syntaxNode is not null && syntaxNode != rootLambdaExpressionSyntax; syntaxNode = syntaxNode.Parent)
    {
      if (syntaxNode is LambdaExpressionSyntax nestedLambdaExpressionSyntax && Parameters(nestedLambdaExpressionSyntax).Contains(name))
      {
        return true;
      }
    }

    return false;
  }

  private static bool IsUntypedCall(InvocationExpressionSyntax callInvocationExpressionSyntax) =>
    callInvocationExpressionSyntax.Expression is MemberAccessExpressionSyntax { Name: IdentifierNameSyntax };

  private static bool CheckTypeArgument(InvocationExpressionSyntax callInvocationExpressionSyntax, string className, List<DiagnosticInfo> diagnostics)
  {
    if (callInvocationExpressionSyntax.Expression is MemberAccessExpressionSyntax { Name: GenericNameSyntax genericNameSyntax } && genericNameSyntax.TypeArgumentList.Arguments.Count == 1)
    {
      string named = Rightmost(genericNameSyntax.TypeArgumentList.Arguments[0]);
      if (named == className)
      {
        return true;
      }

      diagnostics.Add(Unreadable(callInvocationExpressionSyntax, "Operation<" + named + "> on class '" + className + "' must name that class's record, Operation<" + className + ">"));
      return false;
    }

    diagnostics.Add(Unreadable(callInvocationExpressionSyntax, "Operation on class '" + className + "' needs the class's record as its type argument, Operation<" + className + ">"));
    return false;
  }

  private static string Rightmost(TypeSyntax typeSyntax) => typeSyntax switch
  {
    QualifiedNameSyntax qualifiedNameSyntax => qualifiedNameSyntax.Right.Identifier.ValueText,
    AliasQualifiedNameSyntax aliasQualifiedNameSyntax => aliasQualifiedNameSyntax.Name.Identifier.ValueText,
    SimpleNameSyntax simpleNameSyntax => simpleNameSyntax.Identifier.ValueText,
    _ => typeSyntax.ToString(),
  };

  private static string OptionalMultiplicity
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax callInvocationExpressionSyntax,
    int index,
    LocationInfo locationInfo,
    List<DiagnosticInfo> diagnostics,
    CancellationToken cancellationToken
  )
  {
    if (callInvocationExpressionSyntax.ArgumentList.Arguments.Count <= index)
    {
      return "1";
    }

    return ClassModelInterpreter.RequiredString(semanticModel, callInvocationExpressionSyntax, index, locationInfo, diagnostics, cancellationToken) ?? "1";
  }

  private static DiagnosticInfo Unreadable(SyntaxNode syntaxNode, string message) =>
    DiagnosticInfo.Create(ClassModelDiagnostics.UnreadableChainDiagnosticDescriptor, LocationInfo.From(syntaxNode), message);
}
