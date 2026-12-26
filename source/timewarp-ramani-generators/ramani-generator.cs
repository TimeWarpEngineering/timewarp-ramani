#region Purpose
// Incremental source generator for TimeWarp.Ramani state machines.
#endregion
#region Design
// Pipeline (Nuru's shape: locate, interpret, model, validate, emit):
//   1. Locate `Machine.Named<,>(...)...Build()` chains and check their placement (MachineChainLocator).
//   2. Interpret the chain into an equatable MachineModel (MachineInterpreter), so incremental
//      caching holds.
//   3. Validate the model (MachineValidator) and resolve submachines across chains.
//   4. Emit one partial half per machine type (MachineEmitter), only when steps 2-3 found no error,
//      so the author sees the Ramani diagnostic rather than follow-on compiler errors. The emitted half
//      includes the machine's Mermaid stateDiagram-v2 constant (MermaidEmitter).
//
// Decision (c), 060-001: Ramani has its own generator and copies Nuru's patterns (syntax-provider
// locator, equatable models, emitter classes, in-process driver tests) rather than sharing a
// package with Nuru. The two DSLs share no model types; the only cheap shared piece in the code is
// EquatableArray, about 40 lines, which does not justify a cross-repo package and its release
// coupling. Revisit if a third TimeWarp generator needs the same interpreter scaffolding.
//
// One chain per type (decision (b)). Chains are ordered by file path and position; the first chain
// in a type generates and every later chain in the same type gets SM022.
//
// Partial files: submachine resolution, with its Design, is in ramani-generator.submachines.cs.
//
// RamaniGenerator:
// Generates the partial machine type for each `Machine.Named<TState, TContext>(...)...Build()`
// chain.
//
// Initialize:
// Resolve references across the whole compilation, then compare each result by value.
// Diagnostics are reported against the real syntax trees, so #pragma warning and .editorconfig
// severity apply to them. Source emission depends on the machine result and whether the compilation
// references Pele. Track their combined value so cache tests can identify the source output.
#endregion

namespace TimeWarp.Ramani.Generators;

[Generator(LanguageNames.CSharp)]
public sealed partial class RamaniGenerator : IIncrementalGenerator
{
  public void Initialize(IncrementalGeneratorInitializationContext context)
  {
    IncrementalValuesProvider<MachineExtraction> machinesIncrementalValuesProvider = context.SyntaxProvider
      .CreateSyntaxProvider
      (
        predicate: static (syntaxNode, cancellationToken) => MachineChainLocator.IsPotentialMatch(syntaxNode, cancellationToken),
        transform: static (generatorSyntaxContext, cancellationToken) => MachineChainLocator.Extract(generatorSyntaxContext, cancellationToken)
      )
      .Where(static machineExtraction => machineExtraction is not null)
      .Select(static (machineExtraction, _) => machineExtraction!);

    IncrementalValuesProvider<MachineResult> resultsIncrementalValuesProvider = machinesIncrementalValuesProvider.Collect()
      .SelectMany(static (extractions, _) => Resolve(extractions));

    IncrementalValueProvider<bool> drawDiagramsIncrementalValueProvider = context.CompilationProvider.Select(static (compilation, _) =>
      compilation.GetTypeByMetadataName("TimeWarp.Ramani.Pele.StateDiagramDefinition") is not null);

    IncrementalValuesProvider<(MachineResult Left, bool Right)> sourceIncrementalValuesProvider = resultsIncrementalValuesProvider
      .Combine(drawDiagramsIncrementalValueProvider)
      .WithTrackingName("MachineResult");

    context.RegisterSourceOutput(sourceIncrementalValuesProvider, static (sourceProductionContext, input) =>
    {
      if (input.Left.MachineModel is MachineModel machineModel)
      {
        sourceProductionContext.AddSource(machineModel.HintName, MachineEmitter.Emit(machineModel, input.Right));
      }
    });

    context.RegisterSourceOutput(resultsIncrementalValuesProvider.Combine(context.CompilationProvider), static (sourceProductionContext, input) =>
    {
      foreach (DiagnosticInfo diagnosticInfo in input.Left.DiagnosticsEquatableArray)
      {
        sourceProductionContext.ReportDiagnostic(RamaniDiagnostics.Create(diagnosticInfo, input.Right));
      }
    });
  }

  private static ImmutableArray<MachineResult> Resolve(ImmutableArray<MachineExtraction> extractions)
  {
    List<Resolved> resolved = [];
    HashSet<string> machineTypes = new(StringComparer.Ordinal);
    IEnumerable<MachineExtraction> ordered = extractions
      .OrderBy(static machineExtraction => machineExtraction.FilePath, StringComparer.Ordinal)
      .ThenBy(static machineExtraction => machineExtraction.Position);

    foreach (MachineExtraction machineExtraction in ordered)
    {
      List<DiagnosticInfo> diagnostics = [.. machineExtraction.DiagnosticsEquatableArray];
      MachineModel? machineModel = machineExtraction.MachineModel;
      if (machineExtraction.TypeKey is string typeKey && machineModel is not null && !machineTypes.Add(typeKey))
      {
        diagnostics.Clear();
        diagnostics.Add
        (
          DiagnosticInfo.Create
          (
            RamaniDiagnostics.NotGeneratedDiagnosticDescriptor,
            machineModel.LocationInfo,
            $"'{typeKey}' already has a machine chain; put each machine in its own partial class"
          )
        );
        machineModel = null;
      }

      if (machineModel is not null && !HasError(diagnostics))
      {
        diagnostics.AddRange(MachineValidator.Validate(machineModel));
      }

      resolved.Add(new Resolved(machineExtraction.TypeKey, machineModel, diagnostics));
    }

    ResolveSubmachines(resolved);

    ImmutableArray<MachineResult>.Builder resultsBuilder = ImmutableArray.CreateBuilder<MachineResult>();
    foreach (Resolved entryResolved in resolved)
    {
      resultsBuilder.Add(new MachineResult(HasError(entryResolved.Diagnostics) ? null : entryResolved.MachineModel, new EquatableArray<DiagnosticInfo>(entryResolved.Diagnostics.ToImmutableArray())));
    }

    return resultsBuilder.ToImmutable();
  }

  private static bool HasError(List<DiagnosticInfo> diagnostics) =>
    diagnostics.Any(static diagnosticInfo => RamaniDiagnostics.SeverityOf(diagnosticInfo) == DiagnosticSeverity.Error);

  private sealed record MachineResult(MachineModel? MachineModel, EquatableArray<DiagnosticInfo> DiagnosticsEquatableArray);

  private sealed class Resolved(string? typeKey, MachineModel? machineModel, List<DiagnosticInfo> diagnostics)
  {
    public string? TypeKey { get; } = typeKey;

    public MachineModel? MachineModel { get; set; } = machineModel;

    public List<DiagnosticInfo> Diagnostics { get; } = diagnostics;
  }
}
