#region Purpose
// Options for MachineJournal: nest path, clock, and the host's JSON contract for signal payloads.
#endregion

namespace TimeWarp.Ramani.Taratibu;

/// <summary>
/// Options for <see cref="MachineJournal{TContext}"/>.
/// </summary>
public sealed class MachineJournalOptions
{
  /// <summary>
  /// Gets the nest path written on every row. Empty for a machine journaled at the root.
  /// </summary>
  public string NestPath { get; init; } = "";

  /// <summary>
  /// Gets the clock for row timestamps. Defaults to <see cref="TimeProvider.System"/>.
  /// </summary>
  public TimeProvider TimeProvider { get; init; } = TimeProvider.System;

  /// <summary>
  /// Gets the options whose type-info resolver knows the host's signal types (a source-generated
  /// context). When null, or when it has no contract for a signal type, only the type name is recorded.
  /// </summary>
  public JsonSerializerOptions? SignalPayloadOptions { get; init; }

  /// <summary>
  /// Gets the reader that rebuilds a deferred signal from its journal record on restore (060-007).
  /// Restore refuses a row that holds deferred signals when this is null or returns null for one,
  /// because dropping an accepted request silently is wrong. The host maps the type name to its
  /// source-generated JSON contract (no reflection).
  /// </summary>
  public Func<SignalRecord, ISignal?>? SignalReader { get; init; }
}
