#region Purpose
// Hands the readers a DevTools SourceFile: a fixture file from disk, a repository example, or inline source.
#endregion
#region Design
// A SourceFile is what the Diagrams catalog builds for each .cs file, so the tests read exactly what a host reads.
// Fixture paths are relative to fixtures/sample-repository, the way the catalog makes them relative to the
// repository it opened; example paths are relative to this repository's root (found by walking up to
// timewarp-ramani.slnx). Inline sources are named inline.cs.
#endregion

namespace TimeWarp.Ramani.DevTools.Tests;

internal static class FixtureFiles
{
  public static string RepositoryRoot { get; } = FindRepositoryRoot();

  public static string SampleRepositoryRoot { get; } =
    Path.Combine(RepositoryRoot, "tests", "timewarp-ramani-devtools-tests", "fixtures", "sample-repository");

  public static SourceFile Fixture(string relativePath) => FromDisk(SampleRepositoryRoot, relativePath);

  public static SourceFile Example(string relativePath) => FromDisk(RepositoryRoot, relativePath);

  public static SourceFile Inline(string text) => new("/inline.cs", "inline.cs", text);

  private static SourceFile FromDisk(string root, string relativePath)
  {
    string filePath = Path.Combine(root, relativePath);
    return new SourceFile(filePath, relativePath, File.ReadAllText(filePath));
  }

  private static string FindRepositoryRoot()
  {
    for (DirectoryInfo? directoryInfo = new(AppContext.BaseDirectory); directoryInfo is not null; directoryInfo = directoryInfo.Parent)
    {
      if (File.Exists(Path.Combine(directoryInfo.FullName, "timewarp-ramani.slnx")))
      {
        return directoryInfo.FullName;
      }
    }

    throw new InvalidOperationException("The repository root (timewarp-ramani.slnx) is not above " + AppContext.BaseDirectory);
  }
}
