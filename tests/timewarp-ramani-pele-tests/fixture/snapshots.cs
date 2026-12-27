#region Purpose
// Committed snapshots for the adapter tests: the SVG Pele draws for a machine, and the statements it
// was given, written as text so a reviewer can read the mapping.
#endregion
#region Design
// Verify's file convention, as the Ramani generator tests do (no Verify adapter exists for Jaribu): the value
// is compared with snapshots/<name>.verified.<ext>; on a mismatch the test writes <name>.received.<ext> beside
// it (git-ignored by *.received.*) and fails. To accept, review the diff and copy received over verified.
// SVG snapshots end in .svg, so GitHub shows the committed drawing. Line endings are normalized to \n.
// Dump writes one statement per line in a Mermaid-like form, nested documents indented, with every field
// the adapter sets; it is a reading aid, not a format anything parses.
#endregion

namespace RamaniPeleTests.Fixture;

internal static class Snapshots
{
  private const string SnapshotDirectory = "tests/timewarp-ramani-pele-tests/snapshots";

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

  public static string Dump(IEnumerable<Stmt> statements)
  {
    StringBuilder stringBuilder = new();
    Write(stringBuilder, statements, 0);
    return stringBuilder.ToString();
  }

  public static string FindRepoRoot()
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

  private static void Write(StringBuilder stringBuilder, IEnumerable<Stmt> statements, int depth)
  {
    string indent = new(' ', depth * 2);
    foreach (Stmt statementStmt in statements)
    {
      switch (statementStmt)
      {
        case RelationStmt relationStmt:
          stringBuilder.Append(indent).Append(relationStmt.State1StateStmt.Id).Append(" --> ").Append(relationStmt.State2StateStmt.Id);
          if (relationStmt.Description is not null) stringBuilder.Append(" : ").Append(relationStmt.Description);
          stringBuilder.Append('\n');
          break;
        case StateStmt { StateNote: { } stateNote } stateStmt:
          stringBuilder.Append(indent).Append("note ").Append((stateNote.NotePosition == NotePosition.LeftOf ? "left of" : "right of")).Append(' ').Append(stateStmt.Id).Append(" : ")
            .Append(stateNote.Text.Replace("\n", " | ", StringComparison.Ordinal)).Append('\n');
          break;
        case StateStmt stateStmt:
          stringBuilder.Append(indent).Append("state ").Append(stateStmt.Id).Append(" <").Append(stateStmt.StateType.ToString().ToLowerInvariant()).Append('>');
          if (stateStmt.StateDescription is { } stateDescription)
          {
            stringBuilder.Append(" \"").Append(stateDescription.Text ?? string.Join("\", \"", stateDescription.Lines!)).Append('"');
          }

          if (stateStmt.Doc is { } doc)
          {
            stringBuilder.Append(" {\n");
            Write(stringBuilder, doc, depth + 1);
            stringBuilder.Append(indent).Append('}');
          }

          stringBuilder.Append('\n');
          break;
        case ClassDefStmt classDefStmt:
          stringBuilder.Append(indent).Append("classDef ").Append(classDefStmt.Id).Append(' ').Append(classDefStmt.Classes).Append('\n');
          break;
        case ApplyClassStmt applyClassStmt:
          stringBuilder.Append(indent).Append("class ").Append(applyClassStmt.Id).Append(' ').Append(applyClassStmt.StyleClass).Append('\n');
          break;
        case DirectionStmt directionStmt:
          stringBuilder.Append(indent).Append("direction ").Append(directionStmt.Direction).Append('\n');
          break;
        default:
          stringBuilder.Append(indent).Append(statementStmt.GetType().Name).Append('\n');
          break;
      }
    }
  }
}
