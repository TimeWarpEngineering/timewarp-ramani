#region Purpose
// Exercise the catalog's project compilation with and without the profile document.
#endregion
#region Design
// The catalog attaches the workspace tree to SourceFile. An in-memory project lets the same
// model lose its profile while the file still exists on disk.
#endregion

namespace TimeWarp.Ramani.DevTools.Tests;

[TestTag("DevTools")]
public class ClassProfiles_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ClassProfiles_Given_>();

  public static async Task SeparateProfile_Should_DrawStereotypeAndPositionalTag()
  {
    DiagramEntry diagramEntry = await ReadAsync(true).ConfigureAwait(false);

    diagramEntry.Diagnostics.Where(static diagramDiagnostic => diagramDiagnostic.IsError).ShouldBeEmpty();
    string svg = diagramEntry.Svg.ShouldNotBeNull();
    svg.ShouldContain("«Stored»");
    svg.ShouldContain("Capacity = 42");
    svg.ShouldNotContain("Archived");
  }

  public static async Task MissingProfile_Should_ReportBothDiagnostics()
  {
    DiagramEntry diagramEntry = await ReadAsync(false).ConfigureAwait(false);

    diagramEntry.Svg.ShouldBeNull();
    diagramEntry.Diagnostics.ShouldContain(diagramDiagnostic => diagramDiagnostic.Message.Contains("CM010", StringComparison.Ordinal));
    diagramEntry.Diagnostics.ShouldContain(diagramDiagnostic => diagramDiagnostic.Message.Contains("CM015", StringComparison.Ordinal));
  }

  public static async Task MissingClassesReference_Should_KeepProfileDocument()
  {
    DiagramEntry diagramEntry = await ReadAsync(includeProfile: true, includeClasses: false).ConfigureAwait(false);

    diagramEntry.Svg.ShouldNotBeNull().ShouldContain("Capacity = 42");
  }

  private static async Task<DiagramEntry> ReadAsync(bool includeProfile, bool includeClasses = true)
  {
    using AdhocWorkspace adhocWorkspace = new();
    SourceFile modelSourceFile = FixtureFiles.Fixture("source/door-model/stored-door.cs");
    Project project = adhocWorkspace.AddProject("Doors", LanguageNames.CSharp)
      .WithMetadataReferences(RamaniSourceCompilation.Create(modelSourceFile, RamaniModelKind.ClassModel).References
        .Where(metadataReference => includeClasses || Path.GetFileName(metadataReference.Display) != "TimeWarp.Ramani.Classes.dll"))
      .AddDocument("stored-door.cs", modelSourceFile.Text, filePath: modelSourceFile.FilePath).Project;
    if (includeProfile)
    {
      SourceFile profileSourceFile = FixtureFiles.Fixture("source/door-contracts/storage-profile.cs");
      project = project.AddDocument("storage-profile.cs", profileSourceFile.Text, filePath: profileSourceFile.FilePath).Project;
    }

    DiagramCatalogBuilder diagramCatalogBuilder = new(new FixtureRepositoryLoader(project.Solution), [new RamaniClassModelReader()], []);
    DiagramCatalogResult diagramCatalogResult = await diagramCatalogBuilder.BuildAsync(FixtureFiles.SampleRepositoryRoot, 1, CancellationToken.None).ConfigureAwait(false);
    return diagramCatalogResult.DiagramCatalog.ShouldNotBeNull().Entries.ShouldHaveSingleItem();
  }

  private sealed class FixtureRepositoryLoader(Solution solution) : IRepositoryLoader
  {
    public Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken) =>
      Task.FromResult(RepositoryLoad.FromSolution(solution, "doors.slnx", [], null));
  }
}
