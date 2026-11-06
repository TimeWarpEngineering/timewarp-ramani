#region Purpose
// Incremental source generator for TimeWarp.Ramani state machines.
#endregion
#region Design
// Pipeline (Nuru's shape: locate, interpret, model, validate, emit):
//   1. Locate `Machine.Named<,>(...)...Build()` chains and check their placement (MachineChainLocator).
//   2. Interpret the chain into an equatable MachineModel (MachineInterpreter), so incremental
//      caching holds; read failures are SM012/SM023.
//   3. Validate the model (MachineValidator: SM001, SM002, SM004, SM010).
//   4. Emit one partial half per machine type (MachineEmitter), only when steps 2-3 found no error,
//      so the author sees the Ramani diagnostic rather than follow-on compiler errors. The emitted half
//      includes the machine's Mermaid stateDiagram-v2 constant (MermaidEmitter, 063-001).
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
// Partial files (task 005): submachine resolution, with its Design, is in ramani-generator.submachines.cs.
#endregion

namespace TimeWarp.Ramani.Generators;

/// <summary>
/// Generates the partial machine type for each <c>Machine.Named&lt;TState, TContext&gt;(...)...Build()</c> chain.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed partial class RamaniGenerator : IIncrementalGenerator
{
  /// <summary>
  /// Registers the locate, interpret, validate and emit pipeline.
  /// </summary>
  /// <param name="context">The generator initialization context.</param>
  public void Initialize(IncrementalGeneratorInitializationContext context)
  {
    IncrementalValuesProvider<MachineExtraction> machines = context.SyntaxProvider
      .CreateSyntaxProvider
      (
        predicate: static (node, cancellationToken) => MachineChainLocator.IsPotentialMatch(node, cancellationToken),
        transform: static (syntaxContext, cancellationToken) => MachineChainLocator.Extract(syntaxContext, cancellationToken)
      )
      .Where(static extraction => extraction is not null)
      .Select(static (extraction, _) => extraction!);

    IncrementalValueProvider<ImmutableArray<MachineResult>> results = machines.Collect().Select(static (extractions, _) => Resolve(extractions));

    context.RegisterSourceOutput(results, static (productionContext, machineResults) =>
    {
      foreach (MachineResult result in machineResults)
      {
        if (result.Model is MachineModel model)
        {
          productionContext.AddSource(model.HintName, MachineEmitter.Emit(model));
        }
      }
    });

    // Diagnostics are reported against the real syntax trees, so #pragma warning and .editorconfig
    // severity apply to them. Only this output depends on the compilation; the source output above
    // stays cached on the equatable results.
    context.RegisterSourceOutput(results.Combine(context.CompilationProvider), static (productionContext, input) =>
    {
      (ImmutableArray<MachineResult> machineResults, Compilation compilation) = input;
      foreach (MachineResult result in machineResults)
      {
        foreach (DiagnosticInfo diagnostic in result.Diagnostics)
        {
          productionContext.ReportDiagnostic(RamaniDiagnostics.Create(diagnostic, compilation));
        }
      }
    });
  }

  private static ImmutableArray<MachineResult> Resolve(ImmutableArray<MachineExtraction> extractions)
  {
    List<Resolved> resolved = [];
    HashSet<string> machineTypes = new(StringComparer.Ordinal);
    IEnumerable<MachineExtraction> ordered = extractions
      .OrderBy(static extraction => extraction.FilePath, StringComparer.Ordinal)
      .ThenBy(static extraction => extraction.Position);

    foreach (MachineExtraction extraction in ordered)
    {
      List<DiagnosticInfo> diagnostics = [.. extraction.Diagnostics];
      MachineModel? model = extraction.Model;
      if (extraction.TypeKey is string typeKey && model is not null && !machineTypes.Add(typeKey))
      {
        diagnostics.Clear();
        diagnostics.Add
        (
          DiagnosticInfo.Create
          (
            RamaniDiagnostics.NotGenerated,
            model.Location,
            $"'{typeKey}' already has a machine chain; put each machine in its own partial class"
          )
        );
        model = null;
      }

      if (model is not null && !HasError(diagnostics))
      {
        diagnostics.AddRange(MachineValidator.Validate(model));
      }

      resolved.Add(new Resolved(extraction.TypeKey, model, diagnostics));
    }

    ResolveSubmachines(resolved);

    ImmutableArray<MachineResult>.Builder results = ImmutableArray.CreateBuilder<MachineResult>();
    foreach (Resolved entry in resolved)
    {
      results.Add(new MachineResult(HasError(entry.Diagnostics) ? null : entry.Model, new EquatableArray<DiagnosticInfo>(entry.Diagnostics.ToImmutableArray())));
    }

    return results.ToImmutable();
  }

  private static bool HasError(List<DiagnosticInfo> diagnostics) =>
    diagnostics.Any(static diagnostic => RamaniDiagnostics.SeverityOf(diagnostic) == DiagnosticSeverity.Error);

  private sealed record MachineResult(MachineModel? Model, EquatableArray<DiagnosticInfo> Diagnostics);

  private sealed class Resolved(string? typeKey, MachineModel? model, List<DiagnosticInfo> diagnostics)
  {
    public string? TypeKey { get; } = typeKey;

    public MachineModel? Model { get; set; } = model;

    public List<DiagnosticInfo> Diagnostics { get; } = diagnostics;
  }
}
