#region Purpose
// Equatable record of one diagnostic to report.
#endregion

namespace TimeWarp.Ramani.Classes.Generators;

internal sealed record DiagnosticInfo(string Id, LocationInfo Location, EquatableArray<string> MessageArguments)
{
  public static DiagnosticInfo Create(DiagnosticDescriptor descriptor, LocationInfo location, params string[] messageArguments) =>
    new(descriptor.Id, location, new EquatableArray<string>(messageArguments.ToImmutableArray()));
}
