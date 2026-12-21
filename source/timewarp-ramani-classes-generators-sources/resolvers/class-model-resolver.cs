#region Purpose
// Turns the extracted chains of one compilation into the models a generator may use, with their diagnostics.
#endregion
#region Design
// Shared by ClassModelGenerator and any generator that compiles TimeWarp.Ramani.Classes.Generators.Sources,
// so both agree on which models are usable. Extractions are ordered by file path and position, so the
// result does not depend on the order the driver collected them in. One chain per containing type: a
// later chain in that type is CM011 and has no model. A model with an error diagnostic is validated no
// further and has no model either. CM004 (abstract leaf) and CM011 do not count as errors, so the model
// stays. Validation (GeneratorModelValidator) runs only on a model with no error from the interpreter.
// The result keeps every diagnostic, so the generator that reports them reports each one once.
// Record emission (ClassModelModel.ClassModelRecordEmission) is not decided here. The model is usable either way;
// whether Ramani emits records for it is the emitter's choice.
//
// ClassModelResult:
// One extraction after resolution. ClassModelModel is null when the model must not be used.
//
// Resolve:
// Resolves every extraction of a compilation, in file and position order.
//
// HasError:
// True when a diagnostic other than CM004 or CM011 is present.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal sealed record ClassModelResult(ClassModelModel? ClassModelModel, EquatableArray<DiagnosticInfo> DiagnosticsEquatableArray);

internal static class ClassModelResolver
{
  public static ImmutableArray<ClassModelResult> Resolve(ImmutableArray<ClassModelExtraction> extractions)
  {
    HashSet<string> typeKeys = new(StringComparer.Ordinal);
    List<ClassModelResult> results = [];
    IEnumerable<ClassModelExtraction> ordered = extractions
      .OrderBy(static classModelExtraction => classModelExtraction.FilePath, StringComparer.Ordinal)
      .ThenBy(static classModelExtraction => classModelExtraction.Position);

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

      ClassModelModel? usableClassModelModel = HasError(diagnostics) ? null : classModelModel;
      results.Add(new ClassModelResult(usableClassModelModel, new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutableArray())));
    }

    return results.ToImmutableArray();
  }

  public static bool HasError(IEnumerable<DiagnosticInfo> diagnostics)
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
}
