#region Purpose
// Report all errors that prevent a model from being built, in validator order.
#endregion

namespace TimeWarp.Ramani.Classes;

internal static class BuildErrors
{
  internal static void ThrowIfAny(IReadOnlyList<ConformanceDiagnostic> diagnostics, string? nonBlockingId = null)
  {
    string errors = string.Join
    (
      Environment.NewLine,
      diagnostics.Where(conformanceDiagnostic => conformanceDiagnostic.ConformanceSeverity == ConformanceSeverity.Error && conformanceDiagnostic.Id != nonBlockingId)
    );
    if (errors.Length > 0)
    {
      throw new InvalidOperationException(errors);
    }
  }
}
