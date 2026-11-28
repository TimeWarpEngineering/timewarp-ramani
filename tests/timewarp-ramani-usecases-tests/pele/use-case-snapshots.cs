#region Purpose
// Committed snapshots for the use-case diagram tests: the SVG PeleRenderer.RenderUseCase draws, and the
// UseCaseModel it was given, written as text so a reviewer can read the mapping.
#endregion
#region Design
// The same Verify file convention as tests/timewarp-ramani-pele-tests/fixture/snapshots.cs (no Verify adapter
// exists for Jaribu): the value is compared with snapshots/<name>.verified.<ext>; on a mismatch the test
// writes <name>.received.<ext> beside it (git-ignored by *.received.*) and fails. To accept, review the diff
// and copy received over verified. SVG snapshots end in .svg, so GitHub shows the committed drawing. Line
// endings are normalized to \n.
// Dump writes the direction, the title, each actor, boundary, use case, relationship and note. It is a
// reading aid, not a format anything parses.
#endregion

using System.Text;
using TimeWarp.Pele.Diagrams.UseCase;

namespace TimeWarp.Ramani.UseCases.Tests;

internal static class UseCaseSnapshots
{
  private const string SnapshotDirectory = "tests/timewarp-ramani-usecases-tests/snapshots";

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

  public static string Dump(TimeWarp.Pele.Diagrams.UseCase.UseCaseModel model)
  {
    StringBuilder text = new();
    text.Append("direction ").Append(model.Direction).Append('\n');
    if (model.Title is { } title)
    {
      text.Append("title ").Append(title).Append('\n');
    }

    foreach (UseCaseActor actor in model.Actors.Values)
    {
      text.Append("actor ").Append(actor.Id).Append(" \"").Append(actor.Label).Append("\" ")
        .Append(actor.Type.ToString().ToLowerInvariant()).Append('\n');
    }

    foreach (UseCaseBoundary boundary in model.SystemBoundaries.Values)
    {
      text.Append("boundary ").Append(boundary.Id).Append(" \"").Append(boundary.Label).Append("\" ")
        .Append(boundary.Type.ToString().ToLowerInvariant()).Append('\n');
      foreach (string member in boundary.Members)
      {
        text.Append("  member ").Append(member).Append('\n');
      }
    }

    foreach (UseCaseNode useCase in model.UseCases.Values)
    {
      text.Append("usecase ").Append(useCase.Id).Append(" \"").Append(useCase.Label).Append("\" ")
        .Append(useCase.Shape.ToString().ToLowerInvariant());
      if (useCase.ParentId is { } parent)
      {
        text.Append(" parent ").Append(parent);
      }

      text.Append('\n');
    }

    foreach (UseCaseRelationship relationship in model.Relationships)
    {
      text.Append("edge ").Append(relationship.Id).Append(' ').Append(relationship.Source).Append(' ')
        .Append(Arrow(relationship.Type)).Append(' ').Append(relationship.Target).Append(' ')
        .Append(relationship.Type.ToString().ToLowerInvariant()).Append('\n');
    }

    foreach (UseCaseNote note in model.Notes.Values)
    {
      text.Append("note ").Append(note.Id).Append(' ').Append(note.Target).Append(" \"")
        .Append(note.Label).Append("\"\n");
    }

    return text.ToString();
  }

  private static string Arrow(UseCaseRelationshipType type) => type switch
  {
    UseCaseRelationshipType.Include => "..>",
    UseCaseRelationshipType.Extend => "..>",
    UseCaseRelationshipType.Generalization => "--|>",
    _ => "-->",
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
