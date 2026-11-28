#region Purpose
// One UML conformance finding on a package model.
#endregion

namespace TimeWarp.Ramani.Packages;

/// <summary>
/// A conformance finding from <see cref="DefinitionValidator"/>.
/// </summary>
/// <param name="Id">The rule id, such as <c>PK001</c>.</param>
/// <param name="Severity">Whether the finding rejects the model.</param>
/// <param name="Message">The finding, including the rule id.</param>
public sealed record ConformanceDiagnostic(string Id, ConformanceSeverity Severity, string Message)
{
  /// <summary>The finding as <c>PK00N: message</c>.</summary>
  public override string ToString() => Message;
}
