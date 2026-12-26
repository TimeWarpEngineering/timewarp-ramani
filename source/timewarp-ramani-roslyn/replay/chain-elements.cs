#region Purpose
// Collects the named elements of one chain (states, classes, actors, lifelines, packages, ...) with their spans.
#endregion
#region Design
// One rule serves every model kind, because every Ramani builder names an element by the first argument of the
// call that declares it: `.State(OrderState.Draft, ...)`, `.Class("Account", ...)`, `.Actor("Clerk")`,
// `.Lifeline("api")`, `.Package("Domain")`, `.Instance<T>("cash", ...)`. A call is an element when:
// - it sits inside the chain's expression, but is not the root call and not inside the root's arguments (the
//   class model an ObjectModel.Of or a helper there reads is that model's chain, not this one);
// - it binds to a Ramani builder method on another call or a lambda parameter. Refuse names a reason, not an element;
// - its first argument is a constant string or an enum member, whose text is the element's name.
// Missing generated records can prevent overload resolution. In that case every candidate must be a builder method.
// If later calls lose even their candidates, follow the main chain and its configure parameters only.
// Kind is the method name and the span is the call's own (ChainSyntax.CallSpan). A call that only refers to an
// element (`.Link("Accounts", "cash")`, `.Message("api", "db", ...)`) is collected too, under its own kind; a host
// that wants declarations only filters on Kind. The list is in source order.
#endregion

namespace TimeWarp.Ramani.Roslyn;

internal static class ChainElements
{
  public static List<RamaniModelElement> Collect(ChainContext chainContext)
  {
    InvocationExpressionSyntax rootInvocationExpressionSyntax = chainContext.RootInvocationExpressionSyntax;
    List<RamaniModelElement> elements = [];
    foreach (InvocationExpressionSyntax callInvocationExpressionSyntax in chainContext.BuildInvocationExpressionSyntax.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>())
    {
      chainContext.CancellationToken.ThrowIfCancellationRequested();
      if (callInvocationExpressionSyntax == rootInvocationExpressionSyntax
        || rootInvocationExpressionSyntax.ArgumentList.Span.Contains(callInvocationExpressionSyntax.Span)
        || callInvocationExpressionSyntax.ArgumentList.Arguments.Count == 0
        || !IsBuilderCall(callInvocationExpressionSyntax, chainContext))
      {
        continue;
      }

      if (Name(callInvocationExpressionSyntax.ArgumentList.Arguments[0].Expression, chainContext) is string name)
      {
        elements.Add(new RamaniModelElement(ChainSyntax.MethodName(callInvocationExpressionSyntax), name, ChainSyntax.CallSpan(callInvocationExpressionSyntax)));
      }
    }

    elements.Sort(static (leftRamaniModelElement, rightRamaniModelElement) => leftRamaniModelElement.RamaniSourceSpan.Start.CompareTo(rightRamaniModelElement.RamaniSourceSpan.Start));
    return elements;
  }

  private static bool IsBuilderCall(InvocationExpressionSyntax callInvocationExpressionSyntax, ChainContext chainContext)
  {
    SymbolInfo symbolInfo = chainContext.SemanticModel.GetSymbolInfo(callInvocationExpressionSyntax, chainContext.CancellationToken);
    if (symbolInfo.Symbol is null && symbolInfo.CandidateSymbols.IsEmpty)
    {
      return ChainSyntax.MethodName(callInvocationExpressionSyntax) != "Refuse"
        && (chainContext.Calls.Contains(callInvocationExpressionSyntax) || IsConfigureCall(callInvocationExpressionSyntax, chainContext));
    }

    if (symbolInfo.Symbol is ISymbol symbol
      ? !IsBuilderMethod(symbol)
      : !symbolInfo.CandidateSymbols.All(IsBuilderMethod))
    {
      return false;
    }

    return ChainSyntax.ReceiverOf(callInvocationExpressionSyntax) switch
    {
      InvocationExpressionSyntax => true,
      IdentifierNameSyntax identifierNameSyntax => chainContext.SemanticModel.GetSymbolInfo(identifierNameSyntax, chainContext.CancellationToken).Symbol
        is IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.AnonymousFunction } },
      _ => false,
    };
  }

  private static bool IsConfigureCall(InvocationExpressionSyntax callInvocationExpressionSyntax, ChainContext chainContext)
  {
    InvocationExpressionSyntax firstInvocationExpressionSyntax = ChainSyntax.Calls(callInvocationExpressionSyntax)[0];
    if (ChainSyntax.ReceiverOf(firstInvocationExpressionSyntax) is not IdentifierNameSyntax identifierNameSyntax
      || firstInvocationExpressionSyntax.FirstAncestorOrSelf<LambdaExpressionSyntax>() is not { } lambdaExpressionSyntax
      || lambdaExpressionSyntax.Parent is not ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax ownerInvocationExpressionSyntax })
    {
      return false;
    }

    string? parameterName = lambdaExpressionSyntax switch
    {
      SimpleLambdaExpressionSyntax simpleLambdaExpressionSyntax => simpleLambdaExpressionSyntax.Parameter.Identifier.ValueText,
      ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters: [var parameterSyntax] } => parameterSyntax.Identifier.ValueText,
      _ => null,
    };

    return identifierNameSyntax.Identifier.ValueText == parameterName
      && ChainSyntax.MethodName(ownerInvocationExpressionSyntax) is "Instance" or "Class" or "Abstract" or "Enumeration" or "Attribute" or "Operation"
        or "Association" or "Aggregation" or "Composition" or "Generalization" or "State" or "Submachine" or "Region"
        or "ViaExit" or "Alt" or "Par" or "Critical" or "Opt" or "Break" or "Loop" or "Fragment" or "Operand" or "Else" or "Also"
      && IsBuilderCall(ownerInvocationExpressionSyntax, chainContext);
  }

  private static bool IsBuilderMethod(ISymbol symbol) =>
    symbol is IMethodSymbol { IsStatic: false, IsExtensionMethod: false, Name: not "Refuse" } methodSymbol
    && methodSymbol.ContainingType.Name.EndsWith("Builder", StringComparison.Ordinal)
    && methodSymbol.ContainingAssembly.Name is "TimeWarp.Ramani" or "TimeWarp.Ramani.Classes" or "TimeWarp.Ramani.UseCases" or "TimeWarp.Ramani.Interactions" or "TimeWarp.Ramani.Packages";

  private static string? Name(ExpressionSyntax expressionSyntax, ChainContext chainContext)
  {
    ExpressionSyntax unwrappedExpressionSyntax = ChainSyntax.Unwrap(expressionSyntax);
    if (chainContext.SemanticModel.GetSymbolInfo(unwrappedExpressionSyntax, chainContext.CancellationToken).Symbol is IFieldSymbol { ContainingType.TypeKind: TypeKind.Enum } enumFieldSymbol)
    {
      return enumFieldSymbol.Name;
    }

    Optional<object?> constantOptional = chainContext.SemanticModel.GetConstantValue(unwrappedExpressionSyntax, chainContext.CancellationToken);
    return constantOptional.HasValue && constantOptional.Value is string text ? text : null;
  }
}
