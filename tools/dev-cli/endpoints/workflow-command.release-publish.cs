#region Purpose
// Locates the successful CI run, downloads its Packages artifact, and pushes that set to nuget.org.
#endregion
#region Design
// One push (task 046). nuget.org receives every package in PublicPackagePublish.NuGetOrgPackageIds,
// with the nuget/login key and --skip-duplicate. Before any push, a nupkg in artifacts/packages
// that is not in that set is refused, and each nupkg passes PublicPackagePublish.AssertPublicNupkg.
#endregion

namespace DevCli.Commands;

public sealed partial class WorkflowCommand
{
  internal sealed partial class Handler
  {
    private async Task<LocateRunOutcome> LocateCiRunAsync()
    {
      CommandOutput headResultCommandOutput = await Shell.Builder("git")
        .WithArguments("rev-parse", "HEAD")
        .WithNoValidation()
        .CaptureAsync(CancellationToken);

      if (headResultCommandOutput.ExitCode != 0)
      {
        throw new InvalidOperationException($"Could not determine HEAD commit: {headResultCommandOutput.Stderr.Trim()}");
      }

      string headSha = headResultCommandOutput.Stdout.Trim();

      CommandOutput runListResultCommandOutput;
      try
      {
        runListResultCommandOutput = await Gh.Run().List()
          .WithWorkflow("workflow.yml")
          .WithCommit(headSha)
          .WithStatus("success")
          .WithJson("databaseId", "event", "headSha", "createdAt")
          .WithNoValidation()
          .CaptureAsync(CancellationToken);
      }
      catch (System.ComponentModel.Win32Exception)
      {
        return new LocateRunOutcome(LocateRunStatus.GhUnavailable, headSha, [], null);
      }

      if (runListResultCommandOutput.ExitCode != 0)
      {
        return new LocateRunOutcome(LocateRunStatus.GhFailed, headSha, [], runListResultCommandOutput.Stderr.Trim());
      }

      List<CiRunSummary>? runs = JsonSerializer.Deserialize(runListResultCommandOutput.Stdout, DevCliJsonContext.Default.ListCiRunSummary);
      IReadOnlyList<CiRunSummary> candidateRuns = CiRunPromotion.OrderCandidateRuns(runs ?? [], headSha);

      return candidateRuns.Count == 0
        ? new LocateRunOutcome(LocateRunStatus.NoMatchingRun, headSha, [], null)
        : new LocateRunOutcome(LocateRunStatus.Found, headSha, candidateRuns, null);
    }

    private async Task<DownloadArtifactOutcome> DownloadPackagesArtifactAsync(string repoRoot, IReadOnlyList<CiRunSummary> candidateRuns)
    {
      string artifactsDir = Path.Combine(repoRoot, "artifacts", "packages");
      List<ExpiredArtifactEncounter> expiredEncounters = [];

      foreach (CiRunSummary runCiRunSummary in candidateRuns)
      {
        CommandOutput artifactsResultCommandOutput = await Gh.Api($"repos/{{owner}}/{{repo}}/actions/runs/{runCiRunSummary.DatabaseId}/artifacts")
          .WithNoValidation()
          .CaptureAsync(CancellationToken);

        if (artifactsResultCommandOutput.ExitCode != 0)
        {
          throw new InvalidOperationException($"Failed to list artifacts for run {runCiRunSummary.DatabaseId}: {artifactsResultCommandOutput.Stderr.Trim()}");
        }

        RunArtifactListResponse? artifactListRunArtifactListResponse = JsonSerializer.Deserialize(artifactsResultCommandOutput.Stdout, DevCliJsonContext.Default.RunArtifactListResponse);
        PackagesArtifactOutcome packagesArtifactOutcome = CiRunPromotion.SelectPackagesArtifact(artifactListRunArtifactListResponse?.Artifacts ?? []);

        if (packagesArtifactOutcome.PackagesArtifactStatus == PackagesArtifactStatus.Expired)
        {
          expiredEncounters.Add(new ExpiredArtifactEncounter(runCiRunSummary.DatabaseId, runCiRunSummary.Event, packagesArtifactOutcome.ExpiredNames));
          continue;
        }

        if (packagesArtifactOutcome.PackagesArtifactStatus == PackagesArtifactStatus.NoneMatching)
        {
          continue;
        }

        RunArtifact runArtifact = packagesArtifactOutcome.RunArtifact!;

        if (Directory.Exists(artifactsDir))
        {
          Directory.Delete(artifactsDir, recursive: true);
        }

        Directory.CreateDirectory(artifactsDir);

        Terminal.WriteLine($"Downloading artifact '{runArtifact.Name}' from run {runCiRunSummary.DatabaseId} ({runCiRunSummary.Event})...");

        int exitCode = await Gh.Run().Download(runCiRunSummary.DatabaseId.ToString(CultureInfo.InvariantCulture))
          .WithName(runArtifact.Name)
          .WithDirectory(artifactsDir)
          .WithWorkingDirectory(repoRoot)
          .WithNoValidation()
          .RunAsync(CancellationToken);

        if (exitCode != 0)
        {
          throw new InvalidOperationException($"Failed to download artifact '{runArtifact.Name}' from run {runCiRunSummary.DatabaseId}!");
        }

        return new DownloadArtifactOutcome(DownloadArtifactStatus.Downloaded, runCiRunSummary, runArtifact.Name, expiredEncounters);
      }

      return new DownloadArtifactOutcome(DownloadArtifactStatus.Exhausted, null, null, expiredEncounters);
    }

