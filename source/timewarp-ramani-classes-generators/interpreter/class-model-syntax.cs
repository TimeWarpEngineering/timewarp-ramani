#region Purpose
// Syntax helpers for a ClassModel chain: the receiver walk and the configure lambda.
#endregion
#region Design
// A configure argument has to be an inline lambda. A method group or a delegate builds a different
// model at run time than the generator can see, so that shape is CM010. Inside the lambda, only a
// call chain is read. A statement that is not a call chain is CM010. The caller reports a call it
// does not understand.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal static class ClassModelSyntax
{
  public static bool TryReadConfigure
  (
    ExpressionSyntax argument,
    List<DiagnosticInfo> diagnostics,
    string kind,
    out List<InvocationExpressionSyntax> calls
  )
  {
    calls = [];
    if (AsLambda(argument) is not LambdaExpressionSyntax lambda)
    {
      diagnostics.Add
      (
        DiagnosticInfo.Create
        (
          ClassModelDiagnostics.UnreadableChain,
          LocationInfo.From(argument),
          kind + " configure argument must be an inline lambda"
        )
      );
      return false;
    }

    if (lambda.Body is BlockSyntax block)
    {
      foreach (StatementSyntax statement in block.Statements)
      {
        if (statement is ExpressionStatementSyntax expressionStatement
          && Unwrap(expressionStatement.Expression) is InvocationExpressionSyntax invocation)
        {
          calls.AddRange(Chain(invocation));
          continue;
        }

        diagnostics.Add
        (
          DiagnosticInfo.Create
          (
            ClassModelDiagnostics.UnreadableChain,
            LocationInfo.From(statement),
            "configure lambda contains a statement the interpreter does not read"
          )
        );
      }

      return true;
    }

    if (lambda.Body is ExpressionSyntax bodyExpression && Unwrap(bodyExpression) is InvocationExpressionSyntax body)
    {
      calls.AddRange(Chain(body));
      return true;
    }

    diagnostics.Add
    (
      DiagnosticInfo.Create
      (
        ClassModelDiagnostics.UnreadableChain,
        LocationInfo.From(lambda.Body),
        "configure lambda body is not a call chain"
      )
    );
    return true;
  }

  public static IEnumerable<InvocationExpressionSyntax> Chain(InvocationExpressionSyntax start)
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

  public static string? MethodName(InvocationExpressionSyntax invocation)
  {
    if (Unwrap(invocation.Expression) is MemberAccessExpressionSyntax member)
    {
      return member.Name.Identifier.ValueText;
    }

    return null;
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
}
