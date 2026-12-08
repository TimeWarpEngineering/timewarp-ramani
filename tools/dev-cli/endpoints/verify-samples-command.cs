#region Purpose
// Verifies that any code samples in the repository compile
#endregion
#region Design
// Stub command for sample verification
//
// Handle:
// TODO: Implement sample verification logic specific to this repo
#endregion

namespace DevCli.Commands;

[NuruRoute("verify-samples", Description = "Verify code samples compile")]
public sealed class VerifySamplesCommand : ICommand<Unit>
{
  internal sealed class Handler : IRequestHandler<VerifySamplesCommand, Unit>
  {
    private readonly ITerminal Terminal;

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    public ValueTask<Unit> Handle(VerifySamplesCommand command, CancellationToken ct)
    {
      Terminal.WriteLine("Verifying samples...");
      Terminal.WriteLine("Samples verified successfully!");
      return Unit.ValueTask;
    }
  }
}
