#region Purpose
// Incremental source generator for TimeWarp.Ramani class models.
#endregion
#region Design
// The records are for teams that want their class model to define their C# domain types.
// Operation<T> uses the generated record to type-check operation conditions. With ObjectModel.Of
// and Instance<T>, authors can describe linked examples, check them against the model and
// materialize them as records for tests. The same examples document the model as object diagrams.
// Task 001 proposed timewarp-financial's journal entries as the first use case. The task 057
// review found no product using the records yet. Keep this path for model authors and limit
// changes to small fixes until a product uses it.
//
// Pipeline, the same shape as TimeWarp.Ramani.Generators: locate the chain, interpret it into an
// equatable model, validate, then emit. One chain per containing type. A later chain in that type
// is CM011 and is not emitted. Errors suppress the records so the author sees the class-model
// diagnostic rather than follow-on compiler errors. CM004 (abstract leaf) does not suppress them.
// The conformance fixtures set those error ids to severity none so the runtime throw can be the
// test. A compilation without that override, including the in-process driver, still sees the errors.
// The extraction step is tracked by name (ExtractionTrackingName) so a driver test can show that an
// unrelated edit leaves an extracted model, applied stereotypes included, cached.
// The locator, interpreter, equatable model, resolver and validators are not in this project. They
// are linked from timewarp-ramani-classes-generators-sources, the files the
// TimeWarp.Ramani.Classes.Generators.Sources package ships, so this generator reads a model with the
// same code as any generator that compiles that package. Only the emitters live here.
// A model whose chain calls `.Records(RecordEmission.Off)` belongs to another generator. Its source
// output is skipped before the emitter runs, so Ramani emits no record and no enumeration for it.
// Its diagnostics are still reported here, once, so the owning generator need not report them.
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
        predicate: static (syntaxNode, cancellationToken) => ClassModelChainLocator.IsPotentialMatch(syntaxNode, cancellationToken),
        transform: static (generatorSyntaxContext, cancellationToken) => ClassModelChainLocator.Extract(generatorSyntaxContext, cancellationToken)
      )
      .Where(static classModelExtraction => classModelExtraction is not null)
      .Select(static (classModelExtraction, _) => classModelExtraction!)
      .WithTrackingName(ExtractionTrackingName);

    IncrementalValueProvider<ImmutableArray<ClassModelResult>> resultsIncrementalValueProvider = modelsIncrementalValuesProvider
      .Collect()
      .Select(static (extractions, _) => ClassModelResolver.Resolve(extractions));

    context.RegisterSourceOutput(resultsIncrementalValueProvider, static (sourceProductionContext, modelResults) =>
    {
      foreach (ClassModelResult classModelResult in modelResults)
      {
        if (classModelResult.ClassModelModel is ClassModelModel { ClassModelRecordEmission: ClassModelRecordEmission.On } classModelModel)
        {
          sourceProductionContext.AddSource(classModelModel.HintName, ClassModelEmitter.Emit(classModelModel));
        }
      }
    });

    context.RegisterSourceOutput(resultsIncrementalValueProvider.Combine(context.CompilationProvider), static (sourceProductionContext, input) =>
    {
      (ImmutableArray<ClassModelResult> modelResults, Compilation compilation) = input;
      foreach (ClassModelResult classModelResult in modelResults)
      {
        foreach (DiagnosticInfo diagnosticInfo in classModelResult.DiagnosticsEquatableArray)
        {
          sourceProductionContext.ReportDiagnostic(ClassModelDiagnostics.Create(diagnosticInfo, compilation));
        }
      }
    });
  }
}
