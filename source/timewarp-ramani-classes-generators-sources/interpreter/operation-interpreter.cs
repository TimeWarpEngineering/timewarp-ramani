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
//
// QualifyCondition:
// Work from right to left so replacements preserve the offsets of earlier names. The generated file
// has its own imports. Qualify the root of each reference and leave member selections intact. A guard
// diagnostic matters only when the operation actually emits a guard. Generated members may still be
// unbound in the input compilation, so CM012 continues to check their original syntax.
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

    openClass.RejectUnfinishedOperation();
    string? name = ClassModelInterpreter.RequiredString(semanticModel, callInvocationExpressionSyntax, "name", 0, diagnostics, cancellationToken);
    if (name is null)
    {
      return;
    }

    bool isUntyped = IsUntypedCall(callInvocationExpressionSyntax);
    ArgumentSyntax? configureArgumentSyntax = ClassModelSyntax.Argument(callInvocationExpressionSyntax, "configure", 1);
    if (isUntyped && configureArgumentSyntax is null)
    {
      diagnostics.Add(Unreadable(callInvocationExpressionSyntax, "Operation '" + name + "' on class '" + openClass.Name + "' needs a configure lambda, or the class's record as its type argument, Operation<" + openClass.Name + ">"));
      return;
    }

    if (!isUntyped && !CheckTypeArgument(callInvocationExpressionSyntax, openClass.Name, diagnostics))
    {
      return;
    }

    OpenOperation openOperation = new(name, isUntyped, LocationInfo.From(callInvocationExpressionSyntax));
    if (configureArgumentSyntax is null)
    {
      openClass.OpenOperation = openOperation;
      return;
    }

    if (!ClassModelSyntax.TryReadConfigure(configureArgumentSyntax.Expression, diagnostics, "Operation", out List<InvocationExpressionSyntax> calls))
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
        Apply(semanticModel, invocationExpressionSyntax, method!, diagnostics, openOperation, cancellationToken);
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
        string? name = ClassModelInterpreter.RequiredString(semanticModel, callInvocationExpressionSyntax, "name", 0, diagnostics, cancellationToken);
        string? typeName = ClassModelInterpreter.RequiredString(semanticModel, callInvocationExpressionSyntax, "typeName", 1, diagnostics, cancellationToken);
        ClassModelMultiplicity classModelMultiplicity = OptionalMultiplicity(semanticModel, callInvocationExpressionSyntax, 2, diagnostics, cancellationToken);
        if (name is not null && typeName is not null)
        {
          openOperation.Parameters.Add(new ClassModelParameter(name, typeName, classModelMultiplicity));
        }

        break;
      case "Returns":
        string? returnType = ClassModelInterpreter.RequiredString(semanticModel, callInvocationExpressionSyntax, "typeName", 0, diagnostics, cancellationToken);
        if (returnType is not null)
        {
          openOperation.ReturnType = returnType;
          openOperation.ReturnClassModelMultiplicity = OptionalMultiplicity(semanticModel, callInvocationExpressionSyntax, 1, diagnostics, cancellationToken);
        }

        break;
      case "Guarded":
        openOperation.IsGuarded = true;
        break;
      default:
        ReadCondition(semanticModel, callInvocationExpressionSyntax, method == "Pre" ? ClassModelConditionKind.Pre : ClassModelConditionKind.Post, diagnostics, openOperation, cancellationToken);
        break;
    }
  }

  private static void ReadCondition
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax callInvocationExpressionSyntax,
    ClassModelConditionKind classModelConditionKind,
    List<DiagnosticInfo> diagnostics,
    OpenOperation openOperation,
    CancellationToken cancellationToken
  )
  {
    string? name = ClassModelInterpreter.RequiredString(semanticModel, callInvocationExpressionSyntax, "name", 0, diagnostics, cancellationToken);
    if (name is null)
    {
      return;
    }

    int expected = classModelConditionKind == ClassModelConditionKind.Pre ? 1 : 2;
    ArgumentSyntax? predicateArgumentSyntax = ClassModelSyntax.Argument(callInvocationExpressionSyntax, "predicate", 1);
    if (predicateArgumentSyntax is null || ClassModelSyntax.AsLambda(predicateArgumentSyntax.Expression) is not LambdaExpressionSyntax lambdaExpressionSyntax)
    {
      diagnostics.Add(Unreadable((SyntaxNode?)predicateArgumentSyntax ?? callInvocationExpressionSyntax, classModelConditionKind + " '" + name + "' predicate must be an inline lambda"));
      return;
    }

    if (!lambdaExpressionSyntax.Modifiers.Any(SyntaxKind.StaticKeyword))
    {
      diagnostics.Add(Unreadable(lambdaExpressionSyntax, classModelConditionKind + " '" + name + "' lambda must be static, because the generator pastes it into the record"));
      return;
    }

    List<string> parameters = Parameters(lambdaExpressionSyntax);
    if (parameters.Count != expected)
    {
      string shape = expected == 1 ? "one parameter, the pre-state" : "two parameters, the pre-state and the post-state";
      diagnostics.Add(Unreadable(lambdaExpressionSyntax, classModelConditionKind + " '" + name + "' lambda must take " + shape));
      return;
    }

    string lambda = QualifyCondition(semanticModel, lambdaExpressionSyntax, cancellationToken, out DiagnosticInfo? guardDiagnosticInfo);
    openOperation.Conditions.Add(new ClassModelCondition(classModelConditionKind, name, lambda, guardDiagnosticInfo, References(lambdaExpressionSyntax, parameters)));
  }

  private static string QualifyCondition
  (
    SemanticModel semanticModel,
    LambdaExpressionSyntax lambdaExpressionSyntax,
    CancellationToken cancellationToken,
    out DiagnosticInfo? guardDiagnosticInfo
  )
  {
    guardDiagnosticInfo = null;
    StringBuilder lambdaStringBuilder = new(lambdaExpressionSyntax.ToString());
    foreach (SimpleNameSyntax simpleNameSyntax in lambdaExpressionSyntax.DescendantNodes().OfType<SimpleNameSyntax>().Reverse())
    {
      SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(simpleNameSyntax, cancellationToken);
      ISymbol? symbol = symbolInfo.Symbol ?? symbolInfo.CandidateSymbols.FirstOrDefault();
      if (symbol is null or IErrorTypeSymbol or IParameterSymbol or IRangeVariableSymbol
        || symbol.Locations.Any(location => location.SourceTree == lambdaExpressionSyntax.SyntaxTree && lambdaExpressionSyntax.Span.Contains(location.SourceSpan)))
      {
        continue;
      }

      if (symbol is ILocalSymbol or ITypeParameterSymbol or IMethodSymbol { MethodKind: MethodKind.LocalFunction }
        || symbol is INamedTypeSymbol { IsFileLocal: true }
        || symbol.ContainingType is { IsFileLocal: true }
        || symbol is IMethodSymbol { ReducedFrom: IMethodSymbol extensionMethodSymbol } && NeedsImport(extensionMethodSymbol, semanticModel, simpleNameSyntax, cancellationToken)
        || !semanticModel.Compilation.IsSymbolAccessibleWithin(symbol, semanticModel.Compilation.Assembly))
      {
        guardDiagnosticInfo = Unreadable(simpleNameSyntax, "generated guard cannot access '" + simpleNameSyntax + "'");
        break;
      }

      if (simpleNameSyntax.Parent is MemberAccessExpressionSyntax accessMemberAccessExpressionSyntax && accessMemberAccessExpressionSyntax.Name == simpleNameSyntax
        || simpleNameSyntax.Parent is QualifiedNameSyntax qualifiedNameSyntax && qualifiedNameSyntax.Right == simpleNameSyntax
        || simpleNameSyntax.Parent is AliasQualifiedNameSyntax or MemberBindingExpressionSyntax or NameColonSyntax)
      {
        continue;
      }

      int offset = simpleNameSyntax.SpanStart - lambdaExpressionSyntax.SpanStart;
      if (symbol is INamespaceOrTypeSymbol namespaceOrTypeSymbol)
      {
        string fullName = namespaceOrTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        if (simpleNameSyntax is GenericNameSyntax && symbol is INamedTypeSymbol namedTypeSymbol)
        {
          INamespaceOrTypeSymbol ownerNamespaceOrTypeSymbol = namedTypeSymbol.ContainingType ?? (INamespaceOrTypeSymbol)namedTypeSymbol.ContainingNamespace;
          string prefix = ownerNamespaceOrTypeSymbol is INamespaceSymbol { IsGlobalNamespace: true }
            ? "global::"
            : ownerNamespaceOrTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + ".";
          fullName = prefix + simpleNameSyntax.Identifier.Text;
        }

        lambdaStringBuilder.Remove(offset, simpleNameSyntax.Identifier.Span.Length).Insert(offset, fullName);
      }
      else if (symbol.IsStatic && symbol.ContainingType is INamedTypeSymbol containingNamedTypeSymbol)
      {
        lambdaStringBuilder.Insert(offset, containingNamedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + ".");
      }
    }

    return lambdaStringBuilder.ToString();
  }

  private static bool NeedsImport(IMethodSymbol extensionMethodSymbol, SemanticModel semanticModel, SimpleNameSyntax simpleNameSyntax, CancellationToken cancellationToken)
  {
    INamespaceSymbol namespaceSymbol = extensionMethodSymbol.ContainingNamespace;
    if (namespaceSymbol.IsGlobalNamespace || namespaceSymbol.ToDisplayString() is "System" or "System.Linq" or "System.Collections.Generic" or "TimeWarp.Ramani.Classes")
    {
      return false;
    }

    for (INamespaceSymbol? currentNamespaceSymbol = semanticModel.GetEnclosingSymbol(simpleNameSyntax.SpanStart, cancellationToken)?.ContainingNamespace;
      currentNamespaceSymbol is not null; currentNamespaceSymbol = currentNamespaceSymbol.ContainingNamespace)
    {
      if (SymbolEqualityComparer.Default.Equals(namespaceSymbol, currentNamespaceSymbol))
      {
        return false;
      }
    }

    return !semanticModel.GetImportScopes(simpleNameSyntax.SpanStart, cancellationToken)
      .SelectMany(static importScope => importScope.Imports)
      .Any(importedNamespaceOrType => (SymbolEqualityComparer.Default.Equals(importedNamespaceOrType.NamespaceOrType, namespaceSymbol)
        || SymbolEqualityComparer.Default.Equals(importedNamespaceOrType.NamespaceOrType, extensionMethodSymbol.ContainingType))
        && importedNamespaceOrType.DeclaringSyntaxReference?.GetSyntax(cancellationToken) is UsingDirectiveSyntax { GlobalKeyword.RawKind: (int)SyntaxKind.GlobalKeyword });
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

      diagnostics.Add(Unreadable(genericNameSyntax.TypeArgumentList.Arguments[0], "Operation<" + named + "> on class '" + className + "' must name that class's record, Operation<" + className + ">"));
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

  private static ClassModelMultiplicity OptionalMultiplicity
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax callInvocationExpressionSyntax,
    int index,
    List<DiagnosticInfo> diagnostics,
    CancellationToken cancellationToken
  )
  {
    if (ClassModelSyntax.Argument(callInvocationExpressionSyntax, "multiplicity", index) is null)
    {
      return ClassModelMultiplicity.OneClassModelMultiplicity;
    }

    return ClassModelMultiplicity.Parse(ClassModelInterpreter.RequiredString(semanticModel, callInvocationExpressionSyntax, "multiplicity", index, diagnostics, cancellationToken) ?? "1");
  }

  private static DiagnosticInfo Unreadable(SyntaxNode syntaxNode, string message) =>
    DiagnosticInfo.Create(ClassModelDiagnostics.UnreadableChainDiagnosticDescriptor, LocationInfo.From(syntaxNode), message);
}
