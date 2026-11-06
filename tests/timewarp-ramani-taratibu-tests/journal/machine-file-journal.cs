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

  private static string Key(JournalEntry entry) => $"{entry.NestPath}\u001f{entry.NodeId}";

  private byte[] Serialize()
  {
    using MemoryStream stream = new();
    using (Utf8JsonWriter writer = new(stream, new JsonWriterOptions { Indented = true }))
    {
      writer.WriteStartArray();
      foreach (JournalEntry entry in Stored)
      {
        writer.WriteStartObject();
        writer.WriteNumber("eventId", entry.EventId);
        if (entry.Timestamp is DateTimeOffset timestamp)
        {
          writer.WriteString("timestamp", timestamp);
        }

        writer.WriteString("nodeId", entry.NodeId);
        writer.WriteString("kind", entry.Kind.ToString());
        writer.WriteString("nestPath", entry.NestPath);
        if (entry.ResultHash is not null)
        {
          writer.WriteString("resultHash", entry.ResultHash);
        }

        if (entry.PreviousEntryHash is not null)
        {
          writer.WriteString("previousEntryHash", entry.PreviousEntryHash);
        }

        if (entry.Result is MachineStepResult step)
        {
          writer.WriteString("resultType", "machine-step");
          writer.WritePropertyName("result");
          JsonSerializer.Serialize(writer, step, MachineJournalJsonContext.Default.MachineStepResult);
        }
        else if (entry.Result is JsonElement element)
        {
          writer.WriteString("resultType", "machine-step");
          writer.WritePropertyName("result");
          element.WriteTo(writer);
        }
        else if (entry.Result is not null)
        {
          throw new NotSupportedException($"Result type {entry.Result.GetType().Name} is not tagged in this test journal.");
        }

        writer.WriteEndObject();
      }

      writer.WriteEndArray();
    }

    return stream.ToArray();
  }

  private void Load()
  {
    using JsonDocument document = JsonDocument.Parse(File.ReadAllBytes(Path));
    foreach (JsonElement record in document.RootElement.EnumerateArray())
    {
      JournalEntry entry = new()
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
      Keys.Add(Key(entry));
      Stored.Add(entry);
    }
  }
}
