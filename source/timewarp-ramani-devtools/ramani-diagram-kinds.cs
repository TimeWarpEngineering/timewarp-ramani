#region Purpose
// The diagram kinds the Ramani provider adds to the DevTools Diagrams sidebar.
#endregion
#region Design
// DiagramKind is an open record in TimeWarp.DevTools.Diagrams, so a provider declares its own. The fragment slugs and titles
// are the ones the Diagrams plugin used before RFC 017 moved its Ramani readers here, so entry ids
// (`state-machine:path:name`) stay the same. Muundo's observed package diagram takes order 0; the Ramani kinds
// start at 10 and step by 10, so another provider can sit between them.
#endregion

namespace TimeWarp.Ramani.DevTools;

public static class RamaniDiagramKinds
{
  public static DiagramKind StateMachineDiagramKind { get; } = new("state-machine", "State Machines", 10);

  public static DiagramKind ClassModelDiagramKind { get; } = new("class-model", "Class Models", 20);

  public static DiagramKind UseCaseDiagramKind { get; } = new("use-case", "Use Cases", 30);

  public static DiagramKind InteractionDiagramKind { get; } = new("interaction", "Interactions", 40);

  public static DiagramKind ObjectModelDiagramKind { get; } = new("object-model", "Object Models", 50);

  public static DiagramKind DeclaredPackageDiagramKind { get; } = new("declared-package", "Declared Packages", 60);

  public static DiagramKind ModelViewDiagramKind { get; } = new("model-view", "Model Views", 70);
}
