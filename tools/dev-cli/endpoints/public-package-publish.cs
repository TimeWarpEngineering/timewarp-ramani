#region Purpose
// Names the Ramani packages pushed to nuget.org and checks each packed nupkg before it can ship.
#endregion
#region Design
// Every packable package goes to nuget.org and nowhere else (task 046). NuGetOrgPackageIds is the
// whole release set. PublicPackages requires the derived IsPackable set to equal that list, so a new
// packable project fails pack until it is added here with its nupkg rules.
//
// A public package may depend only on packages that are themselves on nuget.org:
// TimeWarp.Builder, TimeWarp.Pele, TimeWarp.Taratibu, Microsoft.AspNetCore.Components.Web,
// Microsoft.CodeAnalysis.CSharp (TimeWarp.Ramani.Roslyn, task 048), TimeWarp.DevTools.Diagrams
// (TimeWarp.Ramani.DevTools, task 049), and the other TimeWarp.Ramani packages in this list. TimeWarp.Ramani.Classes.Generators.Sources is
// a source-only package with no dependency at all.
//
// AssertNuGetOrgPush:
// Refuses a push of any package outside NuGetOrgPackageIds and any source other than NuGetOrgSource.
//
// AssertPublicNupkg:
// Checks a packed nupkg: generator under analyzers/dotnet/cs when the package ships one, source files
// under contentFiles for the source-only package, readme, Unlicense, repository URL, release-notes
// link, no GitHub Packages feed in the nuspec, and package dependencies limited to the public set.
//
// AnalyzerEntryName:
// The generator DLL packed for packageId, or null when that package has no generator.
#endregion

namespace DevCli.Commands;

internal static class PublicPackagePublish
{
  internal const string NuGetOrgSource = "https://api.nuget.org/v3/index.json";

  internal const string SourceOnlyPackageId = "TimeWarp.Ramani.Classes.Generators.Sources";

  internal static readonly string[] NuGetOrgPackageIds =
  [
    "TimeWarp.Ramani",
    "TimeWarp.Ramani.Classes",
    "TimeWarp.Ramani.UseCases",
    "TimeWarp.Ramani.Packages",
    SourceOnlyPackageId,
    "TimeWarp.Ramani.Interactions",
    "TimeWarp.Ramani.Pele",
    "TimeWarp.Ramani.Classes.Pele",
    "TimeWarp.Ramani.UseCases.Pele",
    "TimeWarp.Ramani.Packages.Pele",
    "TimeWarp.Ramani.Interactions.Pele",
    "TimeWarp.Ramani.Blazor",
    "TimeWarp.Ramani.Taratibu",
    "TimeWarp.Ramani.Roslyn",
    "TimeWarp.Ramani.DevTools"
  ];

  private static readonly string[] ExternalDependencyIds =
  [
    "TimeWarp.Builder",
    "TimeWarp.Pele",
    "TimeWarp.Taratibu",
    "Microsoft.AspNetCore.Components.Web",
    "Microsoft.CodeAnalysis.CSharp",
    "TimeWarp.DevTools.Diagrams"
  ];

  private const string RepositoryUrlPrefix = "https://github.com/TimeWarpEngineering/timewarp-ramani";

  private const string SourceOnlyContentPrefix = "contentFiles/cs/any/TimeWarp.Ramani.Classes.Generators.Sources/";

  internal static bool IsPublicPackage(string packageId) =>
    NuGetOrgPackageIds.Contains(packageId, StringComparer.Ordinal);

  internal static bool IsAllowedDependency(string dependencyId) =>
    ExternalDependencyIds.Contains(dependencyId, StringComparer.Ordinal) || IsPublicPackage(dependencyId);

  internal static IReadOnlyList<PackableProject> PublicPackages(IReadOnlyList<PackableProject> projects)
  {
    ArgumentNullException.ThrowIfNull(projects);

    List<string> unlisted = [];
    foreach (PackableProject packableProject in projects)
    {
      if (!IsPublicPackage(packableProject.PackageId))
      {
        unlisted.Add(packableProject.PackageId);
      }
    }

    if (unlisted.Count > 0)
    {
      throw new InvalidOperationException(
        $"Packable package(s) {string.Join(", ", unlisted)} are not in PublicPackagePublish.NuGetOrgPackageIds. " +
        "Add each one with its nupkg rules before it can ship.");
    }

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

  internal static void AssertNuGetOrgPush(string packageId, string source)
  {
    ArgumentNullException.ThrowIfNull(packageId);
    ArgumentNullException.ThrowIfNull(source);

    if (!IsPublicPackage(packageId))
    {
      throw new InvalidOperationException(
        $"Refusing to push {packageId} to NuGet.org. It is not in PublicPackagePublish.NuGetOrgPackageIds ({string.Join(", ", NuGetOrgPackageIds)}).");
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

    bool isSourceOnly = string.Equals(packageId, SourceOnlyPackageId, StringComparison.Ordinal);
    if (isSourceOnly && !ContainsEntryWithPrefix(zipArchive, SourceOnlyContentPrefix))
    {
      throw new InvalidOperationException($"{packageId} has no source files under {SourceOnlyContentPrefix}.");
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

    string readme = xDocument.Descendants(nsXNamespace + "readme").FirstOrDefault()?.Value.Trim() ?? "";
    if (!string.Equals(readme, "readme.md", StringComparison.Ordinal))
    {
      throw new InvalidOperationException($"{packageId} nuspec readme is '{readme}'. Expected readme.md (PackageReadmeFile).");
    }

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

    int dependencyCount = 0;
    foreach (XElement dependencyXElement in xDocument.Descendants(nsXNamespace + "dependency"))
    {
      dependencyCount++;
      string dependencyId = dependencyXElement.Attribute("id")?.Value ?? "";
      if (isSourceOnly)
      {
        throw new InvalidOperationException(
          $"{packageId} depends on '{dependencyId}'. The source-only package must have no dependency.");
      }

      if (!IsAllowedDependency(dependencyId))
      {
        throw new InvalidOperationException(
          $"{packageId} depends on '{dependencyId}'. A public package may depend only on " +
          $"{string.Join(", ", ExternalDependencyIds)}, or another TimeWarp.Ramani package in the release set.");
      }
    }

    if (!isSourceOnly && dependencyCount == 0)
    {
      throw new InvalidOperationException($"{packageId} has no package dependency. Expected at least TimeWarp.Builder or a TimeWarp.Ramani package.");
    }
  }

  private static string? AnalyzerEntryName(string packageId) => packageId switch
  {
    "TimeWarp.Ramani" => "analyzers/dotnet/cs/TimeWarp.Ramani.Generators.dll",
    "TimeWarp.Ramani.Classes" => "analyzers/dotnet/cs/TimeWarp.Ramani.Classes.Generators.dll",
    _ => null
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

  private static bool ContainsEntryWithPrefix(ZipArchive zipArchive, string prefix)
  {
    foreach (ZipArchiveEntry zipArchiveEntry in zipArchive.Entries)
    {
      string fullName = zipArchiveEntry.FullName.Replace('\\', '/');
      if (fullName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
          fullName.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
      {
        return true;
      }
    }

    return false;
  }
}
