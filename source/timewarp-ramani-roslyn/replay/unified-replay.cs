#region Purpose
// Expand source contributions in fluent order before replay. Keep view locations even when validation fails.
#endregion

#region Design
// Expand Compose before replay so each call binds in its own tree and runs in declaration order.
// A contribution may appear only once anywhere in the model. The same set catches cycles and repeats.
// Keep collecting view locations after an expansion error but never build a misleading partial diagram.
// Machine and selection diagnostics affect only the views that need those definitions.
#endregion

namespace TimeWarp.Ramani.Roslyn;

internal sealed partial class UnifiedReplay(ChainContext chainContext)
{
  private readonly HashSet<IMethodSymbol> Contributions = new(SymbolEqualityComparer.Default);
  private readonly List<RamaniSourceSpan> ContributionSpans = [];
  private readonly List<InvocationExpressionSyntax> Calls = [];
  private readonly List<RamaniReadDiagnostic> Errors = [];
  private readonly List<(string Name, ViewKind Kind, RamaniSourceSpan Span)> Views = [];
  private readonly Dictionary<(ElementKind Kind, string Name), RamaniSourceSpan> Spans = [];

  internal UnifiedModelReading Read(IEnumerable<StateMachineReading> machines, MachineLinkResolution machineLinkResolution)
  {
    Expand(chainContext.Calls, chainContext.SemanticModel);
    if (Errors.Count > 0)
    {
      ExpressionSyntax? nameExpressionSyntax = chainContext.RootInvocationExpressionSyntax.ArgumentList.Arguments.FirstOrDefault()?.Expression;
      string label = nameExpressionSyntax is null ? "?" :
        chainContext.SemanticModel.GetConstantValue(nameExpressionSyntax, chainContext.CancellationToken).Value as string ?? nameExpressionSyntax.ToString();
      return new(label, chainContext.RamaniSourceSpan, null, [], Errors,
        [.. Views.Select(view => new ModelViewReading(view.Name, view.Kind, view.Span, Errors, null, null, Spans))])
      { ContributionSpans = ContributionSpans };
    }

    (ModelDefinition? modelDefinition, string name, List<RamaniReadDiagnostic> diagnostics) = ChainReplayer.ReadModel<ModelBuilder, ModelDefinition>(
      chainContext with { Calls = Calls }, Model.Named, Dispatch, modelBuilder => modelBuilder.Build(),
      builtModelDefinition => builtModelDefinition.Diagnostics.Select(modelDiagnostic => ReaderDiagnostics.FromConformance(modelDiagnostic.Id, false, modelDiagnostic.Message, chainContext.RamaniSourceSpan)));

    UnifiedModelElement[] elements = modelDefinition is null ? [] : [.. modelDefinition.Elements.Select(modelElement =>
      new UnifiedModelElement(modelElement.ElementKind, modelElement.Name, modelElement.Owner, Spans[(modelElement.ElementKind, modelElement.Name)]))];
    Dictionary<string, StateMachineReading> linked = new(StringComparer.Ordinal);
    List<RamaniReadDiagnostic> common = [.. diagnostics];
    Dictionary<string, List<RamaniReadDiagnostic>> findings = new(StringComparer.Ordinal);
    foreach (MachineLink machineLink in modelDefinition?.Machines ?? [])
    {
      StateMachineReading? stateMachineReading = machines.FirstOrDefault(candidateStateMachineReading => candidateStateMachineReading.Name == machineLink.Name);
      RamaniSourceSpan ramaniSourceSpan = Spans[(ElementKind.StateMachine, machineLink.Name)];
      List<RamaniReadDiagnostic> local = [];
      if (stateMachineReading is null)
      {
        string message = $"Machine '{machineLink.Name}' is absent from the compilation.";
        local.Add(machineLinkResolution == MachineLinkResolution.Required
          ? ReaderDiagnostics.Error(ReaderDiagnostics.RequiredMachine, message, ramaniSourceSpan)
          : ReaderDiagnostics.Warning(ReaderDiagnostics.MissingMachine, message, ramaniSourceSpan));
      }
      else if (stateMachineReading.MachineModel is null)
      {
        local.AddRange(stateMachineReading.Diagnostics);
      }
      else if (machineLink.Enumeration is string enumeration &&
        !modelDefinition!.ClassModelDefinition.Enumerations.Single(modelEnumeration => modelEnumeration.Name == enumeration).Literals.ToHashSet(StringComparer.Ordinal)
          .SetEquals(stateMachineReading.MachineModel.StatesEquatableArray.Select(stateModel => stateModel.Name)))
      {
        local.Add(ReaderDiagnostics.Error(ReaderDiagnostics.StateMismatch, $"Machine '{machineLink.Name}' state ids differ from '{enumeration}'.", ramaniSourceSpan));
      }
      else
      {
        linked.Add(machineLink.Name, stateMachineReading);
      }

      findings.Add(machineLink.Name, local);
      diagnostics.AddRange(local);
    }

    List<ModelViewReading> readings = [];
    foreach ((string viewName, ViewKind viewKind, RamaniSourceSpan ramaniSourceSpan) in Views)
    {
      ModelView? modelView = modelDefinition?.Views.FirstOrDefault(candidateModelView => candidateModelView.Name == viewName);
      StateMachineReading? stateMachineReading = modelView?.Machines is [var machineLink] ? linked.GetValueOrDefault(machineLink.Name) : null;
      List<RamaniReadDiagnostic> local = [.. common, .. (modelView?.Machines ?? []).SelectMany(selectedMachineLink => findings[selectedMachineLink.Name])];
      if (modelView is { Interactions.Count: > 1 } or { Machines.Count: > 1 })
      {
        IEnumerable<string> names = modelView.Interactions.Select(interactionDefinition => interactionDefinition.Name)
          .Concat(modelView.Machines.Select(selectedMachineLink => selectedMachineLink.Name));
        RamaniReadDiagnostic ramaniReadDiagnostic = ReaderDiagnostics.Error(ReaderDiagnostics.MultipleDefinitions,
          $"View '{viewName}' selects {string.Join(", ", names)}. Select one {viewKind} per diagram.", ramaniSourceSpan);
        local.Add(ramaniReadDiagnostic);
        diagnostics.Add(ramaniReadDiagnostic);
      }

      readings.Add(new(viewName, viewKind, ramaniSourceSpan, local, modelView, stateMachineReading, Spans));
    }

    return new(name, chainContext.RamaniSourceSpan, modelDefinition, elements, diagnostics, readings)
    { ContributionSpans = ContributionSpans };
  }

