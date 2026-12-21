#region Purpose
// One argument of a chain call as the reader can know it without running code: a compile-time value, a lambda,
// an array of argumentsSeparatedSyntaxList, or an expression it cannot evaluate.
#endregion
#region Design
// Bind reads the bound IInvocationOperation, so named argumentsSeparatedSyntaxList, defaults and params arrays line up with the
// method's parameters the way the compiler lined them up. Evaluate takes a constant (GetConstantValue, which also
// folds `nameof`, const fields and string concatenation of constants), an enum member (its underlying value, and
// its name for display), a lambda, or an array or collection expression of those. Anything else is Unresolved,
// such as a call to a helper (`Ledger()`), a local, or `new DateOnly(...)`.
//
// Text:
// The argument as written, for a diagnostic or a value drawn as written.
#endregion

namespace TimeWarp.Ramani.Roslyn;

internal enum StaticArgumentKind
{
  Value,

  Lambda,

  Array,

  Unresolved,
}

internal sealed class StaticArgument
{
  private StaticArgument(StaticArgumentKind staticArgumentKind, ExpressionSyntax? expressionSyntax)
  {
    StaticArgumentKind = staticArgumentKind;
    ExpressionSyntax = expressionSyntax;
  }

  public StaticArgumentKind StaticArgumentKind { get; }

  public ExpressionSyntax? ExpressionSyntax { get; }

  public object? Value { get; private init; }

  public string? EnumMemberName { get; private init; }

  public IReadOnlyList<StaticArgument> Items { get; private init; } = [];

  public string Text => ExpressionSyntax?.ToString() ?? (Value?.ToString() ?? "null");

  public static StaticArgument[] Bind(IInvocationOperation invocationOperation, SemanticModel semanticModel, CancellationToken cancellationToken)
  {
    StaticArgument[] staticArguments = new StaticArgument[invocationOperation.TargetMethod.Parameters.Length];
    foreach (IArgumentOperation argumentOperation in invocationOperation.Arguments)
    {
      if (argumentOperation.Parameter is not IParameterSymbol parameterSymbol)
      {
        continue;
      }

      staticArguments[parameterSymbol.Ordinal] = argumentOperation.ArgumentKind switch
      {
        ArgumentKind.DefaultValue => FromValue(argumentOperation.Value.ConstantValue.HasValue ? argumentOperation.Value.ConstantValue.Value : null, null),
        ArgumentKind.ParamArray => FromParams(argumentOperation, semanticModel, cancellationToken),
        _ => Evaluate((ExpressionSyntax)argumentOperation.Value.Syntax, semanticModel, cancellationToken),
      };
    }

    for (int index = 0; index < staticArguments.Length; index++)
    {
      staticArguments[index] ??= new StaticArgument(StaticArgumentKind.Unresolved, null);
    }

    return staticArguments;
  }

  public static StaticArgument Evaluate(ExpressionSyntax expressionSyntax, SemanticModel semanticModel, CancellationToken cancellationToken)
  {
    ExpressionSyntax unwrappedExpressionSyntax = ChainSyntax.Unwrap(expressionSyntax);
    switch (unwrappedExpressionSyntax)
    {
      case LambdaExpressionSyntax:
        return new StaticArgument(StaticArgumentKind.Lambda, unwrappedExpressionSyntax);
      case CollectionExpressionSyntax collectionExpressionSyntax:
        return FromItems(unwrappedExpressionSyntax, collectionExpressionSyntax.Elements.OfType<ExpressionElementSyntax>().Select(static expressionElementSyntax => expressionElementSyntax.Expression), semanticModel, cancellationToken, collectionExpressionSyntax.Elements.All(static collectionElementSyntax => collectionElementSyntax is ExpressionElementSyntax));
      case ImplicitArrayCreationExpressionSyntax implicitArrayCreationExpressionSyntax:
        return FromItems(unwrappedExpressionSyntax, implicitArrayCreationExpressionSyntax.Initializer.Expressions, semanticModel, cancellationToken, isComplete: true);
      case ArrayCreationExpressionSyntax { Initializer: InitializerExpressionSyntax initializerExpressionSyntax }:
        return FromItems(unwrappedExpressionSyntax, initializerExpressionSyntax.Expressions, semanticModel, cancellationToken, isComplete: true);
    }

    Optional<object?> constantOptional = semanticModel.GetConstantValue(unwrappedExpressionSyntax, cancellationToken);
    if (!constantOptional.HasValue)
    {
      return new StaticArgument(StaticArgumentKind.Unresolved, expressionSyntax);
    }

    string? enumMemberName = semanticModel.GetSymbolInfo(unwrappedExpressionSyntax, cancellationToken).Symbol is IFieldSymbol { ContainingType.TypeKind: TypeKind.Enum } enumFieldSymbol
      ? enumFieldSymbol.Name
      : null;
    return new StaticArgument(StaticArgumentKind.Value, expressionSyntax) { Value = constantOptional.Value, EnumMemberName = enumMemberName };
  }

  private static StaticArgument FromValue(object? value, ExpressionSyntax? expressionSyntax) =>
    new(StaticArgumentKind.Value, expressionSyntax) { Value = value };

  private static StaticArgument FromParams(IArgumentOperation argumentOperation, SemanticModel semanticModel, CancellationToken cancellationToken)
  {
    if (argumentOperation.Value is IArrayCreationOperation { Initializer: IArrayInitializerOperation arrayInitializerOperation })
    {
      StaticArgument[] items = [.. arrayInitializerOperation.ElementValues.Select(elementOperation => Evaluate((ExpressionSyntax)elementOperation.Syntax, semanticModel, cancellationToken))];
      return new StaticArgument(StaticArgumentKind.Array, argumentOperation.Syntax as ExpressionSyntax) { Items = items };
    }

    return new StaticArgument(StaticArgumentKind.Unresolved, argumentOperation.Syntax as ExpressionSyntax);
  }

  private static StaticArgument FromItems
  (
    ExpressionSyntax expressionSyntax,
    IEnumerable<ExpressionSyntax> itemExpressionSyntaxes,
    SemanticModel semanticModel,
    CancellationToken cancellationToken,
    bool isComplete
  )
  {
    if (!isComplete)
    {
      return new StaticArgument(StaticArgumentKind.Unresolved, expressionSyntax);
    }

    StaticArgument[] items = [.. itemExpressionSyntaxes.Select(itemExpressionSyntax => Evaluate(itemExpressionSyntax, semanticModel, cancellationToken))];
    return new StaticArgument(StaticArgumentKind.Array, expressionSyntax) { Items = items };
  }
}