    private async Task PushPackagesToNuGetOrgAsync
    (
      string repoRoot,
      IReadOnlyList<PackableProject> packages,
      string version,
      string nugetApiKey
    )
    {
      string source = PublicPackagePublish.NuGetOrgSource;
      string artifactsDir = Path.Combine(repoRoot, "artifacts", "packages");

      HashSet<string> expectedNupkgFileNames = [.. packages.Select(project => $"{project.PackageId}.{version}.nupkg")];
      string[] actualNupkgFiles = Directory.Exists(artifactsDir)
        ? Directory.GetFiles(artifactsDir, "*.nupkg")
        : [];

      List<string> unexpectedNupkgFileNames = [];
      foreach (string filePath in actualNupkgFiles)
      {
        string fileName = Path.GetFileName(filePath);
        if (!expectedNupkgFileNames.Contains(fileName))
        {
          unexpectedNupkgFileNames.Add(fileName);
        }
      }

      if (unexpectedNupkgFileNames.Count > 0)
      {
        throw new InvalidOperationException($"Unexpected package(s) in {artifactsDir} not in the release set: {string.Join(", ", unexpectedNupkgFileNames)}");
      }

      foreach (PackableProject packableProject in packages)
      {
        string nupkgPath = Path.Combine(artifactsDir, $"{packableProject.PackageId}.{version}.nupkg");
        if (!File.Exists(nupkgPath))
        {
          throw new FileNotFoundException($"Package not found: {nupkgPath}");
        }

        PublicPackagePublish.AssertPublicNupkg(nupkgPath, packableProject.PackageId);
      }

      foreach (PackableProject packableProject in packages)
      {
        PublicPackagePublish.AssertNuGetOrgPush(packableProject.PackageId, source);

        string nupkgPath = Path.Combine(artifactsDir, $"{packableProject.PackageId}.{version}.nupkg");
        Terminal.WriteLine($"Pushing {packableProject.PackageId}.{version}.nupkg to NuGet.org...");

        int exitCode = await DotNet.NuGet()
          .Push(nupkgPath)
          .WithSource(source)
          .WithApiKey(nugetApiKey)
          .WithSkipDuplicate()
          .WithNoValidation()
          .RunAsync(CancellationToken);

        if (exitCode != 0)
        {
          throw new InvalidOperationException($"Failed to push {packableProject.PackageId} to NuGet.org.");
        }
      }

      Terminal.WriteLine("\nAll packages pushed to NuGet.org.");
    }

    private enum LocateRunStatus
    {
      Found,
      GhUnavailable,
      GhFailed,
      NoMatchingRun
    }

    private sealed record LocateRunOutcome(LocateRunStatus LocateRunStatus, string HeadSha, IReadOnlyList<CiRunSummary> CandidateRuns, string? Detail);

    private enum DownloadArtifactStatus
    {
      Downloaded,
      Exhausted
    }

    private sealed record DownloadArtifactOutcome(DownloadArtifactStatus DownloadArtifactStatus, CiRunSummary? CiRunSummary, string? ArtifactName, IReadOnlyList<ExpiredArtifactEncounter> ExpiredEncounters);

    private sealed record ExpiredArtifactEncounter(long RunId, string Event, IReadOnlyList<string> ArtifactNames);
  }
}
