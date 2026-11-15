#region Purpose
// Committed snapshots for the class-diagram tests (task 023): the SVG PeleRenderer.RenderClass draws for a
// class model, and the ClassDb it was given, written as text so a reviewer can read the mapping.
#endregion
#region Design
// The same Verify file convention as tests/timewarp-ramani-pele-tests/fixture/snapshots.cs (no Verify adapter
// exists for Jaribu): the value is compared with snapshots/<name>.verified.<ext>; on a mismatch the test
// writes <name>.received.<ext> beside it (git-ignored by *.received.*) and fails. To accept, review the diff
// and copy received over verified. SVG snapshots end in .svg, so GitHub shows the committed drawing. Line
// endings are normalized to \n. That fixture dumps state statements, so this project keeps its own copy.
// Dump writes the direction, the title, each class with its label, annotations and both compartments, then
// each relation with its end markers and end labels. It is a reading aid, not a format anything parses.
#endregion

using System.Text;
using TimeWarp.Pele.Diagrams.Class;

namespace TimeWarp.Ramani.Classes.Tests;

internal static class ClassSnapshots
{
  private const string SnapshotDirectory = "tests/timewarp-ramani-classes-tests/snapshots";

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

  public static string Dump(ClassDb db)
  {
    StringBuilder text = new();
    text.Append("direction ").Append(db.Direction).Append('\n');
    if (db.Title is { } title)
    {
      text.Append("title ").Append(title).Append('\n');
    }

    foreach (ClassNode node in db.Classes.Values)
    {
      text.Append("class ").Append(node.Id).Append(" \"").Append(node.Label).Append("\"\n");
      foreach (string annotation in node.Annotations)
      {
        text.Append("  «").Append(annotation).Append("»\n");
      }

      foreach (ClassMember member in node.Members)
      {
        text.Append("  attribute ").Append(member.GetDisplayDetails().DisplayText).Append('\n');
      }

      foreach (ClassMember member in node.Methods)
      {
        text.Append("  operation ").Append(member.GetDisplayDetails().DisplayText).Append('\n');
      }
    }

    foreach (ClassRelation relation in db.Relations)
    {
      text.Append(relation.Id1).Append(' ').Append(End(relation.Relation.Type1)).Append("--")
        .Append(End(relation.Relation.Type2)).Append(' ').Append(relation.Id2);
      if (relation.RelationTitle1.Length > 0 || relation.RelationTitle2.Length > 0)
      {
        text.Append(" : \"").Append(relation.RelationTitle1).Append("\" \"").Append(relation.RelationTitle2).Append('"');
      }

      if (relation.Title is { } label)
      {
        text.Append(" label \"").Append(label).Append('"');
      }

      text.Append('\n');
    }

    return text.ToString();
  }

  private static string End(RelationEnd end) => end.Type switch
  {
    null => "",
    ClassDb.RelationAggregation => "aggregation",
    ClassDb.RelationExtension => "extension",
    ClassDb.RelationComposition => "composition",
    ClassDb.RelationDependency => "dependency",
    ClassDb.RelationLollipop => "lollipop",
    int other => other.ToString(System.Globalization.CultureInfo.InvariantCulture),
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
