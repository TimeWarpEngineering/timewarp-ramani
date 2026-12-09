#region Purpose
// Mode-aware CI/CD pipeline for TimeWarp.Ramani
#endregion
#region Design
// PR/merge: classify -> self-install -> clean -> build -> test -> pack. Classify is the
// shared PullRequestBuildClassifier (TimeWarp.Nuru.DevCli, kanban task 031): a pull
// request that changes only non-build paths prints its message and exits 0 without
// building. Push, release, and local runs always build. Repo additions to the rule
// live in .timewarp/dev.jsonc under pullRequestBuild. Pack writes the IsPackable
// set to artifacts/packages and verifies file names with CiRunPromotion; workflow.yml
// uploads that directory as the Packages-* artifact.
// Self-install uses the runfile because bin/dev is gitignored and missing on a
// fresh CI checkout. Later PR/merge steps use ./bin/dev (bin/dev.exe on Windows).
// Release: tag-gate -> check-version -> locate-run -> download-artifact -> verify -> push,
// run in-process from the runfile (no self-install, no rebuild). It promotes the CI
// artifact twice: TimeWarp.Ramani, TimeWarp.Ramani.Classes, and TimeWarp.Ramani.UseCases to nuget.org with
// --nuget-api-key (the short-lived nuget/login key), then the full packable set to
// the org GitHub Packages feed with --api-key (GITHUB_TOKEN). The nuget.org push is
// first so a later GitHub failure stays Partial and can resume. Private packages are
// refused on the nuget.org source.
// workflow_dispatch without --mode stays merge and does not publish. dev release
// remains the human tag + GitHub Release cut; this command is what Actions calls.
//
// GitHubPackagesSource:
// Org GitHub Packages NuGet feed. The full packable set is pushed here. Only
// PublicPackagePublish.NuGetOrgPackageIds also go to nuget.org.
#endregion

namespace DevCli.Commands;

[NuruRoute("workflow", Description = "Execute full CI/CD pipeline (mode-aware)")]
public sealed partial class WorkflowCommand : ICommand<Unit>
{
  internal const string GitHubPackagesSource = "https://nuget.pkg.github.com/TimeWarpEngineering/index.json";

  [Option("mode", "m", Description = "CI mode: pr, merge, or release (auto-detected from GITHUB_EVENT_NAME)")]
  public string? Mode { get; set; }

  [Option("api-key", Description = "API key for the GitHub Packages push (GITHUB_TOKEN in Actions)")]
  public string? ApiKey { get; set; }

  [Option("nuget-api-key", Description = "Short-lived nuget.org API key from nuget/login. Required in release mode.")]
  public string? NuGetApiKey { get; set; }

  internal sealed partial class Handler : IRequestHandler<WorkflowCommand, Unit>
  {
    private readonly ITerminal Terminal;
    private readonly NuGetVersionService NuGetVersionService;
    private readonly IRepoConfigService RepoConfigService;
    private readonly IPackableProjectService PackableProjectService;
    private CancellationToken CancellationToken;
    private string? ApiKey;
    private string? NuGetApiKey;
    private string RepoRoot = null!;
    private string DevBin = null!;

    public Handler
    (
      ITerminal terminal,
      NuGetVersionService nuGetVersionService,
      IRepoConfigService repoConfigService,
      IPackableProjectService packableProjectService
    )
    {
      Terminal = terminal;
      NuGetVersionService = nuGetVersionService;
      RepoConfigService = repoConfigService;
      PackableProjectService = packableProjectService;
    }

