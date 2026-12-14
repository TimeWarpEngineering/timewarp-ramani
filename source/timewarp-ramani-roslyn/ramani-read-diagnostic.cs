#region Purpose
// One diagnostic about a read model: its id, severity, message, and where it points.
#endregion
#region Design
// The id is the one the rule already has: SM and CM from the generators, UC, IA, PK and OM from the run-time
// validators, and RMR for the reader's own findings (ReaderDiagnostics). RamaniSourceSpan is null only when the rule
// has no location.
#endregion

namespace TimeWarp.Ramani.Roslyn;

public sealed record RamaniReadDiagnostic(string Id, RamaniReadSeverity RamaniReadSeverity, string Message, RamaniSourceSpan? RamaniSourceSpan)
{
  public override string ToString() =>
    (RamaniSourceSpan is null ? string.Empty : RamaniSourceSpan + ": ") + RamaniReadSeverity.ToString().ToLowerInvariant() + " " + Id + ": " + Message;
}
