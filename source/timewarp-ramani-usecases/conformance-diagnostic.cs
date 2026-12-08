#region Purpose
// One UML conformance finding on a use case model.
#endregion

namespace TimeWarp.Ramani.UseCases;

public sealed record ConformanceDiagnostic(string Id, ConformanceSeverity ConformanceSeverity, string Message)
{
  public override string ToString() => Message;
}
