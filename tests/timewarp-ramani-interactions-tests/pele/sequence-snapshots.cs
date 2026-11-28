#region Purpose
// Committed snapshots for the sequence-diagram tests: the SVG PeleRenderer.RenderSequence draws, and the
// SequenceDb it was given, written as text so a reviewer can read the mapping.
#endregion
#region Design
// The same Verify file convention as tests/timewarp-ramani-pele-tests/fixture/snapshots.cs (no Verify adapter
// exists for Jaribu): the value is compared with snapshots/<name>.verified.<ext>; on a mismatch the test
// writes <name>.received.<ext> beside it (git-ignored by *.received.*) and fails. To accept, review the diff
// and copy received over verified. SVG snapshots end in .svg, so GitHub shows the committed drawing. Line
// endings are normalized to \n.
// Dump writes the title, each actor, create and destroy indexes, and every message in order. It is a
// reading aid, not a format anything parses.
#endregion

using System.Globalization;
using System.Text;
using TimeWarp.Pele.Diagrams.Sequence;

namespace TimeWarp.Ramani.Interactions.Tests;

internal static class SequenceSnapshots
{
  private const string SnapshotDirectory = "tests/timewarp-ramani-interactions-tests/snapshots";

  public static async Task Match(string received, string name, string extension)
  {
    string directory = Path.Combine(FindRepoRoot(), SnapshotDirectory);
    string verifiedPath = Path.Combine(directory, $"{name}.verified.{extension}");
    string receivedPath = Path.Combine(directory, $"{name}.received.{extension}");
    received = received.Replace("\r\n", "\n", StringComparison.Ordinal);
    string verified = File.Exists(verifiedPath)
      ? (await File.ReadAllTextAsync(verifiedPath)).Replace("\r\n", "\n", StringComparison.Ordinal)
      : string.Empty;

    if (received != verified)
    {
      Directory.CreateDirectory(directory);
      await File.WriteAllTextAsync(receivedPath, received);
    }
    else if (File.Exists(receivedPath))
    {
      File.Delete(receivedPath);
    }

    received.ShouldBe(verified, $"Output differs from the snapshot. Review {receivedPath} and copy it over {verifiedPath} to accept.");
  }

  public static string Dump(SequenceDb db)
  {
    StringBuilder text = new();
    if (db.Title is { } title)
    {
      text.Append("title ").Append(title).Append('\n');
    }

    foreach (KeyValuePair<string, SequenceActor> actor in db.Actors)
    {
      text.Append("actor ").Append(actor.Key).Append(" \"").Append(actor.Value.Description).Append("\" ")
        .Append(actor.Value.Type).Append('\n');
    }

    foreach (KeyValuePair<string, int> created in db.CreatedActors)
    {
      text.Append("create ").Append(created.Key).Append(" at ")
        .Append(created.Value.ToString(CultureInfo.InvariantCulture)).Append('\n');
    }

    foreach (KeyValuePair<string, int> destroyed in db.DestroyedActors)
    {
      text.Append("destroy ").Append(destroyed.Key).Append(" at ")
        .Append(destroyed.Value.ToString(CultureInfo.InvariantCulture)).Append('\n');
    }

    foreach (SequenceMessage message in db.Messages)
    {
      text.Append(message.Id).Append(' ').Append(NameOf(message.Type));
      if (message.From is not null || message.To is not null)
      {
        text.Append(' ').Append(message.From ?? "-").Append(" -> ").Append(message.To ?? "-");
      }

      if (!string.IsNullOrEmpty(message.Message))
      {
        text.Append(" \"").Append(message.Message).Append('"');
      }

      text.Append('\n');
    }

    return text.ToString();
  }

  private static string NameOf(int? type) => type switch
  {
    SequenceLineType.Solid => "solid",
    SequenceLineType.Dotted => "dotted",
    SequenceLineType.Note => "note",
    SequenceLineType.SolidCross => "cross",
    SequenceLineType.SolidPoint => "open",
    SequenceLineType.LoopStart => "loop",
    SequenceLineType.LoopEnd => "end loop",
    SequenceLineType.AltStart => "alt",
    SequenceLineType.AltElse => "else",
    SequenceLineType.AltEnd => "end alt",
    SequenceLineType.OptStart => "opt",
    SequenceLineType.OptEnd => "end opt",
    SequenceLineType.ActiveStart => "activate",
    SequenceLineType.ActiveEnd => "deactivate",
    SequenceLineType.ParStart => "par",
    SequenceLineType.ParAnd => "and",
    SequenceLineType.ParEnd => "end par",
    SequenceLineType.CriticalStart => "critical",
    SequenceLineType.CriticalOption => "option",
    SequenceLineType.CriticalEnd => "end critical",
    SequenceLineType.BreakStart => "break",
    SequenceLineType.BreakEnd => "end break",
    SequenceLineType.RectStart => "rect",
    SequenceLineType.RectEnd => "end rect",
    _ => type?.ToString(CultureInfo.InvariantCulture) ?? "none",
  };

  private static string FindRepoRoot()
  {
    foreach (string start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
    {
      for (DirectoryInfo? directory = new(start); directory is not null; directory = directory.Parent)
      {
        if (File.Exists(Path.Combine(directory.FullName, "timewarp-ramani.slnx")))
        {
          return directory.FullName;
        }
      }
    }

    throw new InvalidOperationException("Could not find timewarp-ramani.slnx above the test output or the working directory.");
  }
}
