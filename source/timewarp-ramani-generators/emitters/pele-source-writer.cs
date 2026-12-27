#region Purpose
// Emit a machine's diagram from source while guard and behavior expressions are available.
#endregion
#region Design
// Only compilations referencing Ramani.Pele receive this property. The generator itself has no
// Pele dependency. The factory creates fresh statements because StateDb mutates them during layout.
#endregion

namespace TimeWarp.Ramani.Generators;

internal sealed class PeleSourceWriter(MachineModel machineModel) : MermaidEmitter.PeleWriter<string>(machineModel)
{
  private const string Prefix = "global::TimeWarp.Pele.Diagrams.State.";

  private static string Literal(string text) => SymbolDisplay.FormatLiteral(text, quote: true);

  protected override string Line(string id, string text, List<string>? children = null)
  {
    string doc = children is null ? "" : $", Doc = [{string.Join(", ", children)}]";
    return $"new {Prefix}StateStmt({Literal(id)}) {{ StateType = {Prefix}StateType.Default, StateDescription = {Literal(text)}{doc} }}";
  }

  protected override string Edge(string from, string to, string? label) =>
    $"new {Prefix}RelationStmt({Line(from, "")}, {Line(to, "")}, {(label is null ? "null" : Literal(label))})";

  protected override string Note(string id, string text, string position) =>
    $"new {Prefix}StateStmt({Literal(id)}) {{ StateNote = new {Prefix}StateNote({Literal(text)}, {Prefix}NotePosition.{(position == "left of" ? "LeftOf" : "RightOf")}) }}";

  protected override string Choice(string id) => $"new {Prefix}StateStmt({Literal(id)}) {{ StateType = {Prefix}StateType.Choice }}";

  protected override string Divider() => $"new {Prefix}StateStmt(db.GetDividerId()) {{ StateType = {Prefix}StateType.Divider }}";

  protected override string ClassDefinition(string id, string style) => $"new {Prefix}ClassDefStmt({Literal(id)}, {Literal(style)})";

  protected override string ApplyClass(string ids, string style) => $"new {Prefix}ApplyClassStmt({Literal(ids)}, {Literal(style)})";
}
