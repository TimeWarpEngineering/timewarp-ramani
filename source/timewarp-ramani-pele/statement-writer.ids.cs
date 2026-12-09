#region Purpose
// Vertex ids for the Pele drawing (063-001's rule) and the statement shapes the writer emits:
// declared states, compartment lines, relations and style classes.
#endregion
#region Design
// Statement shapes follow the Mermaid parser (064-001 notes): a state named in a relation is
// `{ Type = "default", StateDescription = "" }`, `[*]` is a StateStmt with that id, a note is a bare StateStmt
// with Note set, `Id : line` is a StateStmt with that description, and a divider is
// `{ Type = "divider" }` with its id from StateDb.GetDividerId on the same db.
// Ids: 063-001's rule, so a state has the same id in both drawings. The id is the state name when it is
// ASCII `[A-Za-z_][A-Za-z0-9_]*`, not a Mermaid keyword (the list includes `root`, Pele's root id) and
// does not end in `_start` or `_end` (Pele's ids for `[*]`); any other name, and every pseudostate,
// history vertex and connection point, gets a fresh id (a pseudostate's from its generated C# identifier,
// "pr-phase" -> "PrPhase"). Ids never reach the drawing as text.
//
// IdentifierOf:
// The generator's C# identifier for a pseudostate name ("pr-phase" -> "PrPhase"), the root of its id.
//
// Declared:
// `state "Name" as Id`: the name is the state's label.
//
// Line:
// `Id : line`: one more line in the state's compartment (already Pele text).
#endregion

using System.Text.RegularExpressions;

namespace TimeWarp.Ramani.Pele;

internal sealed partial class StatementWriter
{
  private static string IdentifierOf(string name)
  {
    StringBuilder identifierStringBuilder = new();
    bool upper = true;
    foreach (char c in name)
    {
      if (!char.IsLetterOrDigit(c))
      {
        upper = true;
        continue;
      }

      identifierStringBuilder.Append(upper ? char.ToUpperInvariant(c) : c);
      upper = false;
    }

    return identifierStringBuilder.Length > 0 && char.IsDigit(identifierStringBuilder[0]) ? "Pseudostate" + identifierStringBuilder : identifierStringBuilder.ToString();
  }

  private string IdOf(Vertex vertex) => vertex switch
  {
    Pseudostate { PseudostateKind: PseudostateKind.DeepHistory or PseudostateKind.ShallowHistory } historyPseudostate => HistoryIds[historyPseudostate.ContainerRegion!.State!],
    _ => Ids[vertex],
  };

  private static StateStmt Declared(string id, string name) => new(id) { Type = "default", StateDescription = Text(name) };

  private static StateStmt Line(string id, string line) => new(id) { Type = "default", StateDescription = line };

  private static RelationStmt Relation(string from, string to, string? label) =>
    new(Named(from), Named(to), string.IsNullOrEmpty(label) ? null : label);

  private static StateStmt Named(string id) => new(id) { Type = "default", StateDescription = "" };

  private string Fresh(string name)
  {
    StringBuilder sanitizedStringBuilder = new();
    foreach (char c in name)
    {
      sanitizedStringBuilder.Append(c is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or (>= '0' and <= '9') or '_' ? c : '_');
    }

    string root = sanitizedStringBuilder.Length == 0 || char.IsDigit(sanitizedStringBuilder[0]) ? "v_" + sanitizedStringBuilder : sanitizedStringBuilder.ToString();
    string candidate = root;
    for (int suffix = 2; !IsSafe(candidate) || Used.Contains(candidate); suffix++)
    {
      candidate = $"{root}_{suffix.ToString(CultureInfo.InvariantCulture)}";
    }

    Used.Add(candidate);
    return candidate;
  }

  private void AddClass(string name, string id)
  {
    if (!ClassesSortedDictionary.TryGetValue(name, out List<string>? ids))
    {
      ClassesSortedDictionary[name] = ids = [];
    }

    ids.Add(id);
  }

  private static bool IsSafe(string id) =>
    PlainId().IsMatch(id)
    && !Keywords.Contains(id)
    && !id.EndsWith("_start", StringComparison.OrdinalIgnoreCase)
    && !id.EndsWith("_end", StringComparison.OrdinalIgnoreCase);

  private static string ClassStyle(string name) => name switch
  {
    "final" => "stroke-width:3px",
    "history" => "font-weight:bold",
    "junction" => "fill:black,color:white",
    "submachine" => "stroke-dasharray:6 3",
    _ => "fill:white,stroke-dasharray:2 2",
  };

  [GeneratedRegex("^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.CultureInvariant)]
  private static partial Regex PlainId();
}
