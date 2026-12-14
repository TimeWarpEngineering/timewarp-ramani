#region Purpose
// Draws each Machine.Named<TState, TContext>(...)...Build() chain in a file as a state diagram, with its Mermaid text.
#endregion
#region Design
// The Mermaid text is the generator's own (StateMachineReading.ToMermaid), so Copy Mermaid in the page gives the
// same text a built machine's Mermaid holds.
#endregion

namespace TimeWarp.Ramani.DevTools;

public sealed class RamaniStateMachineReader : RamaniDiagramModelReader
{
  public RamaniStateMachineReader() : base(RamaniModelKind.StateMachine, RamaniDiagramKinds.StateMachineDiagramKind, "Machine.Named")
  {
  }

  private protected override string? Mermaid(RamaniModelReading ramaniModelReading) =>
    ramaniModelReading is StateMachineReading stateMachineReading ? stateMachineReading.ToMermaid() : null;
}
