#region Purpose
// Test-only parse check: every Mermaid diagram the generator emits in this project goes through
// Mermaid's own parser (tests/mermaid-parse/parse-mermaid.mjs, mermaid 11 on Node).
#endregion
#region Design
// The diagrams are every generated machine in this test assembly (each type with the generated Mermaid and
// DefinitionHash constants, found by reflection) plus the escaping machines of ramani-generator.mermaid.cs.
// They are written to a temp directory as .mmd files and parsed by one Node process. @mermaid-js/parser was
// not used: it has no stateDiagram grammar (state diagrams still use mermaid's jison parser), so the check
// imports mermaid itself and calls mermaid.parse, which runs the grammar and the StateDB extraction.
// Mermaid is not part of the product and needs Node, so the check needs `npm ci --prefix tests/mermaid-parse`.
// Without Node or that install it passes without parsing, unless RAMANI_REQUIRE_MERMAID=1 (CI sets it),
// where it fails.
#endregion

using System.Reflection;

namespace RamaniGeneratorTests;

[TestTag("Generator")]
public class MermaidParse_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<MermaidParse_Given_>();

  private const string ParserDirectory = "tests/mermaid-parse";

  public static async Task EveryEmittedDiagram_Should_ParseWithMermaid()
  {
    string parserDirectory = Path.Combine(RamaniGeneratorDriver.FindRepoRoot(), ParserDirectory);
    string? missing = await MissingParserAsync(parserDirectory);
    if (missing is not null)
    {
      RequireMermaid().ShouldBeFalse($"{missing}. Run `npm ci --prefix {ParserDirectory}` (RAMANI_REQUIRE_MERMAID=1 requires the Mermaid parse check).");
      return;
    }

    Dictionary<string, string> diagrams = Diagrams();
    diagrams.Count.ShouldBeGreaterThan(10);
    DirectoryInfo directoryInfo = Directory.CreateTempSubdirectory("ramani-mermaid-");
    try
    {
      foreach ((string name, string mermaid) in diagrams)
      {
        await File.WriteAllTextAsync(Path.Combine(directoryInfo.FullName, name + ".mmd"), mermaid);
      }

      CommandOutput commandOutput = await Shell.Builder("node")
        .WithArguments(Path.Combine(parserDirectory, "parse-mermaid.mjs"), directoryInfo.FullName)
        .WithWorkingDirectory(parserDirectory)
        .WithNoValidation()
        .CaptureAsync();
      commandOutput.Success.ShouldBeTrue($"Mermaid rejected an emitted diagram:\n{commandOutput.Combined}");
      commandOutput.Stdout.ShouldContain($"parsed {diagrams.Count}/{diagrams.Count}");
    }
    finally
    {
      directoryInfo.Delete(recursive: true);
    }
  }

  private static Dictionary<string, string> Diagrams()
  {
    Dictionary<string, string> diagrams = new(StringComparer.Ordinal)
    {
      ["escaping-odd-names"] = Mermaid_Given_.OddMermaid(),
      ["escaping-nest-keyword"] = Mermaid_Given_.NestMermaid(),
    };

    foreach (Type type in typeof(MermaidParse_Given_).Assembly.GetTypes())
    {
      if (Literal(type, "Mermaid") is string mermaid && Literal(type, "DefinitionHash") is not null)
      {
        diagrams[type.FullName!.Replace('+', '.')] = mermaid;
      }
    }

    return diagrams;
  }

  private static string? Literal(Type type, string name) =>
    type.GetField(name, BindingFlags.Public | BindingFlags.Static) is { IsLiteral: true } fieldInfo ? fieldInfo.GetRawConstantValue() as string : null;

  private static async Task<string?> MissingParserAsync(string parserDirectory)
  {
    try
    {
      CommandOutput versionCommandOutput = await Shell.Builder("node").WithArguments("--version").WithNoValidation().CaptureAsync();
      if (!versionCommandOutput.Success)
      {
        return $"node --version failed: {versionCommandOutput.Combined.Trim()}";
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
