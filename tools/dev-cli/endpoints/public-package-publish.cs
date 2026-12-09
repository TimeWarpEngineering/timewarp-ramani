#region Purpose
// Decides which Ramani packages may be pushed to nuget.org and checks the public nupkg layout.
#endregion
#region Design
// Three package ids are public: TimeWarp.Ramani, TimeWarp.Ramani.Classes, and
// TimeWarp.Ramani.UseCases. Their only allowed package dependency is TimeWarp.Builder,
// which is on nuget.org. UseCases has no source generator, so the nupkg check does not
// look for an analyzer DLL in that package.
// TimeWarp.Ramani.Interactions depends on TimeWarp.Ramani.Classes, so it stays off
// nuget.org until this check allows a dependency other than TimeWarp.Builder. It does
// not depend on TimeWarp.Pele or TimeWarp.Taratibu. The Pele and Taratibu packages do,
// and those dependencies are private, so they are refused on the nuget.org push for
// that reason. TimeWarp.Ramani.UseCases.Pele and TimeWarp.Ramani.Interactions.Pele are two of
// those. The GitHub Packages push
// still takes the full set and refuses a nuget.org source, so a non-public package
// cannot ride the public key.
// The nuget.org push runs first. A version on either declared feed counts as published,
// so a GitHub-first push that then failed would look fully published and would not resume.
//
// AssertGitHubPackagesArgument:
// Refuses a nuget.org URL on the GitHub Packages push. Public packages use AssertNuGetOrgPush
// instead.
//
// AssertNuGetOrgPush:
// Refuses a nuget.org push of any package outside NuGetOrgPackageIds and any source other than
// NuGetOrgSource.
//
// AssertPublicNupkg:
// Checks a packed public nupkg: generator under analyzers/dotnet/cs when the package ships one,
// readme, Unlicense, repository URL, release-notes link, and package dependencies limited to
// TimeWarp.Builder.
//
// AnalyzerEntryName:
// The generator DLL packed for packageId, or null when that package has no generator.
#endregion

namespace DevCli.Commands;

internal static class PublicPackagePublish
{
  internal const string NuGetOrgSource = "https://api.nuget.org/v3/index.json";

  internal static readonly string[] NuGetOrgPackageIds =
  [
    "TimeWarp.Ramani",
    "TimeWarp.Ramani.Classes",
    "TimeWarp.Ramani.UseCases"
  ];

  private const string AllowedDependencyId = "TimeWarp.Builder";

  private const string RepositoryUrlPrefix = "https://github.com/TimeWarpEngineering/timewarp-ramani";

  internal static bool IsPublicPackage(string packageId) =>
    NuGetOrgPackageIds.Contains(packageId, StringComparer.Ordinal);

  internal static IReadOnlyList<PackableProject> PublicPackages(IReadOnlyList<PackableProject> projects)
  {
    ArgumentNullException.ThrowIfNull(projects);

    List<PackableProject> selected = [];
    foreach (string packageId in NuGetOrgPackageIds)
    {
      PackableProject? packableProject = null;
      foreach (PackableProject candidatePackableProject in projects)
      {
        if (string.Equals(candidatePackableProject.PackageId, packageId, StringComparison.Ordinal))
        {
          packableProject = candidatePackableProject;
          break;
        }
      }

      if (packableProject is null)
      {
        throw new InvalidOperationException(
          $"Public package {packageId} is not in the packable set ({string.Join(", ", projects.Select(candidate => candidate.PackageId))}).");
      }

      selected.Add(packableProject);
    }

    return selected;
  }

  internal static void AssertGitHubPackagesArgument(string sourceOrArg)
  {
    ArgumentNullException.ThrowIfNull(sourceOrArg);

    if (sourceOrArg.Contains("nuget.org", StringComparison.OrdinalIgnoreCase))
    {
      throw new InvalidOperationException(
        "Refusing NuGet.org on the GitHub Packages push. Public packages use the separate NuGet.org push; " +
        $"the full set goes to {WorkflowCommand.GitHubPackagesSource}.");
    }
  }

  internal static void AssertNuGetOrgPush(string packageId, string source)
  {
    ArgumentNullException.ThrowIfNull(packageId);
    ArgumentNullException.ThrowIfNull(source);

    if (!IsPublicPackage(packageId))
    {
      throw new InvalidOperationException(
        $"Refusing to push {packageId} to NuGet.org. Only {string.Join(", ", NuGetOrgPackageIds)} are public. " +
        "TimeWarp.Ramani.Interactions depends on TimeWarp.Ramani.Classes. " +
        "The Pele and Taratibu packages, including TimeWarp.Ramani.UseCases.Pele and TimeWarp.Ramani.Interactions.Pele, depend on private TimeWarp.Pele or TimeWarp.Taratibu.");
    }

    if (!string.Equals(source, NuGetOrgSource, StringComparison.OrdinalIgnoreCase))
    {
      throw new InvalidOperationException($"NuGet.org push source must be {NuGetOrgSource}.");
    }
  }

