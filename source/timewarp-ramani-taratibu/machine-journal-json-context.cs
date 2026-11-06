#region Purpose
// AOT-safe System.Text.Json contract for machine step results.
#endregion
#region Design
// Same options as Taratibu's RoutineIrJsonContext: camelCase, omit null, compact, string enums.
// Public so a durable journal (a file journal, ganda's TaskWorkFileJournal) can write and read the
// Result of a machine step row without reflection.
#endregion

namespace TimeWarp.Ramani.Taratibu;

/// <summary>
/// Source-generated JSON contract for <see cref="MachineStepResult"/>.
/// </summary>
[JsonSourceGenerationOptions(
  PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
  DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
  WriteIndented = false,
  UseStringEnumConverter = true)]
[JsonSerializable(typeof(MachineStepResult))]
public sealed partial class MachineJournalJsonContext : JsonSerializerContext
{
}