  internal static bool IsContribution(IMethodSymbol methodSymbol) =>
    methodSymbol is { IsStatic: true, Parameters: [{ RefKind: RefKind.None } parameterSymbol] } &&
    methodSymbol.ReturnType.ToDisplayString() == "TimeWarp.Ramani.Models.ModelBuilder" &&
    SymbolEqualityComparer.Default.Equals(methodSymbol.ReturnType, parameterSymbol.Type);

  private void Expand(IEnumerable<InvocationExpressionSyntax> calls, SemanticModel semanticModel)
  {
    foreach (InvocationExpressionSyntax invocationExpressionSyntax in calls)
    {
      chainContext.CancellationToken.ThrowIfCancellationRequested();
      if (ChainSyntax.MethodName(invocationExpressionSyntax) == "Compose")
      {
        Follow(invocationExpressionSyntax, semanticModel);
        continue;
      }

      if (ChainSyntax.MethodName(invocationExpressionSyntax) == "View")
      {
        SeparatedSyntaxList<ArgumentSyntax> separatedSyntaxList = invocationExpressionSyntax.ArgumentList.Arguments;
        if (semanticModel.GetOperation(invocationExpressionSyntax, chainContext.CancellationToken) is IInvocationOperation invocationOperation)
        {
          StaticArgument[] values = StaticArgument.Bind(invocationOperation, semanticModel, chainContext.CancellationToken);
          if (values.Length >= 2 && values[0].Value is string name && values[1].Value is int kind)
            Views.Add((name, (ViewKind)kind, ChainSyntax.CallSpan(invocationExpressionSyntax)));
        }
        else if (separatedSyntaxList.Count >= 2 && semanticModel.GetConstantValue(separatedSyntaxList[0].Expression, chainContext.CancellationToken).Value is string label &&
          semanticModel.GetConstantValue(separatedSyntaxList[1].Expression, chainContext.CancellationToken).Value is int viewKind)
        {
          Views.Add((label, (ViewKind)viewKind, ChainSyntax.CallSpan(invocationExpressionSyntax)));
        }
      }

      Calls.Add(invocationExpressionSyntax);
    }
  }

