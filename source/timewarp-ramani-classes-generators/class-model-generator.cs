#region Purpose
// Incremental source generator for TimeWarp.Ramani class models.
#endregion
#region Design
// Pipeline, the same shape as TimeWarp.Ramani.Generators: locate the chain, interpret it into an
// equatable model, validate, then emit. One chain per containing type. A later chain in that type
// is CM011 and is not emitted. Errors suppress the records so the author sees the class-model
// diagnostic rather than follow-on compiler errors. CM004 (abstract leaf) does not suppress them.
// The conformance fixtures set those error ids to severity none so the runtime throw can be the
// test. A compilation without that override, including the in-process driver, still sees the errors.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

/// <summary>
/// Generates records and enumerations for each <c>ClassModel.Named(...).Build()</c> chain.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class ClassModelGenerator : IIncrementalGenerator
{
  /// <summary>
  /// Registers the locate, interpret, validate and emit pipeline.
  /// </summary>
  /// <param name="context">The generator initialization context.</param>
  public void Initialize(IncrementalGeneratorInitializationContext context)
  {
    IncrementalValuesProvider<ClassModelExtraction> models = context.SyntaxProvider
      .CreateSyntaxProvider
      (
        predicate: static (node, cancellationToken) => ClassModelChainLocator.IsPotentialMatch(node, cancellationToken),
        transform: static (syntaxContext, cancellationToken) => ClassModelChainLocator.Extract(syntaxContext, cancellationToken)
      )
      .Where(static extraction => extraction is not null)
      .Select(static (extraction, _) => extraction!);

    IncrementalValueProvider<ImmutableArray<ClassModelResult>> results = models
      .Collect()
      .Select(static (extractions, _) => Resolve(extractions));

    context.RegisterSourceOutput(results, static (productionContext, modelResults) =>
    {
      foreach (ClassModelResult result in modelResults)
      {
        if (result.Model is ClassModelModel model)
        {
          productionContext.AddSource(model.HintName, ClassModelEmitter.Emit(model));
        }
      }
    });

    context.RegisterSourceOutput(results.Combine(context.CompilationProvider), static (productionContext, input) =>
    {
      (ImmutableArray<ClassModelResult> modelResults, Compilation compilation) = input;
      foreach (ClassModelResult result in modelResults)
      {
        foreach (DiagnosticInfo diagnostic in result.Diagnostics)
        {
          productionContext.ReportDiagnostic(ClassModelDiagnostics.Create(diagnostic, compilation));
        }
      }
    });
  }

  private static ImmutableArray<ClassModelResult> Resolve(ImmutableArray<ClassModelExtraction> extractions)
  {
    HashSet<string> typeKeys = new(StringComparer.Ordinal);
    List<ClassModelResult> results = [];
    IEnumerable<ClassModelExtraction> ordered = extractions
      .OrderBy(static extraction => extraction.FilePath, StringComparer.Ordinal)
      .ThenBy(static extraction => extraction.Position);

    foreach (ClassModelExtraction extraction in ordered)
    {
      List<DiagnosticInfo> diagnostics = [];
      foreach (DiagnosticInfo diagnostic in extraction.Diagnostics)
      {
        diagnostics.Add(diagnostic);
      }

      ClassModelModel? model = extraction.Model;
      if (extraction.TypeKey is string typeKey && model is not null && !typeKeys.Add(typeKey))
      {
        diagnostics.Clear();
        diagnostics.Add
        (
          DiagnosticInfo.Create
          (
            ClassModelDiagnostics.NotGenerated,
            model.Location,
            "'" + typeKey + "' already has a class model chain"
          )
        );
        model = null;
      }

      if (model is not null && !HasError(diagnostics))
      {
        diagnostics.AddRange(GeneratorModelValidator.Validate(model));
      }

      ClassModelModel? emitted = HasError(diagnostics) ? null : model;
      results.Add(new ClassModelResult(emitted, new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutableArray())));
    }

    return results.ToImmutableArray();
  }

  private static bool HasError(List<DiagnosticInfo> diagnostics)
  {
    foreach (DiagnosticInfo diagnostic in diagnostics)
    {
      if (diagnostic.Id != "CM004" && diagnostic.Id != "CM011")
      {
        return true;
      }
    }

    return false;
  }

  private sealed record ClassModelResult(ClassModelModel? Model, EquatableArray<DiagnosticInfo> Diagnostics);
}
