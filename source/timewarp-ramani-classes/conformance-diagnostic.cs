#region Purpose
// One UML conformance finding on a class model.
#endregion

namespace TimeWarp.Ramani.Classes;

public sealed record ConformanceDiagnostic(string Id, ConformanceSeverity ConformanceSeverity, string Message)
{
  public override string ToString() => Message;
}
