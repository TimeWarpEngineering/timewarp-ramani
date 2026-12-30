#region Purpose
// The public entry point: finds every Ramani model chain in a compilation and reads it statically.
#endregion
#region Design
// A host (an IDE extension, DevTools over MSBuildWorkspace, a test) passes a Compilation or one SemanticModel and
// uses Read to get one RamaniModelReading per `...Build()` chain whose root names a Ramani model:
//   Machine.Named         (TimeWarp.Ramani)            -> StateMachineReading
//   ClassModel.Named      (TimeWarp.Ramani.Classes)    -> ClassModelReading
//   ObjectModel.Of        (TimeWarp.Ramani.Classes)    -> ObjectModelReading
//   UseCaseModel.Named    (TimeWarp.Ramani.UseCases)   -> UseCaseModelReading
//   Interaction.Named     (TimeWarp.Ramani.Interactions) -> InteractionReading
//   PackageModel.Named    (TimeWarp.Ramani.Packages)   -> PackageModelReading
// The target code never runs. State machines and class models are read by the generators' own linked readers;
// use case, interaction and package chains are replayed call by call into the run-time builders, with every
// argument evaluated at compile time; object models are read from syntax. A call the reader cannot read becomes
// a diagnostic on the reading, never an exception (see ReaderDiagnostics). A chain nested inside another chain's
// arguments (a ClassModel chain passed straight to ObjectModel.Of) is read on its own as well.
//
// The machine reader does not resolve submachine references across machines (the generator's resolve step), so a
// machine that embeds another draws the reference as its state.
//
// Read(SemanticModel):
// Chains in that one syntax tree, in source order.
//
// Read(Compilation):
// Chains in every syntax tree of the compilation, tree by tree.
//
// ReadUnified:
// Keep Read's fragments in order and replay Model.Named roots separately. A Build inside a contribution
// belongs to that method, so it cannot publish another root. Missing machines warn in partial mode and
// fail in Required mode. Collect all roots before replay so a later tree can supply a machine.
// An unbound Machine.Named supplies a link diagnostic only. Fragment hosts need the omitted chain
// to surface the original compiler errors.
#endregion

namespace TimeWarp.Ramani.Roslyn;

public static class RamaniModelReader
{
  public static UnifiedCompilationReading ReadUnified(Compilation compilation, CancellationToken cancellationToken = default) =>
    ReadUnified(compilation, MachineLinkResolution.Partial, cancellationToken);

  public static UnifiedCompilationReading ReadUnified(Compilation compilation, MachineLinkResolution machineLinkResolution, CancellationToken cancellationToken = default)
  {
    IReadOnlyList<RamaniModelReading> fragments = Read(compilation, cancellationToken);
    List<StateMachineReading> machines = [.. fragments.OfType<StateMachineReading>()];
    List<ChainContext> modelRoots = [];
    foreach (SyntaxTree syntaxTree in compilation.SyntaxTrees)
    {
      SemanticModel semanticModel = compilation.GetSemanticModel(syntaxTree);
      foreach (InvocationExpressionSyntax invocationExpressionSyntax in syntaxTree.GetRoot(cancellationToken).DescendantNodes().OfType<InvocationExpressionSyntax>().Where(ChainSyntax.IsBuildCall))
      {
        cancellationToken.ThrowIfCancellationRequested();
        List<InvocationExpressionSyntax> calls = ChainSyntax.Calls(invocationExpressionSyntax);
        RamaniModelKind? ramaniModelKind = Classify(calls[0], semanticModel, cancellationToken);
        if (ramaniModelKind == RamaniModelKind.StateMachine && semanticModel.GetSymbolInfo(calls[0], cancellationToken).Symbol is null)
        {
          ChainContext machineChainContext = new(invocationExpressionSyntax, calls, semanticModel, cancellationToken);
          RamaniReadDiagnostic ramaniReadDiagnostic = ReaderDiagnostics.Error(ReaderDiagnostics.UnboundCall,
            "'Named' does not bind. Check the machine type arguments and name.", ChainSyntax.CallSpan(calls[0]));
          machines.Add(new StateMachineReading(NameArgument(machineChainContext), machineChainContext.RamaniSourceSpan, [], [ramaniReadDiagnostic], null));
        }

        if (ramaniModelKind != RamaniModelKind.Model)
          continue;

        if (invocationExpressionSyntax.Ancestors().Any(syntaxNode => syntaxNode is MethodDeclarationSyntax or LocalFunctionStatementSyntax &&
            semanticModel.GetDeclaredSymbol(syntaxNode, cancellationToken) is IMethodSymbol enclosingMethodSymbol && UnifiedReplay.IsContribution(enclosingMethodSymbol)))
          continue;

        modelRoots.Add(new(invocationExpressionSyntax, calls, semanticModel, cancellationToken));
      }
    }

    List<UnifiedModelReading> models = [];
    foreach (ChainContext chainContext in modelRoots)
    {
      cancellationToken.ThrowIfCancellationRequested();
      models.Add(new UnifiedReplay(chainContext).Read(machines, machineLinkResolution));
    }

    return new(fragments, models);
  }

