#region Purpose
// A durable IJournal for tests: JSON beside a temp kitchen, so a "restart" is a new journal instance
// loading the same file.
#endregion
#region Design
// Copies the approach of ganda's TaskWorkFileJournal without referencing ganda: one JSON file of
// records, loaded on open and rewritten on each append; unique by NestPath plus node id (a duplicate
// throws, like InMemoryJournal); event id, timestamp, result hash and previous-entry hash are written
// when the entry has them. The Result is tagged: a MachineStepResult is written through
// MachineJournalJsonContext and loads back as a JsonElement, which MachineJournalRow reads.
// Test-only: a Taratibu file journal is a follow-up (060-005 Results), not this task.
#endregion

namespace RamaniJournalTests;

public sealed class MachineFileJournal : IJournal
{
  private readonly string Path;
  private readonly List<JournalEntry> Stored = [];
  private readonly HashSet<string> Keys = new(StringComparer.Ordinal);

  public MachineFileJournal(string path)
  {
    Path = path;
    if (File.Exists(path))
    {
      Load();
    }
  }

  public IReadOnlyList<JournalEntry> Entries => [.. Stored];

  public Task AppendAsync(JournalEntry entry, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(entry);
    if (!Keys.Add(Key(entry)))
    {
      throw new InvalidOperationException($"Duplicate journal entry for node '{entry.NodeId}'.");
    }

    Stored.Add(entry);
    return File.WriteAllBytesAsync(Path, Serialize(), cancellationToken);
  }

  private static string Key(JournalEntry journalEntry) => $"{journalEntry.NestPath}\u001f{journalEntry.NodeId}";

  private byte[] Serialize()
  {
    using MemoryStream memoryStream = new();
    using (Utf8JsonWriter utf8JsonWriter = new(memoryStream, new JsonWriterOptions { Indented = true }))
    {
      utf8JsonWriter.WriteStartArray();
      foreach (JournalEntry journalEntry in Stored)
      {
        utf8JsonWriter.WriteStartObject();
        utf8JsonWriter.WriteNumber("eventId", journalEntry.EventId);
        if (journalEntry.Timestamp is DateTimeOffset timestamp)
        {
          utf8JsonWriter.WriteString("timestamp", timestamp);
        }

        utf8JsonWriter.WriteString("nodeId", journalEntry.NodeId);
        utf8JsonWriter.WriteString("kind", journalEntry.Kind.ToString());
        utf8JsonWriter.WriteString("nestPath", journalEntry.NestPath);
        if (journalEntry.ResultHash is not null)
        {
          utf8JsonWriter.WriteString("resultHash", journalEntry.ResultHash);
        }

        if (journalEntry.PreviousEntryHash is not null)
        {
          utf8JsonWriter.WriteString("previousEntryHash", journalEntry.PreviousEntryHash);
        }

        if (journalEntry.Result is MachineStepResult stepMachineStepResult)
        {
          utf8JsonWriter.WriteString("resultType", "machine-step");
          utf8JsonWriter.WritePropertyName("result");
          JsonSerializer.Serialize(utf8JsonWriter, stepMachineStepResult, MachineJournalJsonContext.Default.MachineStepResult);
        }
        else if (journalEntry.Result is JsonElement element)
        {
          utf8JsonWriter.WriteString("resultType", "machine-step");
          utf8JsonWriter.WritePropertyName("result");
          element.WriteTo(utf8JsonWriter);
        }
        else if (journalEntry.Result is not null)
        {
          throw new NotSupportedException($"Result type {journalEntry.Result.GetType().Name} is not tagged in this test journal.");
        }

        utf8JsonWriter.WriteEndObject();
      }

      utf8JsonWriter.WriteEndArray();
    }

    return memoryStream.ToArray();
  }

  private void Load()
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllBytes(Path));
    foreach (JsonElement record in jsonDocument.RootElement.EnumerateArray())
    {
      JournalEntry journalEntry = new()
      {
        EventId = record.GetProperty("eventId").GetInt32(),
        Timestamp = record.TryGetProperty("timestamp", out JsonElement timestamp) ? timestamp.GetDateTimeOffset() : null,
        NodeId = record.GetProperty("nodeId").GetString()!,
        Kind = Enum.Parse<NodeKind>(record.GetProperty("kind").GetString()!),
        NestPath = record.GetProperty("nestPath").GetString()!,
        ResultHash = record.TryGetProperty("resultHash", out JsonElement resultHash) ? resultHash.GetString() : null,
        PreviousEntryHash = record.TryGetProperty("previousEntryHash", out JsonElement previous) ? previous.GetString() : null,
        Result = record.TryGetProperty("result", out JsonElement result) ? result.Clone() : null,
      };
      Keys.Add(Key(journalEntry));
      Stored.Add(journalEntry);
    }
  }
}
