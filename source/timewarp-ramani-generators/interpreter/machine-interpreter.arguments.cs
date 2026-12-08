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
// member through implicit `this` is a capture (SM012). `static` lambdas pass by construction.
//
// ReadName:
// A pseudostate name: a compile-time constant string.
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

using Microsoft.CodeAnalysis.Text;

namespace TimeWarp.Ramani.Generators;

internal sealed partial class MachineInterpreter
{
  private (string Name, string Value)? ReadState(InvocationExpressionSyntax call)
  {
    if (call.ArgumentList.Arguments.Count != 1)
    {
      Unreadable(CallLocation(call), $"'{MethodName(call)}' needs exactly one state argument");
      return null;
    }

    return ReadStateExpression(call.ArgumentList.Arguments[0].Expression);
  }

  private (string Name, string Value)? ReadStateExpression(ExpressionSyntax argument)
  {
    if (SemanticModel.GetSymbolInfo(argument, CancellationToken).Symbol is IFieldSymbol { HasConstantValue: true } field
      && SymbolEqualityComparer.Default.Equals(field.ContainingType, StateType))
    {
      return (field.Name, Convert.ToString(field.ConstantValue, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty);
    }

    Unreadable
    (
      LocationInfo.From(argument),
      $"the state argument '{argument}' is not a member of {StateType.Name}; write the enum member, " +
      $"for example {StateType.Name}.{StateType.MemberNames.FirstOrDefault() ?? "Member"}"
    );
    return null;
  }

  private ActivityModel? ReadBehavior(InvocationExpressionSyntax call) =>
    ReadSingleArgument(call) is ExpressionSyntax argument ? ReadActivity(argument, ActivityRole.Behavior) : null;

  private ExpressionSyntax? ReadSingleArgument(InvocationExpressionSyntax call)
  {
    if (call.ArgumentList.Arguments.Count != 1)
    {
      Unreadable(CallLocation(call), $"'{MethodName(call)}' needs exactly one argument");
      return null;
    }

    return call.ArgumentList.Arguments[0].Expression;
  }

  private string? ReadName(InvocationExpressionSyntax call)
  {
    if (ReadSingleArgument(call) is not ExpressionSyntax argument)
    {
      return null;
    }

    if (SemanticModel.GetConstantValue(argument, CancellationToken) is { HasValue: true, Value: string name } && name.Length > 0)
    {
      return name;
    }

    Unreadable(LocationInfo.From(argument), $"the pseudostate name '{argument}' must be a non-empty compile-time constant string");
    return null;
  }

  private static string? IdentifierOf(string name)
  {
    StringBuilder identifier = new();
    bool upper = true;
    foreach (char c in name)
    {
      if (!char.IsLetterOrDigit(c))
      {
        upper = true;
        continue;
      }

      identifier.Append(upper ? char.ToUpperInvariant(c) : c);
      upper = false;
    }

    if (identifier.Length == 0)
    {
      return null;
    }

    return char.IsDigit(identifier[0]) ? "Pseudostate" + identifier : identifier.ToString();
  }

  private ActivityModel? ReadActivity(ExpressionSyntax argument, ActivityRole role) => argument switch
  {
    LambdaExpressionSyntax lambda => ReadLambda(lambda, role),
    _ => ReadMethodGroup(argument, role),
  };

  private ActivityModel? ReadLambda(LambdaExpressionSyntax lambda, ActivityRole role)
  {
    if (lambda.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword))
    {
      if (role == ActivityRole.Invariant)
      {
        ReportActivity(role, LocationInfo.From(lambda), "the invariant is an async lambda; an invariant is a synchronous Boolean condition");
      }
      else if (role == ActivityRole.Guard)
      {
        GuardError(LocationInfo.From(lambda), "the guard is an async lambda; a guard is a synchronous Boolean condition");
      }
      else if (role != ActivityRole.DoActivity)
      {
        Unreadable
        (
          LocationInfo.From(lambda),
          "the behavior is an async lambda; only a doActivity (.Do(...)) may be async. Entry, exit and effect behaviors run to " +
          "completion inside a step (UML 2.5.1 14.2.3.9.1); move long-running work into .Do(...)"
        );
      }

      if (role != ActivityRole.DoActivity)
      {
        return null;
      }
    }

    if (FindCapture(lambda) is string capture)
    {
      if (role == ActivityRole.Invariant)
      {
        ReportActivity
        (
          role,
          LocationInfo.From(lambda),
          $"the invariant lambda uses '{capture}' from outside the lambda. The generator copies an invariant into a static method " +
          "of the machine class, so it may use only its parameter (the context), static members and types; anything else is " +
          "state the machine does not own, and the invariant could not be shown to be pure"
        );
      }
      else if (role == ActivityRole.Guard)
      {
        GuardError
        (
          LocationInfo.From(lambda),
          $"the guard lambda uses '{capture}' from outside the lambda. The generator copies a guard into a static method " +
          "of the machine class, so it may use only its parameters (the context and the signal), static members and types; " +
          "anything else is state the machine does not own, and the guard could not be shown to be pure"
        );
      }
      else
      {
        Unreadable
        (
          LocationInfo.From(lambda),
          $"the behavior lambda uses '{capture}' from outside the lambda. The generator copies the lambda into a " +
          "static method of the machine class, so it may use only its parameters, static members and types."
        );
      }

      return null;
    }

    List<string> parameters = lambda switch
    {
      SimpleLambdaExpressionSyntax simple => [simple.Parameter.Identifier.Text],
      ParenthesizedLambdaExpressionSyntax parenthesized => parenthesized.ParameterList.Parameters
        .Select(static parameter => parameter.Identifier.Text)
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

    bool isAsync = lambda.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword);
    return lambda.Block is BlockSyntax block
      ? new ActivityModel(ActivityForm.Lambda, null, new EquatableArray<string>(parameters.ToImmutableArray()), block.ToString(), IsExpressionBody: false) { IsAsync = isAsync }
      : new ActivityModel(ActivityForm.Lambda, null, new EquatableArray<string>(parameters.ToImmutableArray()), lambda.ExpressionBody!.ToString(), IsExpressionBody: true) { IsAsync = isAsync };
  }