  public static IReadOnlyList<RamaniModelReading> Read(Compilation compilation, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(compilation);
    List<RamaniModelReading> readings = [];
    foreach (SyntaxTree syntaxTree in compilation.SyntaxTrees)
    {
      readings.AddRange(Read(compilation.GetSemanticModel(syntaxTree), cancellationToken));
    }

    return readings;
  }

  public static IReadOnlyList<RamaniModelReading> Read(SemanticModel semanticModel, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(semanticModel);
    List<RamaniModelReading> readings = [];
    SyntaxNode rootSyntaxNode = semanticModel.SyntaxTree.GetRoot(cancellationToken);
    foreach (InvocationExpressionSyntax buildInvocationExpressionSyntax in rootSyntaxNode.DescendantNodes().OfType<InvocationExpressionSyntax>())
    {
      cancellationToken.ThrowIfCancellationRequested();
      if (!ChainSyntax.IsBuildCall(buildInvocationExpressionSyntax))
      {
        continue;
      }

      List<InvocationExpressionSyntax> calls = ChainSyntax.Calls(buildInvocationExpressionSyntax);
      if (calls.Count < 2 || Classify(calls[0], semanticModel, cancellationToken) is not RamaniModelKind ramaniModelKind || ramaniModelKind == RamaniModelKind.Model)
      {
        continue;
      }

      ChainContext chainContext = new(buildInvocationExpressionSyntax, calls, semanticModel, cancellationToken);
      if (ReadChain(ramaniModelKind, chainContext) is RamaniModelReading ramaniModelReading)
      {
        readings.Add(ramaniModelReading);
      }
    }

    return readings;
  }

  private static RamaniModelReading? ReadChain(RamaniModelKind ramaniModelKind, ChainContext chainContext)
  {
    List<RamaniModelElement> elements = ChainElements.Collect(chainContext);
    return ramaniModelKind switch
    {
      RamaniModelKind.StateMachine => ReadMachine(chainContext, elements),
      RamaniModelKind.ClassModel => ReadClassModel(chainContext, elements),
      RamaniModelKind.ObjectModel => ObjectModelChainReader.Read(chainContext, elements),
      RamaniModelKind.UseCaseModel => UseCaseReplay.Read(chainContext, elements),
      RamaniModelKind.Interaction => InteractionReplay.Read(chainContext, elements),
      RamaniModelKind.PackageModel => PackageReplay.Read(chainContext, elements),
      _ => null,
    };
  }