  private void Follow(InvocationExpressionSyntax invocationExpressionSyntax, SemanticModel semanticModel)
  {
    CancellationToken cancellationToken = chainContext.CancellationToken;
    ExpressionSyntax? targetExpressionSyntax = invocationExpressionSyntax.ArgumentList.Arguments is [var argumentSyntax] ? ChainSyntax.Unwrap(argumentSyntax.Expression) : null;
    SymbolInfo symbolInfo = targetExpressionSyntax is null ? default : semanticModel.GetSymbolInfo(targetExpressionSyntax, cancellationToken);
    ISymbol? symbol = symbolInfo.Symbol;
    RamaniSourceSpan ramaniSourceSpan = ChainSyntax.CallSpan(invocationExpressionSyntax);
    if (symbol is null && !symbolInfo.CandidateSymbols.IsEmpty || symbol is not null && (symbol is not IMethodSymbol candidateMethodSymbol || !IsContribution(candidateMethodSymbol)) ||
        targetExpressionSyntax is not (SimpleNameSyntax or MemberAccessExpressionSyntax))
    {
      Errors.Add(ReaderDiagnostics.Error(ReaderDiagnostics.InvalidContribution, $"Compose requires a static ModelBuilder method group, got '{targetExpressionSyntax}'.", ramaniSourceSpan));
      return;
    }

    if (symbol is not IMethodSymbol methodSymbol || methodSymbol.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(cancellationToken) is not SyntaxNode syntaxNode ||
        !semanticModel.Compilation.ContainsSyntaxTree(syntaxNode.SyntaxTree))
    {
      Errors.Add(ReaderDiagnostics.Error(ReaderDiagnostics.MissingContribution, $"Compose target '{targetExpressionSyntax}' is absent from this compilation.", ramaniSourceSpan));
      return;
    }

    if (!Contributions.Add(methodSymbol.OriginalDefinition))
    {
      Errors.Add(ReaderDiagnostics.Error(ReaderDiagnostics.InvalidContribution, $"Repeated or cyclic Compose of '{targetExpressionSyntax}'.", ramaniSourceSpan));
      return;
    }

    ContributionSpans.Add(RamaniSourceSpan.From(syntaxNode));
    ExpressionSyntax? bodyExpressionSyntax = syntaxNode switch
    {
      MethodDeclarationSyntax methodDeclarationSyntax => Body(methodDeclarationSyntax.ExpressionBody, methodDeclarationSyntax.Body),
      LocalFunctionStatementSyntax localFunctionStatementSyntax => Body(localFunctionStatementSyntax.ExpressionBody, localFunctionStatementSyntax.Body),
      _ => null
    };
    SemanticModel sourceSemanticModel = semanticModel.Compilation.GetSemanticModel(syntaxNode.SyntaxTree);
    if (bodyExpressionSyntax is not null && ChainSyntax.Unwrap(bodyExpressionSyntax) is InvocationExpressionSyntax lastInvocationExpressionSyntax)
    {
      List<InvocationExpressionSyntax> calls = ChainSyntax.Calls(lastInvocationExpressionSyntax);
      if (ChainSyntax.ReceiverOf(calls[0]) is IdentifierNameSyntax identifierNameSyntax &&
          SymbolEqualityComparer.Default.Equals(sourceSemanticModel.GetSymbolInfo(identifierNameSyntax, cancellationToken).Symbol, methodSymbol.OriginalDefinition.Parameters[0]) &&
          calls.All(builderInvocationExpressionSyntax => sourceSemanticModel.GetSymbolInfo(builderInvocationExpressionSyntax, cancellationToken).Symbol is not IMethodSymbol builderMethodSymbol ||
            !builderMethodSymbol.IsStatic &&
            builderMethodSymbol.ContainingNamespace.ToDisplayString() == "TimeWarp.Ramani.Models" && builderMethodSymbol.Name != "Build"))
      {
        Expand(calls, sourceSemanticModel);
        return;
      }
    }

    Errors.Add(ReaderDiagnostics.Error(ReaderDiagnostics.InvalidContribution, $"Contribution '{targetExpressionSyntax}' must return one fluent chain on its parameter.", RamaniSourceSpan.From(syntaxNode)));
  }

  private static ExpressionSyntax? Body(ArrowExpressionClauseSyntax? arrowExpressionClauseSyntax, BlockSyntax? blockSyntax) =>
    arrowExpressionClauseSyntax?.Expression ??
    (blockSyntax?.Statements is [ReturnStatementSyntax returnStatementSyntax] ? returnStatementSyntax.Expression : null);
}
