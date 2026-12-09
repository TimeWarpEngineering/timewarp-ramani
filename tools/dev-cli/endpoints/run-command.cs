#region Purpose
// Starts the Ramani Blazor demo.
#endregion
#region Design
// One command, `dev run`, is the way to launch the demo. It runs
// `dotnet run --project samples/ramani-blazor-demo` from the repository root through TimeWarp.Amuru
// and streams that process to the terminal. Ctrl+C cancels the command token; Amuru then stops the
// child. A cancel, or an exit from that signal, is a stop, not a failure.
// GitHub package credentials are already on the environment: dev.cs calls GitHubPackagesRestore
// before the app runs, and the child inherits them.
// The launch profile binds HTTPS on 0.0.0.0:5297 and HTTP on 0.0.0.0:5296. Before the child starts,
// dev run checks the ASP.NET development certificate, creates it with `dotnet dev-certs https` when
// it is missing, and prints one remedy line when that certificate is still absent. It then prints
// the reachable HTTPS URLs from DemoReachableUrls.
#endregion

namespace DevCli.Commands;

[NuruRoute("run", Description = "Run the Ramani Blazor demo app")]
public sealed class RunCommand : ICommand<Unit>
{
  internal sealed class Handler : IRequestHandler<RunCommand, Unit>
  {
    private readonly ITerminal Terminal;

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    public async ValueTask<Unit> Handle(RunCommand command, CancellationToken cancellationToken)
    {
      string? root = Git.FindRoot();
      if (root is null)
      {
        Terminal.WriteErrorLine("Error: could not find repository root.");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      Terminal.WriteLine($"Running the Ramani Blazor demo from {root}...");

      try
      {
        if (!await EnsureDevCertificateAsync(cancellationToken))
        {
          Environment.ExitCode = 1;
          return Unit.Value;
        }

        int httpsPort = DemoReachableUrls.ReadHttpsPort(root);
        Terminal.WriteLine("Reachable HTTPS URLs:");
        foreach (string url in DemoReachableUrls.ForHost(httpsPort))
          Terminal.WriteLine(url);

        CommandResult demoCommandResult = DotNet.Run()
          .WithProject(Path.Combine("samples", "ramani-blazor-demo"))
          .WithWorkingDirectory(root)
          .WithNoValidation()
          .Build();

        int exitCode = await demoCommandResult.RunAsync(cancellationToken);
        if (exitCode is 0 or 130 or 143)
        {
          Terminal.WriteLine("Demo stopped.");
          return Unit.Value;
        }

        Terminal.WriteErrorLine($"Demo exited with code {exitCode}.".Red());
        Environment.ExitCode = exitCode;
        return Unit.Value;
      }
      catch (OperationCanceledException)
      {
        Terminal.WriteLine("Demo stopped.");
        return Unit.Value;
      }
    }

    private async Task<bool> EnsureDevCertificateAsync(CancellationToken cancellationToken)
    {
      if (await DevCertificateExistsAsync(cancellationToken))
        return true;

      int created = await DotNet.DevCerts().Https()
        .WithNoValidation()
        .RunAsync(cancellationToken);
      if (created == 0 && await DevCertificateExistsAsync(cancellationToken))
        return true;

      Terminal.WriteErrorLine(
        "Kestrel cannot find the ASP.NET development certificate. Run 'dotnet dev-certs https'.".Red());
      return false;
    }

    private static async Task<bool> DevCertificateExistsAsync(CancellationToken cancellationToken)
    {
      CommandOutput checkCommandOutput = await DotNet.DevCerts().Https()
        .WithCheck()
        .WithNoValidation()
        .CaptureAsync(cancellationToken);
      return checkCommandOutput.Success;
    }
  }
}