  private static StateMachineReading? ReadMachine(ChainContext chainContext, List<RamaniModelElement> elements)
  {
    TimeWarp.Ramani.Generators.MachineExtraction? machineExtraction = TimeWarp.Ramani.Generators.MachineChainLocator.Extract
    (
      chainContext.BuildInvocationExpressionSyntax,
      chainContext.SemanticModel,
      requirePlacement: false,
      chainContext.CancellationToken
    );
    if (machineExtraction is null)
    {
      return null;
    }

    Compilation compilation = chainContext.SemanticModel.Compilation;
    List<RamaniReadDiagnostic> diagnostics =
    [
      .. machineExtraction.DiagnosticsEquatableArray.Select(diagnosticInfo => ReaderDiagnostics.FromRoslyn(TimeWarp.Ramani.Generators.RamaniDiagnostics.Create(diagnosticInfo, compilation))),
    ];
    TimeWarp.Ramani.Generators.MachineModel? machineModel = machineExtraction.MachineModel;
    if (machineModel is not null && !diagnostics.Any(static ramaniReadDiagnostic => ramaniReadDiagnostic.RamaniReadSeverity == RamaniReadSeverity.Error))
    {
      diagnostics.AddRange
      (
        TimeWarp.Ramani.Generators.MachineValidator.Validate(machineModel)
          .Select(diagnosticInfo => ReaderDiagnostics.FromRoslyn(TimeWarp.Ramani.Generators.RamaniDiagnostics.Create(diagnosticInfo, compilation)))
      );
    }

    bool hasError = diagnostics.Any(static ramaniReadDiagnostic => ramaniReadDiagnostic.RamaniReadSeverity == RamaniReadSeverity.Error);
    string name = machineModel?.MachineName is { Length: > 0 } machineName ? machineName : NameArgument(chainContext);
    return new StateMachineReading(name, chainContext.RamaniSourceSpan, elements, diagnostics, hasError ? null : machineModel);
  }

  private static ClassModelReading? ReadClassModel(ChainContext chainContext, List<RamaniModelElement> elements)
  {
    if (ClassModelChainReader.Read(chainContext.BuildInvocationExpressionSyntax, chainContext.SemanticModel, chainContext.CancellationToken) is not ClassModelChainResult classModelChainResult)
    {
      return null;
    }

    return new ClassModelReading
    (
      classModelChainResult.Name,
      chainContext.RamaniSourceSpan,
      elements,
      classModelChainResult.Diagnostics,
      classModelChainResult.ClassModelModel,
      classModelChainResult.ClassModelDefinition
    );
  }

  public static bool IsModelRoot(InvocationExpressionSyntax rootInvocationExpressionSyntax, SemanticModel semanticModel, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(rootInvocationExpressionSyntax);
    ArgumentNullException.ThrowIfNull(semanticModel);
    return Classify(rootInvocationExpressionSyntax, semanticModel, cancellationToken) == RamaniModelKind.Model;
  }

  private static RamaniModelKind? Classify(InvocationExpressionSyntax rootInvocationExpressionSyntax, SemanticModel semanticModel, CancellationToken cancellationToken)
  {
    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(rootInvocationExpressionSyntax, cancellationToken);
    IMethodSymbol? methodSymbol = symbolInfo.Symbol as IMethodSymbol ?? symbolInfo.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault();
    if (methodSymbol is not { IsStatic: true, ContainingType: INamedTypeSymbol containingNamedTypeSymbol })
    {
      return null;
    }

    string namespaceName = containingNamedTypeSymbol.ContainingNamespace.ToDisplayString();
    return (namespaceName, containingNamedTypeSymbol.Name, methodSymbol.Name) switch
    {
      ("TimeWarp.Ramani.Models", "Model", "Named") => RamaniModelKind.Model,
      ("TimeWarp.Ramani", "Machine", "Named") => RamaniModelKind.StateMachine,
      ("TimeWarp.Ramani.Classes", "ClassModel", "Named") => RamaniModelKind.ClassModel,
      ("TimeWarp.Ramani.Classes", "ObjectModel", "Of") => RamaniModelKind.ObjectModel,
      ("TimeWarp.Ramani.UseCases", "UseCaseModel", "Named") => RamaniModelKind.UseCaseModel,
      ("TimeWarp.Ramani.Interactions", "Interaction", "Named") => RamaniModelKind.Interaction,
      ("TimeWarp.Ramani.Packages", "PackageModel", "Named") => RamaniModelKind.PackageModel,
      _ => null,
    };
  }

  private static string NameArgument(ChainContext chainContext)
  {
    SeparatedSyntaxList<ArgumentSyntax> argumentsSeparatedSyntaxList = chainContext.RootInvocationExpressionSyntax.ArgumentList.Arguments;
    if (argumentsSeparatedSyntaxList.Count == 0)
      return "?";

    ExpressionSyntax expressionSyntax = argumentsSeparatedSyntaxList[0].Expression;
    return chainContext.SemanticModel.GetConstantValue(expressionSyntax, chainContext.CancellationToken).Value as string ?? expressionSyntax.ToString();
  }
}
