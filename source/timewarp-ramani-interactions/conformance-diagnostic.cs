#region Purpose
// One UML conformance finding on an interaction.
#endregion

namespace TimeWarp.Ramani.Interactions;

public sealed record ConformanceDiagnostic(string Id, string Message)
{
  public override string ToString() => Message;
}
