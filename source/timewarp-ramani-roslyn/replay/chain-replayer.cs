#region Purpose
// Replays a chain read from source into Ramani's own run-time builder, so the definition, its validation and its
// diagnostics are the ones the target would get at run time, without running the target's code.
#endregion
#region Design
// Only Ramani's builders run here; the target assembly is never loaded. Each call is bound with the semantic
// model, its arguments are evaluated statically (StaticArgument), and a per-kind Dispatch calls the builder
// method of the same name on the current receiver. A configure lambda becomes an Action that replays the lambda
// body (a chain of calls on its parameter, or a block of such statements) on the builder the method passes in,
// so nested builders run in the same order as at run time.
// A call is never invoked by reflection: each Dispatch is a switch over the builder's methods.
// Failures do not throw out of the reader:
// - an argument that is not a compile-time value skips the call when the call returns the builder it was called
//   on (RMR001), and otherwise stops the chain (RMR002);
// - a call that does not bind (RMR003), a call Dispatch does not know (RMR004) or a lambda that is not a chain on
//   its parameter (RMR005) stops the chain;
// - a builder exception (InvalidOperationException, ArgumentException) stops the chain with one diagnostic
//   per validation error in builder order (ReaderDiagnostics.FromBuilder).
// ReplayAbortException carries all diagnostics from the failed call to the reader that owns the chain.
//
// ReadModel:
// Reads the root `Named(name)`, replays the calls between it and Build, then calls Build. Warnings the builder
// keeps on the definition are added at the chain's span.
//
// Configure:
// The Action for a lambda argument. A method group or a delegate variable is RMR002.
#endregion

namespace TimeWarp.Ramani.Roslyn;

internal sealed class ChainReplayer
{
  internal delegate object? Dispatch(ChainReplayer chainReplayer, object receiver, ReplayCall replayCall);

  private readonly SemanticModel SemanticModel;
  private readonly CancellationToken CancellationToken;
  private readonly Dispatch ReplayDispatch;

  public ChainReplayer(SemanticModel semanticModel, Dispatch dispatch, CancellationToken cancellationToken)
  {
    SemanticModel = semanticModel;
    ReplayDispatch = dispatch;
    CancellationToken = cancellationToken;
  }

  public List<RamaniReadDiagnostic> Diagnostics { get; } = [];

  public static (TDefinition? Definition, string Name, List<RamaniReadDiagnostic> Diagnostics) ReadModel<TBuilder, TDefinition>
  (
    ChainContext chainContext,
    Func<string, TBuilder> start,
    Dispatch dispatch,
    Func<TBuilder, TDefinition> build,
    Func<TDefinition, IEnumerable<RamaniReadDiagnostic>> conformance
  )
    where TBuilder : class
    where TDefinition : class
  {
    ChainReplayer chainReplayer = new(chainContext.SemanticModel, dispatch, chainContext.CancellationToken);
    InvocationExpressionSyntax rootInvocationExpressionSyntax = chainContext.Calls[0];
    string name = rootInvocationExpressionSyntax.ArgumentList.Arguments.Count > 0 ? rootInvocationExpressionSyntax.ArgumentList.Arguments[0].Expression.ToString() : "?";
    TDefinition? definition = null;
    try
    {
      ReplayCall rootReplayCall = chainReplayer.Bind(rootInvocationExpressionSyntax);
      name = chainReplayer.String(rootReplayCall, 0);
      TBuilder builder = chainReplayer.Invoke(rootReplayCall, () => start(name));
      object receiver = chainReplayer.Run(builder, chainContext.Calls.Skip(1).Take(chainContext.Calls.Count - 2));
      InvocationExpressionSyntax buildInvocationExpressionSyntax = chainContext.Calls[^1];
      if (receiver is not TBuilder finalBuilder)
      {
        throw Abort
        (
          ReaderDiagnostics.Error(ReaderDiagnostics.UnknownCall, $"Build is called on {receiver.GetType().Name}, not on {typeof(TBuilder).Name}; close the nested builder with Done() first.", ChainSyntax.CallSpan(buildInvocationExpressionSyntax))
        );
      }

      ReplayCall buildReplayCall = new(buildInvocationExpressionSyntax, null, [], ChainSyntax.CallSpan(buildInvocationExpressionSyntax));
      definition = chainReplayer.Invoke(buildReplayCall, () => build(finalBuilder));
      chainReplayer.Diagnostics.AddRange(conformance(definition));
    }
    catch (ReplayAbortException replayAbortException)
    {
      chainReplayer.Diagnostics.AddRange(replayAbortException.Diagnostics);
    }
    catch (UnresolvedArgumentException unresolvedArgumentException)
    {
      chainReplayer.Diagnostics.Add
      (
        ReaderDiagnostics.Error
        (
          ReaderDiagnostics.UnreadableArgument,
          $"The model name '{unresolvedArgumentException.StaticArgument.Text}' is not a compile-time constant, so the static reader cannot read the chain.",
          ChainSyntax.CallSpan(rootInvocationExpressionSyntax)
        )
      );
    }

    return (definition, name, chainReplayer.Diagnostics);
  }

