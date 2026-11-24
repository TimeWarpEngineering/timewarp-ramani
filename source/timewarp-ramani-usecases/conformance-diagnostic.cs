#region Purpose
// One UML conformance finding on a use case model.
#endregion

namespace TimeWarp.Ramani.UseCases;

/// <summary>
/// A conformance finding from <see cref="DefinitionValidator"/>.
/// </summary>
/// <param name="Id">The rule id, such as <c>UC001</c>.</param>
/// <param name="Severity">Whether the finding rejects the model.</param>
/// <param name="Message">The finding, including the rule id.</param>
public sealed record ConformanceDiagnostic(string Id, ConformanceSeverity Severity, string Message)
{
  /// <summary>The finding as <c>UC00N: message</c>.</summary>
  public override string ToString() => Message;
}
