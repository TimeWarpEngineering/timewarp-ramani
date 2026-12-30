#region Purpose
// The reader's own diagnostics (RMR001 to RMR015) and the mapping of the models' own diagnostics to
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
// RMR010 Error: a contribution has no source in this compilation.
// RMR011 Error: a contribution has the wrong shape, repeats or forms a cycle.
// RMR012 Warning: a partial read lacks a linked machine.
// RMR013 Error: a required machine is absent.
// RMR014 Error: the linked enumeration and machine disagree on state ids.
// RMR015 Error: a single-diagram view selects multiple machines or interactions.
//
// FromBuilder:
// Each line starting with "XX000: " begins a diagnostic at the same call. Continuation lines stay with
// their message. Text before the first rule, including a refusal with no rule at all, is RMR009.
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
  public const string MissingContribution = "RMR010";
  public const string InvalidContribution = "RMR011";
  public const string MissingMachine = "RMR012";
  public const string RequiredMachine = "RMR013";
  public const string StateMismatch = "RMR014";
  public const string MultipleDefinitions = "RMR015";

  private static readonly Regex RuleIdRegex = new(@"(?:\A|\r?\n)([A-Z]{2,3}[0-9]{3}): ", RegexOptions.CultureInvariant);

  public static RamaniReadDiagnostic Warning(string id, string message, RamaniSourceSpan? ramaniSourceSpan) =>
    new(id, RamaniReadSeverity.Warning, message, ramaniSourceSpan);

  public static RamaniReadDiagnostic Error(string id, string message, RamaniSourceSpan? ramaniSourceSpan) =>
    new(id, RamaniReadSeverity.Error, message, ramaniSourceSpan);

  public static IReadOnlyList<RamaniReadDiagnostic> FromBuilder(Exception exception, RamaniSourceSpan? ramaniSourceSpan)
  {
    string message = exception.Message;
    Match match = RuleIdRegex.Match(message);
    if (!match.Success)
      return [Error(Refused, message, ramaniSourceSpan)];

    List<RamaniReadDiagnostic> diagnostics = [];
    if (match.Index > 0)
      diagnostics.Add(Error(Refused, message[..match.Index], ramaniSourceSpan));

    while (match.Success)
    {
      Match nextMatch = match.NextMatch();
      int start = match.Index + match.Length;
      int end = nextMatch.Success ? nextMatch.Index : message.Length;
      diagnostics.Add(Error(match.Groups[1].Value, message[start..end], ramaniSourceSpan));
      match = nextMatch;
    }

    return diagnostics;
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
