#region Purpose
// Reads the compile-time arguments of builder calls: states, names, behaviors (method groups and
// lambdas) and activities, with the lambda capture check.
#endregion
#region Design
// Arguments must be readable at compile time:
// - states: an enum member of TState (`TaskPhase.Backlog`), via IFieldSymbol.ConstantValue;
// - behaviors: a static method group or a non-capturing, non-async lambda (see ActivityModel);
// - guards: the same two forms, else SM013 (the draft's "guard not static or
//   non-capturing"): the generator copies a guard into a static method, so a guard that captures
//   or reads an instance could see state the machine does not own, and its purity could not be
//   reasoned about;
// - the machine name and pseudostate names: compile-time constants.
// Otherwise SM012. The run-time builder's own rules (duplicate state or pseudostate name, second
// Initial, undeclared target, missing or second target, second guard, second Entry/Exit/Effect,
// second Else on a pseudostate, a choice or junction with no incoming or outgoing transition)
// become SM023, so the author learns at compile time what Build() would throw at run time.
//
// Capture check for lambdas: the generated behavior is a private static method of the machine
// class, so a lambda body may use only its own parameters and locals, static members, and types.
// A reference to an outer local or parameter, a local function, `this`/`base`, or an instance
// member through implicit `this` is a capture (SM012). File-local types are inaccessible in the generated file.
//
// ReadName, ReadConstantName:
// Both require a non-empty compile-time constant string. The what argument names the kind of name in SM012.
//
// IdentifierOf:
// "pr-state" -> "PrState"; null when the name has no letter or digit.
//
// ReadLambda:
// Two or more `_` parameters are discards in a lambda but duplicate names in a method.
//
// IsCapture:
// A named argument (`ParkChild(ctx, blocked: true)`) names the callee's parameter; it reads nothing.
//
// IsImplicitThis:
// An instance member named without a receiver (`Count`, `Run()`) binds through implicit `this`.
// `x.Count`, `x?.Count` and `new X { Count = 1 }` name a member of another object.
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed partial class MachineInterpreter
{
  private (string Name, string Value)? ReadState(InvocationExpressionSyntax callInvocationExpressionSyntax)
  {
    if (callInvocationExpressionSyntax.ArgumentList.Arguments.Count != 1)
    {
      Unreadable(CallLocation(callInvocationExpressionSyntax), $"'{MethodName(callInvocationExpressionSyntax)}' needs exactly one state argument");
      return null;
    }

    return ReadStateExpression(callInvocationExpressionSyntax.ArgumentList.Arguments[0].Expression);
  }

  private (string Name, string Value)? ReadStateExpression(ExpressionSyntax argumentExpressionSyntax)
  {
    if (SemanticModel.GetSymbolInfo(argumentExpressionSyntax, CancellationToken).Symbol is IFieldSymbol { HasConstantValue: true } fieldSymbol
      && SymbolEqualityComparer.Default.Equals(fieldSymbol.ContainingType, StateTypeNamedTypeSymbol))
    {
      return (fieldSymbol.Name, Convert.ToString(fieldSymbol.ConstantValue, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty);
    }

    Unreadable
    (
      LocationInfo.From(argumentExpressionSyntax),
      $"the state argument '{argumentExpressionSyntax}' is not a member of {StateTypeNamedTypeSymbol.Name}; write the enum member, " +
      $"for example {StateTypeNamedTypeSymbol.Name}.{StateTypeNamedTypeSymbol.MemberNames.FirstOrDefault() ?? "Member"}"
    );
    return null;
  }

  private ActivityModel? ReadBehavior(InvocationExpressionSyntax callInvocationExpressionSyntax) =>
    ReadSingleArgument(callInvocationExpressionSyntax) is ExpressionSyntax argumentExpressionSyntax ? ReadActivity(argumentExpressionSyntax, ActivityRole.Behavior) : null;

  private ExpressionSyntax? ReadSingleArgument(InvocationExpressionSyntax callInvocationExpressionSyntax)
  {
    if (callInvocationExpressionSyntax.ArgumentList.Arguments.Count != 1)
    {
      Unreadable(CallLocation(callInvocationExpressionSyntax), $"'{MethodName(callInvocationExpressionSyntax)}' needs exactly one argument");
      return null;
    }

    return callInvocationExpressionSyntax.ArgumentList.Arguments[0].Expression;
  }

  private string? ReadName(InvocationExpressionSyntax callInvocationExpressionSyntax, string what = "pseudostate name") =>
    ReadSingleArgument(callInvocationExpressionSyntax) is ExpressionSyntax argumentExpressionSyntax
      ? ReadConstantName(argumentExpressionSyntax, what)
      : null;

  private string? ReadConstantName(ExpressionSyntax argumentExpressionSyntax, string what)
  {
    if (SemanticModel.GetConstantValue(argumentExpressionSyntax, CancellationToken) is { HasValue: true, Value: string name } && name.Length > 0)
    {
      return name;
    }

    Unreadable(LocationInfo.From(argumentExpressionSyntax), $"the {what} '{argumentExpressionSyntax}' must be a non-empty compile-time constant string");
    return null;
  }

  private static string? IdentifierOf(string name)
  {
    StringBuilder identifierStringBuilder = new();
    bool upper = true;
    foreach (char c in name)
    {
      if (!char.IsLetterOrDigit(c))
      {
        upper = true;
        continue;
      }

      identifierStringBuilder.Append(upper ? char.ToUpperInvariant(c) : c);
      upper = false;
    }

    if (identifierStringBuilder.Length == 0)
    {
      return null;
    }

    return char.IsDigit(identifierStringBuilder[0]) ? "Pseudostate" + identifierStringBuilder : identifierStringBuilder.ToString();
  }

  private ActivityModel? ReadActivity(ExpressionSyntax argumentExpressionSyntax, ActivityRole activityRole) => argumentExpressionSyntax switch
  {
    LambdaExpressionSyntax lambdaExpressionSyntax => ReadLambda(lambdaExpressionSyntax, activityRole),
    _ => ReadMethodGroup(argumentExpressionSyntax, activityRole),
  };

  private ActivityModel? ReadLambda(LambdaExpressionSyntax lambdaExpressionSyntax, ActivityRole activityRole)
  {
    if (lambdaExpressionSyntax.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword))
    {
      if (activityRole == ActivityRole.Invariant)
      {
        ReportActivity(activityRole, LocationInfo.From(lambdaExpressionSyntax), "the invariant is an async lambda; an invariant is a synchronous Boolean condition");
      }
      else if (activityRole == ActivityRole.Guard)
      {
        GuardError(LocationInfo.From(lambdaExpressionSyntax), "the guard is an async lambda; a guard is a synchronous Boolean condition");
      }
      else if (activityRole != ActivityRole.DoActivity)
      {
        Unreadable
        (
          LocationInfo.From(lambdaExpressionSyntax),
          "the behavior is an async lambda; only a doActivity (.Do(...)) may be async. Entry, exit and effect behaviors run to " +
          "completion inside a step (UML 2.5.1 14.2.3.9.1); move long-running work into .Do(...)"
        );
      }

      if (activityRole != ActivityRole.DoActivity)
      {
        return null;
      }
    }

    string? capture = FindCapture(lambdaExpressionSyntax, out bool usesFileLocalType);
    if (usesFileLocalType)
    {
      Unreadable(LocationInfo.From(lambdaExpressionSyntax), "the lambda uses a file-local type inaccessible to generated code");
      return null;
    }

    if (capture is not null)
    {
      if (activityRole == ActivityRole.Invariant)
      {
        ReportActivity
        (
          activityRole,
          LocationInfo.From(lambdaExpressionSyntax),
          $"the invariant lambda uses '{capture}' from outside the lambda. The generator copies an invariant into a static method " +
          "of the machine class, so it may use only its parameter (the context), static members and types; anything else is " +
          "state the machine does not own, and the invariant could not be shown to be pure"
        );
      }
      else if (activityRole == ActivityRole.Guard)
      {
        GuardError
        (
          LocationInfo.From(lambdaExpressionSyntax),
          $"the guard lambda uses '{capture}' from outside the lambda. The generator copies a guard into a static method " +
          "of the machine class, so it may use only its parameters (the context and the signal), static members and types; " +
          "anything else is state the machine does not own, and the guard could not be shown to be pure"
        );
      }
      else
      {
        Unreadable
        (
          LocationInfo.From(lambdaExpressionSyntax),
          $"the behavior lambda uses '{capture}' from outside the lambda. The generator copies the lambda into a " +
          "static method of the machine class, so it may use only its parameters, static members and types."
        );
      }

      return null;
    }

    List<string> parameters = lambdaExpressionSyntax switch
    {
      SimpleLambdaExpressionSyntax simpleLambdaExpressionSyntax => [simpleLambdaExpressionSyntax.Parameter.Identifier.Text],
      ParenthesizedLambdaExpressionSyntax parenthesizedLambdaExpressionSyntax => parenthesizedLambdaExpressionSyntax.ParameterList.Parameters
        .Select(static parameterSyntax => parameterSyntax.Identifier.Text)
        .ToList(),
      _ => [],
    };

    if (parameters.Count(static name => name == "_") > 1)
    {
      for (int i = 0; i < parameters.Count; i++)
      {
        if (parameters[i] == "_")
        {
          parameters[i] = $"unused{i}";
        }
      }
    }

    bool isAsync = lambdaExpressionSyntax.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword);
    return lambdaExpressionSyntax.Block is BlockSyntax blockSyntax
      ? new ActivityModel(ActivityForm.Lambda, null, new EquatableArray<string>(parameters.ToImmutableArray()), blockSyntax.ToString(), IsExpressionBody: false) { IsAsync = isAsync }
      : new ActivityModel(ActivityForm.Lambda, null, new EquatableArray<string>(parameters.ToImmutableArray()), lambdaExpressionSyntax.ExpressionBody!.ToString(), IsExpressionBody: true) { IsAsync = isAsync };
  }

  private ActivityModel? ReadMethodGroup(ExpressionSyntax argumentExpressionSyntax, ActivityRole activityRole)
  {
    SymbolInfo symbolInfo = SemanticModel.GetSymbolInfo(argumentExpressionSyntax, CancellationToken);
    IMethodSymbol? methodSymbol = symbolInfo.Symbol as IMethodSymbol
      ?? (symbolInfo.CandidateSymbols.Length == 1 ? symbolInfo.CandidateSymbols[0] as IMethodSymbol : null);
    string what = activityRole switch
    {
      ActivityRole.Guard => "guard",
      ActivityRole.Invariant => "invariant",
      ActivityRole.DoActivity => "doActivity",
      _ => "behavior",
    };

    if (methodSymbol is null || methodSymbol.MethodKind != MethodKind.Ordinary)
    {
      ReportActivity
      (
        activityRole,
        LocationInfo.From(argumentExpressionSyntax),
        $"the {what} '{argumentExpressionSyntax}' must be a static method or a non-capturing lambda, so the generator can call it directly"
      );
      return null;
    }

    if (!methodSymbol.IsStatic)
    {
      ReportActivity(activityRole, LocationInfo.From(argumentExpressionSyntax), $"the {what} '{argumentExpressionSyntax}' is an instance method; use a static method or a non-capturing lambda");
      return null;
    }

    if (methodSymbol.IsAsync && methodSymbol.ReturnsVoid)
    {
      Unreadable(LocationInfo.From(argumentExpressionSyntax), $"the {what} '{argumentExpressionSyntax}' is async void and cannot run to completion inside a step");
      return null;
    }

    if (ReferencesFileLocalType(methodSymbol))
    {
      Unreadable(LocationInfo.From(argumentExpressionSyntax), $"the {what} '{argumentExpressionSyntax}' uses a file-local type inaccessible to generated code");
      return null;
    }

    string typeArguments = methodSymbol.IsGenericMethod
      ? "<" + string.Join(", ", methodSymbol.TypeArguments.Select(static typeSymbol => typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))) + ">"
      : string.Empty;
    string name = $"{methodSymbol.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}.{methodSymbol.Name}{typeArguments}";
    return new ActivityModel(ActivityForm.MethodGroup, name, default, null, IsExpressionBody: false);
  }

  private static bool ReferencesFileLocalType(ISymbol? symbol) => symbol switch
  {
    INamedTypeSymbol namedTypeSymbol => namedTypeSymbol.IsFileLocal || ReferencesFileLocalType(namedTypeSymbol.ContainingType)
      || namedTypeSymbol.TypeArguments.Any(ReferencesFileLocalType),
    IArrayTypeSymbol arrayTypeSymbol => ReferencesFileLocalType(arrayTypeSymbol.ElementType),
    IMethodSymbol methodSymbol => ReferencesFileLocalType(methodSymbol.ContainingType) || methodSymbol.TypeArguments.Any(ReferencesFileLocalType),
    ITypeParameterSymbol or null => false,
    _ => ReferencesFileLocalType(symbol.ContainingType),
  };

  private string? FindCapture(LambdaExpressionSyntax lambdaExpressionSyntax, out bool usesFileLocalType)
  {
    usesFileLocalType = false;
    TextSpan insideTextSpan = lambdaExpressionSyntax.Span;
    foreach (SyntaxNode syntaxNode in lambdaExpressionSyntax.Body.DescendantNodesAndSelf())
    {
      switch (syntaxNode)
      {
        case ThisExpressionSyntax:
          return "this";
        case BaseExpressionSyntax:
          return "base";
        case SimpleNameSyntax simpleNameSyntax:
          ISymbol? symbol = SemanticModel.GetSymbolInfo(simpleNameSyntax, CancellationToken).Symbol;
          if (ReferencesFileLocalType(symbol))
          {
            usesFileLocalType = true;
            return null;
          }

          if (IsCapture(symbol, simpleNameSyntax, insideTextSpan))
          {
            return simpleNameSyntax.Identifier.ValueText;
          }

          break;
      }
    }

    return null;
  }

  private static bool IsCapture(ISymbol? symbol, SimpleNameSyntax simpleNameSyntax, TextSpan insideTextSpan)
  {
    if (simpleNameSyntax.Parent is NameColonSyntax { Parent: ArgumentSyntax })
    {
      return false;
    }

    switch (symbol)
    {
      case ILocalSymbol or IParameterSymbol or IRangeVariableSymbol:
      case IMethodSymbol { MethodKind: MethodKind.LocalFunction }:
        return !symbol.DeclaringSyntaxReferences.Any(syntaxReference => insideTextSpan.Contains(syntaxReference.Span));
      case IFieldSymbol or IPropertySymbol or IMethodSymbol or IEventSymbol when !symbol.IsStatic:
        return IsImplicitThis(simpleNameSyntax);
      default:
        return false;
    }
  }

  private static bool IsImplicitThis(SimpleNameSyntax simpleNameSyntax) => simpleNameSyntax.Parent switch
  {
    MemberAccessExpressionSyntax memberAccessExpressionSyntax when memberAccessExpressionSyntax.Name == simpleNameSyntax => false,
    MemberAccessExpressionSyntax when IsMatchedPath(simpleNameSyntax) => false,
    MemberBindingExpressionSyntax => false,
    AssignmentExpressionSyntax { Parent: InitializerExpressionSyntax } assignmentExpressionSyntax when assignmentExpressionSyntax.Left == simpleNameSyntax => false,
    NameColonSyntax or NameEqualsSyntax => false,
    _ => true,
  };

  private static bool IsMatchedPath(SimpleNameSyntax simpleNameSyntax)
  {
    SyntaxNode pathSyntaxNode = simpleNameSyntax;
    while (pathSyntaxNode.Parent is MemberAccessExpressionSyntax memberAccessExpressionSyntax)
    {
      pathSyntaxNode = memberAccessExpressionSyntax;
    }

    return pathSyntaxNode.Parent is ExpressionColonSyntax { Parent: SubpatternSyntax };
  }
}
