#region Purpose
// Follows an argument that stands for a ClassModelDefinition (the x in BoundTo(x) or ObjectModel.Of(x)) to the
// ClassModel chain that builds it, so the reader can use that model without running the helper.
#endregion
#region Design
// The argument is followed through at most MaxHops steps. A ClassModel chain read directly is the model. A call
// to a parameterless method, a property or a field is followed to its body when that body is one expression: an
// expression body, a single return statement, a getter, or an initializer. That covers the usual
// `static ClassModelDefinition Ledger() => ClassModel.Named("ledger")...Build();`. The declaration may sit in
// another file of the same compilation; a member from a referenced assembly has no syntax and is not followed.
// Anything else (a block that computes the model, a local, a parameter) is not followed: the caller reports it.
//
// Definition:
// The followed model's run-time definition, or an UnresolvedArgumentException so the replay skips the call with
// RMR001. A chain with errors stops replay at its first error, preserving the original location.
#endregion

namespace TimeWarp.Ramani.Roslyn;

internal static class ClassModelArgument
{
  private const int MaxHops = 4;

  public static ClassModelDefinition Definition(StaticArgument staticArgument, ChainContext chainContext)
  {
    ClassModelChainResult? classModelChainResult = staticArgument.ExpressionSyntax is ExpressionSyntax expressionSyntax
      ? Follow(expressionSyntax, chainContext.SemanticModel, chainContext.CancellationToken)
      : null;
    if (FirstError(classModelChainResult) is RamaniReadDiagnostic firstRamaniReadDiagnostic)
    {
      throw ChainReplayer.Abort(firstRamaniReadDiagnostic);
    }

    return classModelChainResult?.ClassModelDefinition ?? throw new UnresolvedArgumentException(staticArgument);
  }

  public static RamaniReadDiagnostic? FirstError(ClassModelChainResult? classModelChainResult)
  {
    RamaniReadDiagnostic? firstRamaniReadDiagnostic = classModelChainResult?.Diagnostics.FirstOrDefault(static ramaniReadDiagnostic => ramaniReadDiagnostic.RamaniReadSeverity == RamaniReadSeverity.Error);
    return firstRamaniReadDiagnostic is null ? null : firstRamaniReadDiagnostic with { Message = $"Class model '{classModelChainResult?.Name}' has errors. {firstRamaniReadDiagnostic.Message}" };
  }

  public static ClassModelChainResult? Follow(ExpressionSyntax expressionSyntax, SemanticModel semanticModel, CancellationToken cancellationToken)
  {
    for (int hop = 0; hop < MaxHops; hop++)
    {
      ExpressionSyntax currentExpressionSyntax = ChainSyntax.Unwrap(expressionSyntax);
      if (ChainSyntax.IsBuildCall(currentExpressionSyntax)
        && ClassModelChainReader.Read((InvocationExpressionSyntax)currentExpressionSyntax, semanticModel, cancellationToken) is ClassModelChainResult classModelChainResult)
      {
        return classModelChainResult;
      }

      ISymbol? symbol = semanticModel.GetSymbolInfo(currentExpressionSyntax, cancellationToken).Symbol;
      if (Body(symbol, cancellationToken) is not ExpressionSyntax bodyExpressionSyntax)
      {
        return null;
      }

      semanticModel = semanticModel.Compilation.GetSemanticModel(bodyExpressionSyntax.SyntaxTree);
      expressionSyntax = bodyExpressionSyntax;
    }

    return null;
  }

  private static ExpressionSyntax? Body(ISymbol? symbol, CancellationToken cancellationToken)
  {
    if (symbol is IMethodSymbol { Parameters.Length: > 0 } || symbol is null)
    {
      return null;
    }

    if (symbol is not (IMethodSymbol or IPropertySymbol or IFieldSymbol))
    {
      return null;
    }

    foreach (SyntaxReference syntaxReference in symbol.DeclaringSyntaxReferences)
    {
      ExpressionSyntax? bodyExpressionSyntax = syntaxReference.GetSyntax(cancellationToken) switch
      {
        MethodDeclarationSyntax methodDeclarationSyntax => methodDeclarationSyntax.ExpressionBody?.Expression ?? Returned(methodDeclarationSyntax.Body),
        LocalFunctionStatementSyntax localFunctionStatementSyntax => localFunctionStatementSyntax.ExpressionBody?.Expression ?? Returned(localFunctionStatementSyntax.Body),
        PropertyDeclarationSyntax propertyDeclarationSyntax => propertyDeclarationSyntax.ExpressionBody?.Expression ?? propertyDeclarationSyntax.Initializer?.Value ?? Getter(propertyDeclarationSyntax),
        VariableDeclaratorSyntax variableDeclaratorSyntax => variableDeclaratorSyntax.Initializer?.Value,
        _ => null,
      };
      if (bodyExpressionSyntax is not null)
      {
        return bodyExpressionSyntax;
      }
    }

    return null;
  }

  private static ExpressionSyntax? Returned(BlockSyntax? blockSyntax) =>
    blockSyntax is { Statements: [ReturnStatementSyntax { Expression: ExpressionSyntax returnedExpressionSyntax }] } ? returnedExpressionSyntax : null;

  private static ExpressionSyntax? Getter(PropertyDeclarationSyntax propertyDeclarationSyntax)
  {
    AccessorDeclarationSyntax? getAccessorDeclarationSyntax = propertyDeclarationSyntax.AccessorList?.Accessors.FirstOrDefault(static accessorDeclarationSyntax => accessorDeclarationSyntax.IsKind(SyntaxKind.GetAccessorDeclaration));
    return getAccessorDeclarationSyntax?.ExpressionBody?.Expression ?? Returned(getAccessorDeclarationSyntax?.Body);
  }
}