  private ActivityModel? ReadMethodGroup(ExpressionSyntax argument, ActivityRole role)
  {
    SymbolInfo info = SemanticModel.GetSymbolInfo(argument, CancellationToken);
    IMethodSymbol? method = info.Symbol as IMethodSymbol
      ?? (info.CandidateSymbols.Length == 1 ? info.CandidateSymbols[0] as IMethodSymbol : null);
    string what = role switch
    {
      ActivityRole.Guard => "guard",
      ActivityRole.Invariant => "invariant",
      ActivityRole.DoActivity => "doActivity",
      _ => "behavior",
    };

    if (method is null || method.MethodKind != MethodKind.Ordinary)
    {
      ReportActivity
      (
        role,
        LocationInfo.From(argument),
        $"the {what} '{argument}' must be a static method or a non-capturing lambda, so the generator can call it directly"
      );
      return null;
    }

    if (!method.IsStatic)
    {
      ReportActivity(role, LocationInfo.From(argument), $"the {what} '{argument}' is an instance method; use a static method or a non-capturing lambda");
      return null;
    }

    string typeArguments = method.IsGenericMethod
      ? "<" + string.Join(", ", method.TypeArguments.Select(static type => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))) + ">"
      : string.Empty;
    string name = $"{method.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}.{method.Name}{typeArguments}";
    return new ActivityModel(ActivityForm.MethodGroup, name, default, null, IsExpressionBody: false);
  }

  private string? FindCapture(LambdaExpressionSyntax lambda)
  {
    TextSpan inside = lambda.Span;
    foreach (SyntaxNode node in lambda.Body.DescendantNodesAndSelf())
    {
      switch (node)
      {
        case ThisExpressionSyntax:
          return "this";
        case BaseExpressionSyntax:
          return "base";
        case IdentifierNameSyntax identifier:
          ISymbol? symbol = SemanticModel.GetSymbolInfo(identifier, CancellationToken).Symbol;
          if (IsCapture(symbol, identifier, inside))
          {
            return identifier.Identifier.ValueText;
          }

          break;
      }
    }

    return null;
  }

  private static bool IsCapture(ISymbol? symbol, IdentifierNameSyntax identifier, TextSpan inside)
  {
    if (identifier.Parent is NameColonSyntax { Parent: ArgumentSyntax })
    {
      return false;
    }

    switch (symbol)
    {
      case ILocalSymbol or IParameterSymbol or IRangeVariableSymbol:
      case IMethodSymbol { MethodKind: MethodKind.LocalFunction }:
        return !symbol.DeclaringSyntaxReferences.Any(reference => inside.Contains(reference.Span));
      case IFieldSymbol or IPropertySymbol or IMethodSymbol or IEventSymbol when !symbol.IsStatic:
        return IsImplicitThis(identifier);
      default:
        return false;
    }
  }

  private static bool IsImplicitThis(IdentifierNameSyntax identifier) => identifier.Parent switch
  {
    MemberAccessExpressionSyntax memberAccess when memberAccess.Name == identifier => false,
    MemberBindingExpressionSyntax => false,
    AssignmentExpressionSyntax { Parent: InitializerExpressionSyntax } assignment when assignment.Left == identifier => false,
    NameColonSyntax or NameEqualsSyntax => false,
    _ => true,
  };
}
