#region Purpose
// Committed snapshots for the adapter tests (064-009): the SVG Pele draws for a machine, and the statements it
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
    StringBuilder text = new();
    Write(text, statements, 0);
    return text.ToString();
  }

  public static string FindRepoRoot()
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

  private static void Write(StringBuilder text, IEnumerable<Stmt> statements, int depth)
  {
    string indent = new(' ', depth * 2);
    foreach (Stmt statement in statements)
    {
      switch (statement)
      {
        case RelationStmt relation:
          text.Append(indent).Append(relation.State1.Id).Append(" --> ").Append(relation.State2.Id);
          if (relation.Description is not null) text.Append(" : ").Append(relation.Description);
          text.Append('\n');
          break;
        case StateStmt { Note: { } note } state:
          text.Append(indent).Append("note ").Append(note.Position).Append(' ').Append(state.Id).Append(" : ")
            .Append(note.Text.Replace("\n", " | ", StringComparison.Ordinal)).Append('\n');
          break;
        case StateStmt state:
          text.Append(indent).Append("state ").Append(state.Id).Append(" <").Append(state.Type).Append('>');
          if (state.Description is { } description)
          {
            text.Append(" \"").Append(description.Text ?? string.Join("\", \"", description.Lines!)).Append('"');
          }

          if (state.Doc is { } doc)
          {
            text.Append(" {\n");
            Write(text, doc, depth + 1);
            text.Append(indent).Append('}');
          }

          text.Append('\n');
          break;
        case ClassDefStmt classDef:
          text.Append(indent).Append("classDef ").Append(classDef.Id).Append(' ').Append(classDef.Classes).Append('\n');
          break;
        case ApplyClassStmt apply:
          text.Append(indent).Append("class ").Append(apply.Id).Append(' ').Append(apply.StyleClass).Append('\n');
          break;
        case DirectionStmt direction:
          text.Append(indent).Append("direction ").Append(direction.Value).Append('\n');
          break;
        default:
          text.Append(indent).Append(statement.GetType().Name).Append('\n');
          break;
      }
    }
  }
}
