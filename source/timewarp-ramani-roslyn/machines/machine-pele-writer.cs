#region Purpose
// Build Pele statements directly when DevTools reads a machine from source.
#endregion

namespace TimeWarp.Ramani.Roslyn;

internal sealed class MachinePeleWriter(TimeWarp.Ramani.Generators.MachineModel machineModel, StateDb stateDb)
  : TimeWarp.Ramani.Generators.MermaidEmitter.PeleWriter<Stmt>(machineModel)
{
  protected override Stmt Line(string id, string text, List<Stmt>? children = null) =>
    new StateStmt(id) { StateType = StateType.Default, StateDescription = text, Doc = children };

  protected override Stmt Edge(string from, string to, string? label) => new RelationStmt(Named(from), Named(to), label);

  private static StateStmt Named(string id) => new(id) { StateType = StateType.Default, StateDescription = "" };

  protected override Stmt Note(string id, string text, string position) =>
    new StateStmt(id) { StateNote = new StateNote(text, position == "left of" ? NotePosition.LeftOf : NotePosition.RightOf) };

  protected override Stmt Choice(string id) => new StateStmt(id) { StateType = StateType.Choice };

  protected override Stmt Divider() => new StateStmt(stateDb.GetDividerId()) { StateType = StateType.Divider };

  protected override Stmt ClassDefinition(string id, string style) => new ClassDefStmt(id, style);

  protected override Stmt ApplyClass(string ids, string style) => new ApplyClassStmt(ids, style);
}
