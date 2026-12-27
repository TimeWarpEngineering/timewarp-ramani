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

  public static string Dump(TimeWarp.Pele.Diagrams.UseCase.UseCaseModel useCaseModel)
  {
    StringBuilder stringBuilder = new();
    stringBuilder.Append("direction ").Append(useCaseModel.Direction).Append('\n');
    if (useCaseModel.Title is { } title)
    {
      stringBuilder.Append("title ").Append(title).Append('\n');
    }

    foreach (UseCaseActor useCaseActor in useCaseModel.ActorsKeyedCollection)
    {
      stringBuilder.Append("actor ").Append(useCaseActor.Id).Append(" \"").Append(useCaseActor.Label).Append("\" ")
        .Append(useCaseActor.UseCaseActorType.ToString().ToLowerInvariant()).Append('\n');
    }

    foreach (UseCaseBoundary useCaseBoundary in useCaseModel.SystemBoundariesKeyedCollection)
    {
      stringBuilder.Append("boundary ").Append(useCaseBoundary.Id).Append(" \"").Append(useCaseBoundary.Label).Append("\" ")
        .Append(useCaseBoundary.UseCaseBoundaryType.ToString().ToLowerInvariant()).Append('\n');
      foreach (UseCaseNode useCaseNode in useCaseModel.UseCasesKeyedCollection.Where(memberUseCaseNode => memberUseCaseNode.ParentId == useCaseBoundary.Id))
      {
        stringBuilder.Append("  member ").Append(useCaseNode.Id).Append('\n');
      }
    }

    foreach (UseCaseNode useCaseNode in useCaseModel.UseCasesKeyedCollection)
    {
      stringBuilder.Append("usecase ").Append(useCaseNode.Id).Append(" \"").Append(useCaseNode.Label).Append("\" ")
        .Append(useCaseNode.UseCaseShape.ToString().ToLowerInvariant());
      if (useCaseNode.ParentId is { } parent)
      {
        stringBuilder.Append(" parent ").Append(parent);
      }

      stringBuilder.Append('\n');
    }

    foreach (UseCaseRelationship useCaseRelationship in useCaseModel.Relationships)
    {
      stringBuilder.Append("edge ").Append(useCaseRelationship.Id).Append(' ').Append(useCaseRelationship.Source).Append(' ')
        .Append(Arrow(useCaseRelationship.UseCaseRelationshipType)).Append(' ').Append(useCaseRelationship.Target).Append(' ')
        .Append(useCaseRelationship.UseCaseRelationshipType.ToString().ToLowerInvariant()).Append('\n');
    }

    foreach (UseCaseNote useCaseNote in useCaseModel.NotesKeyedCollection)
    {
      stringBuilder.Append("note ").Append(useCaseNote.Id).Append(' ').Append(useCaseNote.Target).Append(" \"")
        .Append(useCaseNote.Label).Append("\"\n");
    }

    return stringBuilder.ToString();
  }

  private static string Arrow(UseCaseRelationshipType useCaseRelationshipType) => useCaseRelationshipType switch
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
