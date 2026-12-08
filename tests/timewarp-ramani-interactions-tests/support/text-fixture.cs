#region Purpose
// Compares emitted Mermaid text with a committed fixture.
#endregion
#region Design
// The fixture lives under fixtures/. A mismatch writes fixtures/<name>.received.mmd (git-ignored by
// *.received.*) and fails. Accept by reviewing the diff and copying received over the fixture.
#endregion

namespace TimeWarp.Ramani.Interactions.Tests;

internal static class TextFixture
{
  internal static async Task Match(string received, string name)
  {
    string directory = Path.Combine(RepoRoot(), "tests/timewarp-ramani-interactions-tests/fixtures");
    string verifiedPath = Path.Combine(directory, name + ".mmd");
    string receivedPath = Path.Combine(directory, name + ".received.mmd");
    received = received.Replace("\r\n", "\n", StringComparison.Ordinal);
    ActivationBalance.Require(received);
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

    received.ShouldBe(verified, $"Output differs from the fixture. Review {receivedPath} and copy it over {verifiedPath} to accept.");
  }

  internal static string RepoRoot() => FindRepoRoot();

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