    public async ValueTask<Unit> Handle(WorkflowCommand command, CancellationToken ct)
    {
      CancellationToken = ct;
      ApiKey = command.ApiKey;
      NuGetApiKey = command.NuGetApiKey;

      string? eventName = Environment.GetEnvironmentVariable("GITHUB_EVENT_NAME");
      CiMode ciMode;
      try
      {
        ciMode = CiModeDetector.DetermineMode(command.Mode, eventName);
      }
      catch (ArgumentException argumentException)
      {
        Terminal.WriteErrorLine(argumentException.Message);
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      if (string.IsNullOrEmpty(command.Mode))
      {
        string displayEventName = eventName ?? "(not set)";
        Terminal.WriteLine($"Detected GITHUB_EVENT_NAME: {displayEventName} -> Mode: {ciMode}");
      }

      Terminal.WriteLine($"\nCI/CD Pipeline — Mode: {ciMode}\n");

      if (ciMode == CiMode.Release)
      {
        await RunReleaseAsync();
      }
      else
      {
        await RunPrAsync();
      }

      return Unit.Value;
    }

    private async Task RunPrAsync()
    {
      Environment.ExitCode = 0;

      if (!FindRepoRoot()) return;

      PullRequestBuildDecision pullRequestBuildDecision = await PullRequestBuildClassifier.DecideAsync(RepoRoot, CancellationToken);
      Terminal.WriteLine(pullRequestBuildDecision.Message);
      if (!pullRequestBuildDecision.RequiresBuild)
      {
        Terminal.WriteLine("\nPipeline SUCCEEDED (build and test skipped)".Green());
        return;
      }

      Terminal.WriteLine("Pipeline: self-install -> clean -> build -> test -> pack\n");
      if (!await SelfInstallAsync()) return;
      if (!await RunDevStepAsync("clean", "Clean")) return;
      if (!await RunDevStepAsync("build", "Build")) return;
      if (!await RunDevStepAsync("test", "Test")) return;
      if (!await RunDevStepAsync("pack", "Pack")) return;

      Terminal.WriteLine("\nPipeline SUCCEEDED".Green());
    }

    private bool FindRepoRoot()
    {
      string? root = Git.FindRoot();
      if (root is null)
      {
        Terminal.WriteErrorLine("Error: could not find repository root.");
        Environment.ExitCode = 1;
        return false;
      }

      RepoRoot = root;
      string binaryName = OperatingSystem.IsWindows() ? "dev.exe" : "dev";
      DevBin = Path.Combine(RepoRoot, "bin", binaryName);
      return true;
    }

    private async Task<bool> SelfInstallAsync()
    {
      int exitCode = await DotNet.Run()
        .WithFile("tools/dev-cli/dev.cs")
        .WithArguments("self-install")
        .WithWorkingDirectory(RepoRoot)
        .WithNoValidation()
        .RunAsync(CancellationToken);

      if (exitCode != 0)
      {
        Terminal.WriteErrorLine("\nPipeline FAILED — Self-install failed".Red());
        Environment.ExitCode = exitCode;
        return false;
      }

      return true;
    }

    private async Task<bool> RunDevStepAsync(string subcommand, string stepName)
    {
      int exitCode = await Shell.Builder(DevBin)
        .WithArguments(subcommand)
        .WithWorkingDirectory(RepoRoot)
        .WithNoValidation()
        .RunAsync(CancellationToken);

      if (exitCode != 0)
      {
        Terminal.WriteErrorLine($"\nPipeline FAILED — {stepName} failed".Red());
        Environment.ExitCode = exitCode;
        return false;
      }

      return true;
    }

    private async Task<bool> RunStepAsync(string stepName, ValueTask<Unit> step)
    {
      await step;

      if (Environment.ExitCode != 0)
      {
        Terminal.WriteErrorLine($"\nPipeline FAILED — {stepName} failed".Red());
        return false;
      }

      return true;
    }

    private void AbortPipeline(string reason)
    {
      Terminal.WriteLine("");
      Terminal.WriteLine("===============================================================================");
      Terminal.WriteLine($"  Pipeline ABORTED — {reason}");
      Terminal.WriteLine("===============================================================================");
      Environment.ExitCode = 1;
    }
  }
}