  internal static void AssertPublicNupkg(string nupkgPath, string packageId)
  {
    ArgumentException.ThrowIfNullOrEmpty(nupkgPath);
    AssertNuGetOrgPush(packageId, NuGetOrgSource);

    using ZipArchive zipArchive = ZipFile.OpenRead(nupkgPath);
    string? analyzerEntryName = AnalyzerEntryName(packageId);

    if (analyzerEntryName is not null && !ContainsEntry(zipArchive, analyzerEntryName))
    {
      throw new InvalidOperationException($"{packageId} is missing {analyzerEntryName}.");
    }

    if (!ContainsEntry(zipArchive, "readme.md"))
    {
      throw new InvalidOperationException($"{packageId} is missing readme.md.");
    }

    ZipArchiveEntry? nuspecZipArchiveEntry = null;
    foreach (ZipArchiveEntry zipArchiveEntry in zipArchive.Entries)
    {
      if (zipArchiveEntry.FullName.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase))
      {
        nuspecZipArchiveEntry = zipArchiveEntry;
        break;
      }
    }

    if (nuspecZipArchiveEntry is null)
    {
      throw new InvalidOperationException($"{packageId} nupkg has no nuspec.");
    }

    using Stream stream = nuspecZipArchiveEntry.Open();
    XDocument xDocument = XDocument.Load(stream);
    XNamespace nsXNamespace = xDocument.Root?.Name.Namespace ?? XNamespace.None;

    string license = xDocument.Descendants(nsXNamespace + "license").FirstOrDefault()?.Value.Trim() ?? "";
    if (!string.Equals(license, "Unlicense", StringComparison.Ordinal))
    {
      throw new InvalidOperationException($"{packageId} license is '{license}'. Expected Unlicense.");
    }

    string repositoryUrl = xDocument.Descendants(nsXNamespace + "repository").FirstOrDefault()?.Attribute("url")?.Value ?? "";
    if (!repositoryUrl.Contains(RepositoryUrlPrefix, StringComparison.Ordinal))
    {
      throw new InvalidOperationException($"{packageId} repository url is '{repositoryUrl}'.");
    }

    string releaseNotes = xDocument.Descendants(nsXNamespace + "releaseNotes").FirstOrDefault()?.Value.Trim() ?? "";
    if (!releaseNotes.Contains($"{RepositoryUrlPrefix}/releases/tag/v", StringComparison.Ordinal))
    {
      throw new InvalidOperationException($"{packageId} is missing the release notes link.");
    }

    string nuspecText = xDocument.ToString();
    if (nuspecText.Contains("nuget.pkg.github.com", StringComparison.OrdinalIgnoreCase))
    {
      throw new InvalidOperationException($"{packageId} nuspec names the GitHub Packages feed.");
    }

    bool hasBuilder = false;
    foreach (XElement dependencyXElement in xDocument.Descendants(nsXNamespace + "dependency"))
    {
      string dependencyId = dependencyXElement.Attribute("id")?.Value ?? "";
      if (string.Equals(dependencyId, AllowedDependencyId, StringComparison.Ordinal))
      {
        hasBuilder = true;
        continue;
      }

      throw new InvalidOperationException(
        $"{packageId} depends on '{dependencyId}'. A public package may depend only on {AllowedDependencyId}.");
    }

    if (!hasBuilder)
    {
      throw new InvalidOperationException($"{packageId} does not depend on {AllowedDependencyId}.");
    }
  }

  private static string? AnalyzerEntryName(string packageId) => packageId switch
  {
    "TimeWarp.Ramani" => "analyzers/dotnet/cs/TimeWarp.Ramani.Generators.dll",
    "TimeWarp.Ramani.Classes" => "analyzers/dotnet/cs/TimeWarp.Ramani.Classes.Generators.dll",
    "TimeWarp.Ramani.UseCases" => null,
    _ => throw new InvalidOperationException($"No analyzer is packed for {packageId}.")
  };

  private static bool ContainsEntry(ZipArchive zipArchive, string entryName)
  {
    foreach (ZipArchiveEntry zipArchiveEntry in zipArchive.Entries)
    {
      string fullName = zipArchiveEntry.FullName.Replace('\\', '/');
      if (string.Equals(fullName, entryName, StringComparison.OrdinalIgnoreCase))
      {
        return true;
      }
    }

    return false;
  }
}
