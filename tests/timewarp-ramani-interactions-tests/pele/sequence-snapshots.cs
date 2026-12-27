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

  public static string Dump(SequenceDb sequenceDb)
  {
    StringBuilder stringBuilder = new();
    if (sequenceDb.Title is { } title)
    {
      stringBuilder.Append("title ").Append(title).Append('\n');
    }

    foreach (KeyValuePair<string, SequenceActor> actorKeyValuePair in sequenceDb.ActorsOrderedDictionary)
    {
      stringBuilder.Append("actor ").Append(actorKeyValuePair.Key).Append(" \"").Append(actorKeyValuePair.Value.Description).Append("\" ")
        .Append(actorKeyValuePair.Value.SequenceParticipant.ToString().ToLowerInvariant()).Append('\n');
    }

    foreach (KeyValuePair<string, int> createdKeyValuePair in sequenceDb.CreatedActorsOrderedDictionary)
    {
      stringBuilder.Append("create ").Append(createdKeyValuePair.Key).Append(" at ")
        .Append(createdKeyValuePair.Value.ToString(CultureInfo.InvariantCulture)).Append('\n');
    }

    foreach (KeyValuePair<string, int> destroyedKeyValuePair in sequenceDb.DestroyedActorsOrderedDictionary)
    {
      stringBuilder.Append("destroy ").Append(destroyedKeyValuePair.Key).Append(" at ")
        .Append(destroyedKeyValuePair.Value.ToString(CultureInfo.InvariantCulture)).Append('\n');
    }

    foreach (SequenceMessage sequenceMessage in sequenceDb.Messages)
    {
      stringBuilder.Append(sequenceMessage.Id).Append(' ').Append(NameOf(sequenceMessage));
      if (sequenceMessage.From is not null || sequenceMessage.To is not null)
      {
        stringBuilder.Append(' ').Append(sequenceMessage.From ?? "-").Append(" -> ").Append(sequenceMessage.To ?? "-");
      }

      if (!string.IsNullOrEmpty(sequenceMessage.Message))
      {
        stringBuilder.Append(" \"").Append(sequenceMessage.Message).Append('"');
      }

      stringBuilder.Append('\n');
    }

    return stringBuilder.ToString();
  }

  private static string NameOf(SequenceMessage sequenceMessage) => sequenceMessage switch
  {
    { SequenceMessageKind: SequenceMessageKind.Arrow, SequenceArrow: SequenceArrow.Solid } => "solid",
    { SequenceMessageKind: SequenceMessageKind.Arrow, SequenceArrow: SequenceArrow.Dotted } => "dotted",
    { SequenceMessageKind: SequenceMessageKind.Note } => "note",
    { SequenceMessageKind: SequenceMessageKind.Arrow, SequenceArrow: SequenceArrow.SolidCross } => "cross",
    { SequenceMessageKind: SequenceMessageKind.Arrow, SequenceArrow: SequenceArrow.SolidPoint } => "open",
    { SequenceBlock: SequenceBlock.LoopStart } => "loop",
    { SequenceBlock: SequenceBlock.LoopEnd } => "end loop",
    { SequenceBlock: SequenceBlock.AltStart } => "alt",
    { SequenceBlock: SequenceBlock.AltElse } => "else",
    { SequenceBlock: SequenceBlock.AltEnd } => "end alt",
    { SequenceBlock: SequenceBlock.OptStart } => "opt",
    { SequenceBlock: SequenceBlock.OptEnd } => "end opt",
    { SequenceMessageKind: SequenceMessageKind.ActiveStart } => "activate",
    { SequenceMessageKind: SequenceMessageKind.ActiveEnd } => "deactivate",
    { SequenceBlock: SequenceBlock.ParStart } => "par",
    { SequenceBlock: SequenceBlock.ParAnd } => "and",
    { SequenceBlock: SequenceBlock.ParEnd } => "end par",
    { SequenceBlock: SequenceBlock.CriticalStart } => "critical",
    { SequenceBlock: SequenceBlock.CriticalOption } => "option",
    { SequenceBlock: SequenceBlock.CriticalEnd } => "end critical",
    { SequenceBlock: SequenceBlock.BreakStart } => "break",
    { SequenceBlock: SequenceBlock.BreakEnd } => "end break",
    { SequenceBlock: SequenceBlock.RectStart } => "rect",
    { SequenceBlock: SequenceBlock.RectEnd } => "end rect",
    _ => sequenceMessage.SequenceMessageKind.ToString(),
  };

  private static string FindRepoRoot()
  {
    foreach (string start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
    {
      for (DirectoryInfo? directoryInfo = new(start); directoryInfo is not null; directoryInfo = directoryInfo.Parent)
      {
        if (File.Exists(Path.Combine(directoryInfo.FullName, "timewarp-ramani.slnx")))
        {
          return directoryInfo.FullName;
        }
      }
    }

    throw new InvalidOperationException("Could not find timewarp-ramani.slnx above the test output or the working directory.");
  }
}
