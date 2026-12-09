#region Purpose
// Committed snapshots for the class-diagram tests: the SVG PeleRenderer.RenderClass draws for a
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

  public static string Dump(ClassDb classDb)
  {
    StringBuilder stringBuilder = new();
    stringBuilder.Append("direction ").Append(classDb.Direction).Append('\n');
    if (classDb.Title is { } title)
    {
      stringBuilder.Append("title ").Append(title).Append('\n');
    }

    foreach (ClassNode classNode in classDb.ClassesOrderedDictionary.Values)
    {
      stringBuilder.Append("class ").Append(classNode.Id).Append(" \"").Append(classNode.Label).Append("\"\n");
      foreach (string annotation in classNode.Annotations)
      {
        stringBuilder.Append("  «").Append(annotation).Append("»\n");
      }

      foreach (ClassMember classMember in classNode.Members)
      {
        stringBuilder.Append("  attribute ").Append(classMember.GetDisplayDetails().DisplayText).Append('\n');
      }

      foreach (ClassMember classMember in classNode.Methods)
      {
        stringBuilder.Append("  operation ").Append(classMember.GetDisplayDetails().DisplayText).Append('\n');
      }
    }

    foreach (ClassRelation classRelation in classDb.Relations)
    {
      stringBuilder.Append(classRelation.Id1).Append(' ').Append(End(classRelation.ClassRelationEnds.Type1RelationEnd)).Append("--")
        .Append(End(classRelation.ClassRelationEnds.Type2RelationEnd)).Append(' ').Append(classRelation.Id2);
      if (classRelation.RelationTitle1.Length > 0 || classRelation.RelationTitle2.Length > 0)
      {
        stringBuilder.Append(" : \"").Append(classRelation.RelationTitle1).Append("\" \"").Append(classRelation.RelationTitle2).Append('"');
      }

      if (classRelation.Title is { } label)
      {
        stringBuilder.Append(" label \"").Append(label).Append('"');
      }

      stringBuilder.Append('\n');
    }

    return stringBuilder.ToString();
  }

  private static string End(RelationEnd relationEnd) => relationEnd.Type switch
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
