#region Purpose
// Syntax helpers for a fluent chain: the Build calls, the calls from the root to Build, method names and spans.
#endregion
#region Design
// A chain is one expression: `Root.Named(...).A(...).B(...).Build()`. Calls walks the receivers inward from the
// last call, unwrapping parentheses and the null-forgiving `!` the way the generators' locators do, and returns
// the calls root first. The root is the innermost call, whose receiver is a type name (or, in a configure lambda,
// the lambda's parameter).
//
// CallSpan:
// From the method name to the closing parenthesis, so a call on its own line in a multi-line chain points at
// that line, not at the start of the whole chain (an invocation's span starts at its receiver).
#endregion

namespace TimeWarp.Ramani.Roslyn;

internal static class ChainSyntax
{
  public static bool IsBuildCall(SyntaxNode syntaxNode) => syntaxNode is InvocationExpressionSyntax
  {
    Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Build" },
    ArgumentList.Arguments.Count: 0,
  };

  public static List<InvocationExpressionSyntax> Calls(InvocationExpressionSyntax lastInvocationExpressionSyntax)
  {
    List<InvocationExpressionSyntax> calls = [lastInvocationExpressionSyntax];
    InvocationExpressionSyntax currentInvocationExpressionSyntax = lastInvocationExpressionSyntax;
    while (ReceiverOf(currentInvocationExpressionSyntax) is InvocationExpressionSyntax receiverInvocationExpressionSyntax)
    {
      calls.Add(receiverInvocationExpressionSyntax);
      currentInvocationExpressionSyntax = receiverInvocationExpressionSyntax;
    }

    calls.Reverse();
    return calls;
  }

  public static ExpressionSyntax? ReceiverOf(InvocationExpressionSyntax callInvocationExpressionSyntax) =>
    callInvocationExpressionSyntax.Expression is MemberAccessExpressionSyntax memberAccessExpressionSyntax
      ? Unwrap(memberAccessExpressionSyntax.Expression)
      : null;

  public static ExpressionSyntax Unwrap(ExpressionSyntax expressionSyntax)
  {
    while (true)
    {
      switch (expressionSyntax)
      {
        case ParenthesizedExpressionSyntax parenthesizedExpressionSyntax:
          expressionSyntax = parenthesizedExpressionSyntax.Expression;
          break;
        case PostfixUnaryExpressionSyntax postfixUnaryExpressionSyntax when postfixUnaryExpressionSyntax.IsKind(SyntaxKind.SuppressNullableWarningExpression):
          expressionSyntax = postfixUnaryExpressionSyntax.Operand;
          break;
        default:
          return expressionSyntax;
      }
    }
  }

  public static string MethodName(InvocationExpressionSyntax callInvocationExpressionSyntax) => callInvocationExpressionSyntax.Expression switch
  {
    MemberAccessExpressionSyntax memberAccessExpressionSyntax => memberAccessExpressionSyntax.Name.Identifier.ValueText,
    SimpleNameSyntax simpleNameSyntax => simpleNameSyntax.Identifier.ValueText,
    _ => string.Empty,
  };

  public static RamaniSourceSpan CallSpan(InvocationExpressionSyntax callInvocationExpressionSyntax)
  {
    int start = callInvocationExpressionSyntax.Expression is MemberAccessExpressionSyntax memberAccessExpressionSyntax
      ? memberAccessExpressionSyntax.Name.SpanStart
      : callInvocationExpressionSyntax.SpanStart;
    return RamaniSourceSpan.From(callInvocationExpressionSyntax.SyntaxTree, TextSpan.FromBounds(start, callInvocationExpressionSyntax.Span.End));
  }
}
