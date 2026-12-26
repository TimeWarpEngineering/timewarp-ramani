#region Purpose
// Equatable record of one diagnostic to report.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal sealed record DiagnosticInfo(DiagnosticDescriptor DiagnosticDescriptor, LocationInfo LocationInfo, EquatableArray<string> MessageArgumentsEquatableArray)
{
  public string Id => DiagnosticDescriptor.Id;

  public static DiagnosticInfo Create(DiagnosticDescriptor diagnosticDescriptor, LocationInfo locationInfo, params string[] messageArguments) =>
    new(diagnosticDescriptor, locationInfo, new EquatableArray<string>(messageArguments.ToImmutableArray()));
}
