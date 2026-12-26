#region Purpose
// Publish and run the Ramani NativeAOT sample.
#endregion
#region Design
// The sample project enables PublishAot and treats trim and AOT warnings as errors.
// Use an explicit output directory so the executable path is independent of the SDK and RID.
#endregion

namespace DevCli.Commands;

[NuruRoute("verify-samples", Description = "Publish and run the NativeAOT sample")]
public sealed class VerifySamplesCommand : ICommand<Unit>
{
  internal sealed class Handler : IRequestHandler<VerifySamplesCommand, Unit>
  {
    private readonly ITerminal Terminal;

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    public async ValueTask<Unit> Handle(VerifySamplesCommand command, CancellationToken ct)
    {
      string? repoRoot = Git.FindRoot();
      if (repoRoot is null)
      {
        Terminal.WriteErrorLine("Error: could not find repository root.");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      const string project = "samples/ramani-aot-host/ramani-aot-host.csproj";
      string output = Path.Combine(repoRoot, "artifacts", "ramani-aot-host");
      Terminal.WriteLine("Publishing the NativeAOT sample...");
      int publishExit = await DotNet.Publish()
        .WithProject(project)
        .WithConfiguration("Release")
        .WithOutput(output)
        .WithWorkingDirectory(repoRoot)
        .WithNoValidation()
        .RunAsync(ct);

      if (publishExit != 0)
      {
        Terminal.WriteErrorLine("NativeAOT sample publish failed.");
        Environment.ExitCode = publishExit;
        return Unit.Value;
      }

      string executable = OperatingSystem.IsWindows() ? "ramani-aot-host.exe" : "ramani-aot-host";
      Terminal.WriteLine("Running the NativeAOT sample...");
      Environment.ExitCode = await Shell.Builder(Path.Combine(output, executable))
        .WithWorkingDirectory(repoRoot)
        .WithNoValidation()
        .RunAsync(ct);
      return Unit.Value;
    }
  }
}
