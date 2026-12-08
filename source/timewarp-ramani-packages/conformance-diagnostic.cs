#region Purpose
// One UML conformance finding on a package model.
#endregion

namespace TimeWarp.Ramani.Packages;

public sealed record ConformanceDiagnostic(string Id, ConformanceSeverity Severity, string Message)
{
  public override string ToString() => Message;
}
