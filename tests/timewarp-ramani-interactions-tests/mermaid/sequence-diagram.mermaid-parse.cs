#region Purpose
// Parses the committed sequenceDiagram fixtures with Mermaid 11.
#endregion
#region Design
// Text equality cannot tell that Mermaid accepts the diagram. This runs tests/mermaid-parse, the same
// mermaid.parse the state-diagram check uses. Without Node or that install it passes without parsing,
// unless RAMANI_REQUIRE_MERMAID=1, where it fails.
#endregion

namespace TimeWarp.Ramani.Interactions.Tests;

[TestTag("Mermaid")]
public class SequenceDiagramParse_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<SequenceDiagramParse_Given_>();

  private const string ParserDirectory = "tests/mermaid-parse";

  public static async Task Fixtures_Should_ParseWithMermaid()
  {
    string root = TextFixture.RepoRoot();
    string parserDirectory = Path.Combine(root, ParserDirectory);
    string? missing = await MissingParserAsync(parserDirectory);
    if (missing is not null)
    {
      RequireMermaid().ShouldBeFalse($"{missing}. Run `npm ci --prefix {ParserDirectory}` (RAMANI_REQUIRE_MERMAID=1 requires the Mermaid parse check).");
      return;
    }

    string fixtures = Path.Combine(root, "tests/timewarp-ramani-interactions-tests/fixtures");
    DirectoryInfo directory = Directory.CreateTempSubdirectory("ramani-sequence-");
    try
    {
      foreach (string name in new[] { "posting.mmd", "coverage.mmd" })
      {
        File.Copy(Path.Combine(fixtures, name), Path.Combine(directory.FullName, name));
      }

      CommandOutput output = await Shell.Builder("node")
        .WithArguments(Path.Combine(parserDirectory, "parse-mermaid.mjs"), directory.FullName)
        .WithWorkingDirectory(parserDirectory)
        .WithNoValidation()
        .CaptureAsync();
      output.Success.ShouldBeTrue($"Mermaid rejected an emitted sequence diagram:\n{output.Combined}");
      output.Stdout.ShouldContain("parsed 2/2");
    }
    finally
    {
      directory.Delete(recursive: true);
    }
  }

  private static async Task<string?> MissingParserAsync(string parserDirectory)
  {
    try
    {
      CommandOutput version = await Shell.Builder("node").WithArguments("--version").WithNoValidation().CaptureAsync();
      if (!version.Success)
      {
        return $"node --version failed: {version.Combined.Trim()}";
      }
    }
    catch (System.ComponentModel.Win32Exception)
    {
      return "node is not installed";
    }

    return File.Exists(Path.Combine(parserDirectory, "node_modules", "mermaid", "package.json"))
      ? null
      : $"mermaid is not installed in {ParserDirectory}";
  }

  private static bool RequireMermaid() =>
    string.Equals(Environment.GetEnvironmentVariable("RAMANI_REQUIRE_MERMAID"), "1", StringComparison.Ordinal);
}
