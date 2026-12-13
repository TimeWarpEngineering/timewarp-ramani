#region Purpose
// The reader's own diagnostics (RMR001 to RMR009) and the mapping of the models' own diagnostics to
// RamaniReadDiagnostic.
#endregion
#region Design
// RMR001 Warning: an argument is not a compile-time value, and the call returns the builder it was called on, so
//   the reader skips that one call and reads on. `.BoundTo(Ledger())` with a Ledger() the reader cannot follow is
//   this case.
// RMR002 Error: an argument is not a compile-time value, and the chain cannot go on without the call (it starts
//   a nested builder, or names the model).
// RMR003 Error: a call does not bind, so the compiler reports the real error and the reader stops.
// RMR004 Error: the call is not one the static reader knows for that builder.
// RMR005 Error: a configure lambda is not a chain of calls on its parameter.
// RMR006 Warning: an object model value or instance name is not a constant, so it is drawn as written.
// RMR007 Warning: an object model's class model argument cannot be followed to a ClassModel chain, so links are
//   drawn without association ends.
// RMR008 Warning: an object link names a role no association end has, or a target no instance has.
// RMR009 Error: a builder refused a call or the Build, and its message carries no rule id.
//
// FromBuilder:
// A builder exception as a diagnostic. The validators throw "XX000: text", so the id is the message's own.
//
// FromRoslyn:
// A generator Diagnostic (SM, CM) as a reader diagnostic.
#endregion

namespace TimeWarp.Ramani.Roslyn;

internal static class ReaderDiagnostics
{
  public const string SkippedCall = "RMR001";
  public const string UnreadableArgument = "RMR002";
  public const string UnboundCall = "RMR003";
  public const string UnknownCall = "RMR004";
  public const string UnreadableLambda = "RMR005";
  public const string DrawnAsWritten = "RMR006";
  public const string UnreadableClassModel = "RMR007";
  public const string UnresolvedLink = "RMR008";
  public const string Refused = "RMR009";

  private static readonly Regex RuleIdRegex = new("^([A-Z]{2,3}[0-9]{3}): ", RegexOptions.CultureInvariant);

  public static RamaniReadDiagnostic Warning(string id, string message, RamaniSourceSpan? ramaniSourceSpan) =>
    new(id, RamaniReadSeverity.Warning, message, ramaniSourceSpan);

  public static RamaniReadDiagnostic Error(string id, string message, RamaniSourceSpan? ramaniSourceSpan) =>
    new(id, RamaniReadSeverity.Error, message, ramaniSourceSpan);

  public static RamaniReadDiagnostic FromBuilder(Exception exception, RamaniSourceSpan? ramaniSourceSpan)
  {
    Match match = RuleIdRegex.Match(exception.Message);
    return match.Success
      ? Error(match.Groups[1].Value, exception.Message[match.Length..], ramaniSourceSpan)
      : Error(Refused, exception.Message, ramaniSourceSpan);
  }

  public static RamaniReadDiagnostic FromConformance(string id, bool isError, string message, RamaniSourceSpan? ramaniSourceSpan)
  {
    string text = message.StartsWith(id + ": ", StringComparison.Ordinal) ? message[(id.Length + 2)..] : message;
    return new RamaniReadDiagnostic(id, isError ? RamaniReadSeverity.Error : RamaniReadSeverity.Warning, text, ramaniSourceSpan);
  }

  public static RamaniReadDiagnostic FromRoslyn(Diagnostic diagnostic)
  {
    RamaniReadSeverity ramaniReadSeverity = diagnostic.Severity switch
    {
      DiagnosticSeverity.Error => RamaniReadSeverity.Error,
      DiagnosticSeverity.Warning => RamaniReadSeverity.Warning,
      _ => RamaniReadSeverity.Info,
    };
    RamaniSourceSpan? ramaniSourceSpan = diagnostic.Location.IsInSource ? RamaniSourceSpan.From(diagnostic.Location) : null;
    return new RamaniReadDiagnostic(diagnostic.Id, ramaniReadSeverity, diagnostic.GetMessage(CultureInfo.InvariantCulture), ramaniSourceSpan);
  }
}
