#region Purpose
// The signal of a journaled step: its type name and, when the host supplied a JSON contract, its payload.
#endregion
#region Design
// 060-005 accepts example.md's "guard facts in the signal payload": ganda's guards read git, GitHub
// and the process table, and 060-004 puts those facts in the signal (MoveDone.MergedToDefault). The
// payload is the record of what the guard saw. Restore never reads it: restore reads the stored
// configuration and does not re-evaluate guards or replay signals. It is there for audit and for a
// later replay-check mode.
// Payload is a JsonElement, written through the host's JsonSerializerOptions (a source-generated
// resolver for its signal types), so nothing here reflects. When the host gives no contract for a
// signal type, Payload is null and only the type name is recorded. TypeName is the CLR full name: a
// renamed signal type changes it, which is harmless to restore (restore does not read signals).
#endregion

namespace TimeWarp.Ramani.Taratibu;

/// <summary>
/// The journaled form of a signal.
/// </summary>
/// <param name="TypeName">The signal's CLR full type name.</param>
/// <param name="Payload">The signal serialized with the host's contract, or null when none was supplied.</param>
public sealed record SignalRecord(string TypeName, JsonElement? Payload);
