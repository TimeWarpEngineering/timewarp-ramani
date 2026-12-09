#region Purpose
// Syntax helpers for a ClassModel chain: the receiver walk and the configure lambda.
#endregion
#region Design
// A configure argument has to be an inline lambda. A method group or a delegate builds a different
// model at run time than the generator can see, so that shape is CM010. Inside the lambda, only a
// call chain is read. A statement that is not a call chain is CM010. The caller reports a call it
// does not understand.
//
// Parameters:
// The parameter each argument from index first on binds, with the argument's index, read from the bound method so a named or a
// positional argument reads the same. When the call does not bind (a broken chain), fallback names it from
// its position and expression. A `null` literal argument is left out: it configures nothing.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal static class ClassModelSyntax
{
  public static bool TryReadConfigure
  (
    ExpressionSyntax argumentExpressionSyntax,
    List<DiagnosticInfo> diagnostics,
    string kind,
    out List<InvocationExpressionSyntax> calls
  )
  {
    calls = [];
    if (AsLambda(argumentExpressionSyntax) is not LambdaExpressionSyntax lambdaExpressionSyntax)
    {
      diagnostics.Add
      (
        DiagnosticInfo.Create
        (
          ClassModelDiagnostics.UnreadableChainDiagnosticDescriptor,
          LocationInfo.From(argumentExpressionSyntax),
          kind + " configure argument must be an inline lambda"
        )
      );
      return false;
    }

    if (lambdaExpressionSyntax.Body is BlockSyntax blockSyntax)
    {
      foreach (StatementSyntax statementSyntax in blockSyntax.Statements)
      {
        if (statementSyntax is ExpressionStatementSyntax expressionStatementSyntax
          && Unwrap(expressionStatementSyntax.Expression) is InvocationExpressionSyntax invocationExpressionSyntax)
        {
          calls.AddRange(Chain(invocationExpressionSyntax));
          continue;
        }

        diagnostics.Add
        (
          DiagnosticInfo.Create
          (
            ClassModelDiagnostics.UnreadableChainDiagnosticDescriptor,
            LocationInfo.From(statementSyntax),
            "configure lambda contains a statement the interpreter does not read"
          )
        );
      }

      return true;
    }

    if (lambdaExpressionSyntax.Body is ExpressionSyntax bodyExpressionSyntax && Unwrap(bodyExpressionSyntax) is InvocationExpressionSyntax bodyInvocationExpressionSyntax)
    {
      calls.AddRange(Chain(bodyInvocationExpressionSyntax));
      return true;
    }

    diagnostics.Add
    (
      DiagnosticInfo.Create
      (
        ClassModelDiagnostics.UnreadableChainDiagnosticDescriptor,
        LocationInfo.From(lambdaExpressionSyntax.Body),
        "configure lambda body is not a call chain"
      )
    );
    return true;
  }

  public static List<KeyValuePair<string, int>> Parameters
  (
    SemanticModel semanticModel,
    InvocationExpressionSyntax invocationExpressionSyntax,
    int first,
    Func<int, ExpressionSyntax, string> fallback,
    CancellationToken cancellationToken
  )
  {
    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(invocationExpressionSyntax, cancellationToken);
    IMethodSymbol? methodSymbol = symbolInfo.Symbol as IMethodSymbol
      ?? (symbolInfo.CandidateSymbols.Length == 1 ? symbolInfo.CandidateSymbols[0] as IMethodSymbol : null);
    List<KeyValuePair<string, int>> parameters = [];
    SeparatedSyntaxList<ArgumentSyntax> argumentSeparatedSyntaxList = invocationExpressionSyntax.ArgumentList.Arguments;
    for (int index = first; index < argumentSeparatedSyntaxList.Count; index++)
    {
      ArgumentSyntax argumentSyntax = argumentSeparatedSyntaxList[index];
      if (Unwrap(argumentSyntax.Expression).IsKind(SyntaxKind.NullLiteralExpression))
      {
        continue;
      }

      string parameter = argumentSyntax.NameColon?.Name.Identifier.ValueText
        ?? (methodSymbol is not null && index < methodSymbol.Parameters.Length ? methodSymbol.Parameters[index].Name : fallback(index, argumentSyntax.Expression));
      parameters.Add(new KeyValuePair<string, int>(parameter, index));
    }

    return parameters;
  }

  public static IEnumerable<InvocationExpressionSyntax> Chain(InvocationExpressionSyntax startInvocationExpressionSyntax)
  {
    List<InvocationExpressionSyntax> calls = [];
    ExpressionSyntax? currentExpressionSyntax = startInvocationExpressionSyntax;
    while (currentExpressionSyntax is InvocationExpressionSyntax invocationExpressionSyntax)
    {
      calls.Add(invocationExpressionSyntax);
      currentExpressionSyntax = Receiver(invocationExpressionSyntax);
    }

    calls.Reverse();
    return calls;
  }

  public static string? MethodName(InvocationExpressionSyntax invocationExpressionSyntax)
  {
    if (Unwrap(invocationExpressionSyntax.Expression) is MemberAccessExpressionSyntax memberAccessExpressionSyntax)
    {
      return memberAccessExpressionSyntax.Name.Identifier.ValueText;
    }

    return null;
  }

  private static ExpressionSyntax? Receiver(InvocationExpressionSyntax invocationExpressionSyntax)
  {
    if (Unwrap(invocationExpressionSyntax.Expression) is MemberAccessExpressionSyntax memberAccessExpressionSyntax)
    {
      return Unwrap(memberAccessExpressionSyntax.Expression);
    }

    return null;
  }

  private static ExpressionSyntax Unwrap(ExpressionSyntax expressionSyntax)
  {
    while (expressionSyntax is ParenthesizedExpressionSyntax parenthesizedExpressionSyntax)
    {
      expressionSyntax = parenthesizedExpressionSyntax.Expression;
    }

    if (expressionSyntax is PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } postfixUnaryExpressionSyntax)
    {
      return Unwrap(postfixUnaryExpressionSyntax.Operand);
    }

    return expressionSyntax;
  }

  public static LambdaExpressionSyntax? AsLambda(ExpressionSyntax expressionSyntax)
  {
    ExpressionSyntax unwrappedExpressionSyntax = Unwrap(expressionSyntax);
    return unwrappedExpressionSyntax as LambdaExpressionSyntax;
  }
}
