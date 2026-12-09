#region Purpose
// Equatable record of one diagnostic to report: descriptor id, location and message arguments.
#endregion
#region Design
// Diagnostic itself is not value-equatable, so interpretation and validation produce DiagnosticInfo
// records and the output stage turns them into Diagnostic objects (RamaniDiagnostics.Create).
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed record DiagnosticInfo(string Id, LocationInfo LocationInfo, EquatableArray<string> MessageArgumentsEquatableArray)
{
  public static DiagnosticInfo Create(DiagnosticDescriptor diagnosticDescriptor, LocationInfo locationInfo, params string[] messageArguments) =>
    new(diagnosticDescriptor.Id, locationInfo, new EquatableArray<string>(messageArguments.ToImmutableArray()));
}
