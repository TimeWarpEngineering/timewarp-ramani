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
// The extraction step is tracked by name (ExtractionTrackingName) so a driver test can show that an
// unrelated edit leaves an extracted model, applied stereotypes included, cached.
//
// ClassModelGenerator:
// Generates records and enumerations for each `ClassModel.Named(...).Build()` chain.
//
// Initialize:
// Registers the locate, interpret, validate and emit pipeline.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

[Generator(LanguageNames.CSharp)]
public sealed class ClassModelGenerator : IIncrementalGenerator
{
  internal const string ExtractionTrackingName = "ClassModelExtraction";

  public void Initialize(IncrementalGeneratorInitializationContext context)
  {
    IncrementalValuesProvider<ClassModelExtraction> modelsIncrementalValuesProvider = context.SyntaxProvider
      .CreateSyntaxProvider
      (
        predicate: static (node, cancellationToken) => ClassModelChainLocator.IsPotentialMatch(node, cancellationToken),
        transform: static (syntaxContext, cancellationToken) => ClassModelChainLocator.Extract(syntaxContext, cancellationToken)
      )
      .Where(static extraction => extraction is not null)
      .Select(static (extraction, _) => extraction!)
      .WithTrackingName(ExtractionTrackingName);

    IncrementalValueProvider<ImmutableArray<ClassModelResult>> resultsIncrementalValueProvider = modelsIncrementalValuesProvider
      .Collect()
      .Select(static (extractions, _) => Resolve(extractions));

    context.RegisterSourceOutput(resultsIncrementalValueProvider, static (productionContext, modelResults) =>
    {
      foreach (ClassModelResult classModelResult in modelResults)
      {
        if (classModelResult.ClassModelModel is ClassModelModel classModelModel)
        {
          productionContext.AddSource(classModelModel.HintName, ClassModelEmitter.Emit(classModelModel));
        }
      }
    });

    context.RegisterSourceOutput(resultsIncrementalValueProvider.Combine(context.CompilationProvider), static (productionContext, input) =>
    {
      (ImmutableArray<ClassModelResult> modelResults, Compilation compilation) = input;
      foreach (ClassModelResult classModelResult in modelResults)
      {
        foreach (DiagnosticInfo diagnosticInfo in classModelResult.DiagnosticsEquatableArray)
        {
          productionContext.ReportDiagnostic(ClassModelDiagnostics.Create(diagnosticInfo, compilation));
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

    foreach (ClassModelExtraction classModelExtraction in ordered)
    {
      List<DiagnosticInfo> diagnostics = [];
      foreach (DiagnosticInfo diagnosticInfo in classModelExtraction.DiagnosticsEquatableArray)
      {
        diagnostics.Add(diagnosticInfo);
      }

      ClassModelModel? classModelModel = classModelExtraction.ClassModelModel;
      if (classModelExtraction.TypeKey is string typeKey && classModelModel is not null && !typeKeys.Add(typeKey))
      {
        diagnostics.Clear();
        diagnostics.Add
        (
          DiagnosticInfo.Create
          (
            ClassModelDiagnostics.NotGeneratedDiagnosticDescriptor,
            classModelModel.LocationInfo,
            "'" + typeKey + "' already has a class model chain"
          )
        );
        classModelModel = null;
      }

      if (classModelModel is not null && !HasError(diagnostics))
      {
        diagnostics.AddRange(GeneratorModelValidator.Validate(classModelModel));
      }

      ClassModelModel? emittedClassModelModel = HasError(diagnostics) ? null : classModelModel;
      results.Add(new ClassModelResult(emittedClassModelModel, new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutableArray())));
    }

    return results.ToImmutableArray();
  }

  private static bool HasError(List<DiagnosticInfo> diagnostics)
  {
    foreach (DiagnosticInfo diagnosticInfo in diagnostics)
    {
      if (diagnosticInfo.Id != "CM004" && diagnosticInfo.Id != "CM011")
      {
        return true;
      }
    }

    return false;
  }

  private sealed record ClassModelResult(ClassModelModel? ClassModelModel, EquatableArray<DiagnosticInfo> DiagnosticsEquatableArray);
}
