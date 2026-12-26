#region Purpose
// Syntax helpers for a ClassModel chain: the receiver walk and the configure lambda.
#endregion
#region Design
// A configure argument has to be an inline lambda. A method group or a delegate builds a different
// model at run time than the generator can see, so that shape is CM010. Inside the lambda, only a
// call chain is read. A statement that is not a call chain is CM010. The caller reports a call it
// does not understand.
//
// Argument:
// Resolve an explicit name first, even on an unbound chain. Only an unnamed argument can fill a
// positional slot. A named argument in that slot may belong to a different parameter.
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

  public static ArgumentSyntax? Argument(InvocationExpressionSyntax invocationExpressionSyntax, string name, int index)
  {
    SeparatedSyntaxList<ArgumentSyntax> argumentSeparatedSyntaxList = invocationExpressionSyntax.ArgumentList.Arguments;
    foreach (ArgumentSyntax argumentSyntax in argumentSeparatedSyntaxList)
    {
      if (argumentSyntax.NameColon?.Name.Identifier.ValueText == name)
      {
        return argumentSyntax;
      }
    }

    return index < argumentSeparatedSyntaxList.Count && argumentSeparatedSyntaxList[index].NameColon is null ? argumentSeparatedSyntaxList[index] : null;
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

  internal static ExpressionSyntax Unwrap(ExpressionSyntax expressionSyntax)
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
