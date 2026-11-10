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
      CommandResult demo = DotNet.Run()
        .WithProject(Path.Combine("samples", "ramani-blazor-demo"))
        .WithWorkingDirectory(root)
        .WithNoValidation()
        .Build();

      try
      {
        int exitCode = await demo.RunAsync(cancellationToken);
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
  }
}
