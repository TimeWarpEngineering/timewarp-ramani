#region Purpose
// Build Pele statements directly when DevTools reads a machine from source.
#endregion

namespace TimeWarp.Ramani.Roslyn;

internal sealed class MachinePeleWriter(TimeWarp.Ramani.Generators.MachineModel machineModel, StateDb stateDb)
  : TimeWarp.Ramani.Generators.MermaidEmitter.PeleWriter<Stmt>(machineModel)
{
  protected override Stmt Line(string id, string text, List<Stmt>? children = null) =>
    new StateStmt(id) { Type = "default", StateDescription = text, Doc = children };

  protected override Stmt Edge(string from, string to, string? label) => new RelationStmt(Named(from), Named(to), label);

  private static StateStmt Named(string id) => new(id) { Type = "default", StateDescription = "" };

  protected override Stmt Note(string id, string text, string position) =>
    new StateStmt(id) { StateNote = new StateNote(text, position) };

  protected override Stmt Choice(string id) => new StateStmt(id) { Type = "choice" };

  protected override Stmt Divider() => new StateStmt(stateDb.GetDividerId()) { Type = "divider" };

  protected override Stmt ClassDefinition(string id, string style) => new ClassDefStmt(id, style);

  protected override Stmt ApplyClass(string ids, string style) => new ApplyClassStmt(ids, style);
}