  public object Run(object receiver, IEnumerable<InvocationExpressionSyntax> calls)
  {
    foreach (InvocationExpressionSyntax callInvocationExpressionSyntax in calls)
    {
      CancellationToken.ThrowIfCancellationRequested();
      receiver = Step(receiver, callInvocationExpressionSyntax);
    }

    return receiver;
  }

  public string String(ReplayCall replayCall, int index) =>
    OptionalString(replayCall, index) ?? throw Abort(ReaderDiagnostics.Error(ReaderDiagnostics.UnreadableArgument, $"{replayCall.Name} needs a non-null string for '{ParameterName(replayCall, index)}'.", replayCall.RamaniSourceSpan));

  public string? OptionalString(ReplayCall replayCall, int index) => Value(replayCall, index) switch
  {
    null => null,
    string text => text,
    object other => other.ToString(),
  };

  public string[] Strings(ReplayCall replayCall, int index)
  {
    StaticArgument staticArgument = Argument(replayCall, index);
    if (staticArgument.StaticArgumentKind != StaticArgumentKind.Array)
    {
      throw new UnresolvedArgumentException(staticArgument);
    }

    string[] strings = new string[staticArgument.Items.Count];
    for (int itemIndex = 0; itemIndex < strings.Length; itemIndex++)
    {
      StaticArgument itemStaticArgument = staticArgument.Items[itemIndex];
      if (itemStaticArgument.StaticArgumentKind != StaticArgumentKind.Value)
      {
        throw new UnresolvedArgumentException(itemStaticArgument);
      }

      strings[itemIndex] = itemStaticArgument.Value as string ?? string.Empty;
    }

    return strings;
  }

  public int Int(ReplayCall replayCall, int index) =>
    OptionalInt(replayCall, index) ?? throw Abort(ReaderDiagnostics.Error(ReaderDiagnostics.UnreadableArgument, $"{replayCall.Name} needs a number for '{ParameterName(replayCall, index)}'.", replayCall.RamaniSourceSpan));

  public int? OptionalInt(ReplayCall replayCall, int index) => Value(replayCall, index) switch
  {
    null => null,
    object value => Convert.ToInt32(value, CultureInfo.InvariantCulture),
  };

  public bool Bool(ReplayCall replayCall, int index) => Value(replayCall, index) is true;

  public bool HasParameterOfType(ReplayCall replayCall, int index, SpecialType specialType) =>
    replayCall.MethodSymbol is IMethodSymbol methodSymbol
    && index < methodSymbol.Parameters.Length
    && methodSymbol.Parameters[index].Type.SpecialType == specialType;

  public Action<T> Configure<T>(ReplayCall replayCall, int index) where T : class
  {
    StaticArgument staticArgument = Argument(replayCall, index);
    if (staticArgument is not { StaticArgumentKind: StaticArgumentKind.Lambda, ExpressionSyntax: LambdaExpressionSyntax lambdaExpressionSyntax })
    {
      throw Abort
      (
        ReaderDiagnostics.Error(ReaderDiagnostics.UnreadableArgument, $"{replayCall.Name} needs a lambda for '{ParameterName(replayCall, index)}' to be read statically, not '{staticArgument.Text}'.", replayCall.RamaniSourceSpan)
      );
    }

    return builder => ReplayLambda(lambdaExpressionSyntax, builder);
  }

  public StaticArgument Argument(ReplayCall replayCall, int index) =>
    index < replayCall.Arguments.Count ? replayCall.Arguments[index] : throw Abort(ReaderDiagnostics.Error(ReaderDiagnostics.UnknownCall, $"{replayCall.Name} has no argument {index}.", replayCall.RamaniSourceSpan));

