#region Purpose
// One UML conformance finding on an interaction.
#endregion

namespace TimeWarp.Ramani.Interactions;

/// <summary>
/// A conformance finding from <see cref="DefinitionValidator"/>.
/// </summary>
/// <param name="Id">The rule id, such as <c>IN001</c>.</param>
/// <param name="Severity">Whether the finding rejects the interaction.</param>
/// <param name="Message">The finding, including the rule id.</param>
public sealed record ConformanceDiagnostic(string Id, ConformanceSeverity Severity, string Message)
{
  /// <summary>The finding as <c>IN00N: message</c>.</summary>
  public override string ToString() => Message;
}
