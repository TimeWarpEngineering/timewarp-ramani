#region Purpose
// Options for MachineJournal: nest path, clock, and the host's JSON contract for signal payloads.
#endregion

#region Design
// NestPath:
// Gets the nest path written on every row. Empty for a machine journaled at the root.
//
// TimeProvider:
// Gets the clock for row timestamps. Defaults to TimeProvider.System.
//
// SignalPayloadJsonSerializerOptions:
// Gets the options whose type-info resolver knows the host's signal types (a source-generated
// context). When null, or when it has no contract for a signal type, only the type name is
// recorded.
//
// SignalReader:
// Gets the reader that rebuilds a deferred signal from its journal record on restore.
// Restore refuses a row that holds deferred signals when this is null or returns null for one,
// because dropping an accepted request silently is wrong. The host maps the type name to its
// source-generated JSON contract (no reflection).
#endregion

namespace TimeWarp.Ramani.Taratibu;

public sealed class MachineJournalOptions
{
  public string NestPath { get; init; } = "";

  public TimeProvider TimeProvider { get; init; } = TimeProvider.System;

  public JsonSerializerOptions? SignalPayloadJsonSerializerOptions { get; init; }

  public Func<SignalRecord, ISignal?>? SignalReader { get; init; }
}