  public static ReplayAbortException Abort(RamaniReadDiagnostic ramaniReadDiagnostic) => new([ramaniReadDiagnostic]);

  internal T Invoke<T>(ReplayCall replayCall, Func<T> call)
  {
    try
    {
      return call();
    }
    catch (InvalidOperationException invalidOperationException)
    {
      throw new ReplayAbortException(ReaderDiagnostics.FromBuilder(invalidOperationException, replayCall.RamaniSourceSpan));
    }
    catch (ArgumentException argumentException)
    {
      throw new ReplayAbortException(ReaderDiagnostics.FromBuilder(argumentException, replayCall.RamaniSourceSpan));
    }
  }

  private object? Value(ReplayCall replayCall, int index)
  {
    StaticArgument staticArgument = Argument(replayCall, index);
    return staticArgument.StaticArgumentKind == StaticArgumentKind.Value ? staticArgument.Value : throw new UnresolvedArgumentException(staticArgument);
  }

  private ReplayCall Bind(InvocationExpressionSyntax callInvocationExpressionSyntax)
  {
    RamaniSourceSpan ramaniSourceSpan = ChainSyntax.CallSpan(callInvocationExpressionSyntax);
    SemanticModel semanticModel = callInvocationExpressionSyntax.SyntaxTree == SemanticModel.SyntaxTree
      ? SemanticModel : SemanticModel.Compilation.GetSemanticModel(callInvocationExpressionSyntax.SyntaxTree);
    if (semanticModel.GetOperation(callInvocationExpressionSyntax, CancellationToken) is not IInvocationOperation invocationOperation)
    {
      throw Abort
      (
        ReaderDiagnostics.Error(ReaderDiagnostics.UnboundCall, $"'{ChainSyntax.MethodName(callInvocationExpressionSyntax)}' does not bind, so the chain cannot be read past it; fix the compile error first.", ramaniSourceSpan)
      );
    }

    return new ReplayCall
    (
      callInvocationExpressionSyntax,
      invocationOperation.TargetMethod,
      StaticArgument.Bind(invocationOperation, semanticModel, CancellationToken),
      ramaniSourceSpan
    );
  }

  private object Step(object receiver, InvocationExpressionSyntax callInvocationExpressionSyntax)
  {
    ReplayCall replayCall = Bind(callInvocationExpressionSyntax);
    try
    {
      object? next = Invoke(replayCall, () => ReplayDispatch(this, receiver, replayCall));
      return next ?? throw Abort
      (
        ReaderDiagnostics.Error(ReaderDiagnostics.UnknownCall, $"'{replayCall.Name}' on {receiver.GetType().Name} is not a call the static reader knows.", replayCall.RamaniSourceSpan)
      );
    }
    catch (UnresolvedArgumentException unresolvedArgumentException)
    {
      string text = unresolvedArgumentException.StaticArgument.Text;
      RamaniSourceSpan argumentRamaniSourceSpan = unresolvedArgumentException.StaticArgument.ExpressionSyntax is ExpressionSyntax expressionSyntax
        ? RamaniSourceSpan.From(expressionSyntax)
        : replayCall.RamaniSourceSpan;
      if (replayCall.MethodSymbol is IMethodSymbol methodSymbol && SymbolEqualityComparer.Default.Equals(methodSymbol.ReturnType, methodSymbol.ContainingType))
      {
        Diagnostics.Add
        (
          ReaderDiagnostics.Warning(ReaderDiagnostics.SkippedCall, $"'{text}' in {replayCall.Name}(...) is not a compile-time value the static reader can evaluate, so {replayCall.Name} is skipped.", argumentRamaniSourceSpan)
        );
        return receiver;
      }

      throw Abort
      (
        ReaderDiagnostics.Error(ReaderDiagnostics.UnreadableArgument, $"'{text}' in {replayCall.Name}(...) is not a compile-time value the static reader can evaluate, and the chain cannot be read past {replayCall.Name}.", argumentRamaniSourceSpan)
      );
    }
  }

