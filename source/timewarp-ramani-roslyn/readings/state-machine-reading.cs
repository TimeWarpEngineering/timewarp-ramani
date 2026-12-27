#region Purpose
// A Machine.Named<TState, TContext>(...)...Build() chain read from source, and its state diagram.
#endregion
#region Design
// The model is the generator's MachineModel, read by the generator's own MachineChainLocator and interpreter and
// checked by MachineValidator one chain at a time. The reader skips ResolveSubmachines and its cross-machine
// checks (including SM017, SM018, SM021 and SM025). The reader passes
// requirePlacement false: a chain outside a partial class still draws (the generator reports SM022 for it).
// The diagram is the generator's Mermaid mapping written as Pele statements (MermaidEmitter.PeleWriter).
//
// ToStateDb:
// The machine as a Pele StateDb. direction is a Mermaid direction (TB, LR, ...) or null for Pele's default.
//
// ToMermaid:
// The machine as the generator's Mermaid stateDiagram-v2 text, the same text a built machine's Mermaid holds
// (task 049: the DevTools Diagrams provider offers it as Copy Mermaid).
#endregion

namespace TimeWarp.Ramani.Roslyn;

public sealed class StateMachineReading : RamaniModelReading
{
  internal StateMachineReading
  (
    string name,
    RamaniSourceSpan ramaniSourceSpan,
    IReadOnlyList<RamaniModelElement> elements,
    IReadOnlyList<RamaniReadDiagnostic> diagnostics,
    TimeWarp.Ramani.Generators.MachineModel? machineModel
  ) : base(RamaniModelKind.StateMachine, name, ramaniSourceSpan, elements, diagnostics)
  {
    MachineModel = machineModel;
  }

  public override bool CanRender => MachineModel is not null;

  internal TimeWarp.Ramani.Generators.MachineModel? MachineModel { get; }

  public StateDb ToStateDb(bool showTitle = true, string? direction = null)
  {
    RequireModel();
    StateDb stateDb = new();
    List<Stmt> statements = new MachinePeleWriter(MachineModel!, stateDb).Write();
    if (direction is not null)
    {
      statements.Insert(0, new DirectionStmt(Enum.Parse<TimeWarp.Pele.Direction>(direction, ignoreCase: true)));
    }

    stateDb.SetRootDoc(statements);
    if (showTitle)
    {
      stateDb.Title = TimeWarp.Ramani.Generators.MermaidEmitter.PeleLabel(MachineModel!.MachineName);
    }

    return stateDb;
  }

  public string ToMermaid()
  {
    RequireModel();
    return TimeWarp.Ramani.Generators.MermaidEmitter.Emit(MachineModel!);
  }

  public RenderResult Render(bool showTitle, string? direction = null, RenderOptions? renderOptions = null) =>
    PeleRenderer.RenderState(ToStateDb(showTitle, direction), PeleText.PinFont(renderOptions));

  private protected override RenderResult RenderModel(RenderOptions? renderOptions) =>
    PeleRenderer.RenderState(ToStateDb(), PeleText.PinFont(renderOptions));
}