  private void ReplayLambda(LambdaExpressionSyntax lambdaExpressionSyntax, object parameter)
  {
    string? parameterName = lambdaExpressionSyntax switch
    {
      SimpleLambdaExpressionSyntax simpleLambdaExpressionSyntax => simpleLambdaExpressionSyntax.Parameter.Identifier.ValueText,
      ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters.Count: 1 } parenthesizedLambdaExpressionSyntax => parenthesizedLambdaExpressionSyntax.ParameterList.Parameters[0].Identifier.ValueText,
      _ => null,
    };
    if (parameterName is null)
    {
      throw Abort(UnreadableLambda(lambdaExpressionSyntax, "it does not take one parameter"));
    }

    if (lambdaExpressionSyntax.ExpressionBody is ExpressionSyntax bodyExpressionSyntax)
    {
      ReplayStatement(lambdaExpressionSyntax, bodyExpressionSyntax, parameterName, parameter);
      return;
    }

    if (lambdaExpressionSyntax.Block is not BlockSyntax blockSyntax)
    {
      throw Abort(UnreadableLambda(lambdaExpressionSyntax, "it has no body"));
    }

    foreach (StatementSyntax statementSyntax in blockSyntax.Statements)
    {
      if (statementSyntax is not ExpressionStatementSyntax expressionStatementSyntax)
      {
        throw Abort(UnreadableLambda(statementSyntax, "a statement is not a call chain on the parameter"));
      }

      ReplayStatement(statementSyntax, expressionStatementSyntax.Expression, parameterName, parameter);
    }
  }

  private void ReplayStatement(SyntaxNode ownerSyntaxNode, ExpressionSyntax expressionSyntax, string parameterName, object parameter)
  {
    if (ChainSyntax.Unwrap(expressionSyntax) is not InvocationExpressionSyntax lastInvocationExpressionSyntax)
    {
      throw Abort(UnreadableLambda(ownerSyntaxNode, "its body is not a call chain on the parameter"));
    }

    List<InvocationExpressionSyntax> calls = ChainSyntax.Calls(lastInvocationExpressionSyntax);
    if (ChainSyntax.ReceiverOf(calls[0]) is not IdentifierNameSyntax { Identifier.ValueText: string receiverName } || receiverName != parameterName)
    {
      throw Abort(UnreadableLambda(ownerSyntaxNode, $"the chain does not start at the parameter '{parameterName}'"));
    }

    Run(parameter, calls);
  }

  private static RamaniReadDiagnostic UnreadableLambda(SyntaxNode syntaxNode, string reason) =>
    ReaderDiagnostics.Error(ReaderDiagnostics.UnreadableLambda, $"The configure lambda cannot be read statically: {reason}.", RamaniSourceSpan.From(syntaxNode));

  private static string ParameterName(ReplayCall replayCall, int index) =>
    replayCall.MethodSymbol is IMethodSymbol methodSymbol && index < methodSymbol.Parameters.Length ? methodSymbol.Parameters[index].Name : index.ToString(CultureInfo.InvariantCulture);
}

internal sealed record ReplayCall
(
  InvocationExpressionSyntax InvocationExpressionSyntax,
  IMethodSymbol? MethodSymbol,
  IReadOnlyList<StaticArgument> Arguments,
  RamaniSourceSpan RamaniSourceSpan
)
{
  public string Name => ChainSyntax.MethodName(InvocationExpressionSyntax);

  public int ParameterCount => MethodSymbol?.Parameters.Length ?? 0;
}

internal sealed record ChainContext
(
  InvocationExpressionSyntax BuildInvocationExpressionSyntax,
  IReadOnlyList<InvocationExpressionSyntax> Calls,
  SemanticModel SemanticModel,
  CancellationToken CancellationToken
)
{
  public InvocationExpressionSyntax RootInvocationExpressionSyntax => Calls[0];

  public RamaniSourceSpan RamaniSourceSpan => RamaniSourceSpan.From(BuildInvocationExpressionSyntax);
}

internal sealed class ReplayAbortException : Exception
{
  public ReplayAbortException(IReadOnlyList<RamaniReadDiagnostic> diagnostics) : base(diagnostics[0].Message)
  {
    Diagnostics = diagnostics;
  }

  public IReadOnlyList<RamaniReadDiagnostic> Diagnostics { get; }
}

internal sealed class UnresolvedArgumentException : Exception
{
  public UnresolvedArgumentException(StaticArgument staticArgument) : base(staticArgument.Text)
  {
    StaticArgument = staticArgument;
  }

  public StaticArgument StaticArgument { get; }
}
