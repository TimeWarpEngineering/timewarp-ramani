#region Purpose
// Emits a Mermaid stateDiagram-v2 text for one machine from its MachineModel, so the diagram
// is built from the same compile-time model as the dispatch code and cannot drift from the chain.
#endregion
#region Design
// Shape: `public const string Mermaid` on the generated partial class, next to MachineName and
// DefinitionHash, written as a verbatim literal so the generated file shows the diagram as text. It is
// emitted from the model records only, never at runtime, and only for a machine that generates (no
// Ramani error), so a diagram always matches compiled dispatch code. Rejected: a separate generated file
// (it would re-open the partial class in a second hint name and change every single-source generator
// test); a dev-cli command that writes `<machine>.mmd` (it needs the compiled assembly or a second
// interpreter run, and its output can go stale in the tree). A caller that wants a file writes
// `File.WriteAllText("x.mmd", XMachine.Mermaid)`; GitHub renders a Mermaid block or a .mmd file as is.
//
// Labels. A behavior or guard is shown as its method group (`Type.Method`, namespaces dropped) or its
// lambda body with whitespace collapsed, cut to MaxBehaviorLength characters with an ellipsis. Signal
// and type names drop namespaces (a trigger keeps its namespace only when two trigger types share a
// simple name).
// Refusals (task 008) are state description lines, `T / refuse` for each `.Refuse<T>()` and
// `others / refuse` for `.RefuseOthers()`, beside `T / defer`: never an arrow (that is a transition),
// and an ignored pair has no line at all.
// Task 012: a machine-wide `.RefuseOthers()` is drawn once, as a machine-level note `«machine» others /
// refuse` to the left of the top region's initial state (Mermaid has no free-standing note), never as a
// line in every state.
//
// Escaping (any C# identifier, any pseudostate or connection-point string, any guard text):
//   - Ids. A state's id is its name when the name is ASCII `[A-Za-z_][A-Za-z0-9_]*`, is not a Mermaid
//     keyword (case-insensitive: the state grammar's lexer is case-insensitive) and does not end in
//     `_start` or `_end` (Mermaid's ids for a scope's `[*]`). Any other name, and every pseudostate,
//     history vertex and connection point, gets a fresh id: the name with every other character turned
//     into `_`, then `_2`, `_3`, ... until it is free and safe. State names are reserved first, so a fresh
//     id never takes a state's own name. Labels carry the real name, so the drawing shows `État` or
//     `State` while the id is `_tat` or `State_2`.
//   - Text (labels, description lines, notes): Mermaid entity codes for every character its lexer or
//     HTML rendering treats specially: # : ; { } < > & % ` \ become #35; #58; #59; #123; #125; #lt; #gt;
//     #amp; #37; #96; #92;. A quote stays as is there (Mermaid keeps it), so `Log.Add("x")` reads as
//     written; inside a quoted `state "..." as Id` label it becomes #quot;. Line breaks and other control
//     characters become spaces. Mermaid decodes the codes when it renders, so the drawing shows the
//     original text (an unescaped `<<choice>>` in a label, for example, would be dropped as HTML).
//   - The title is front matter, a YAML double-quoted scalar (`\` and `"` escaped).
// Probed against mermaid 11.17 (keywords that break an id: state, note, class, style, classDef, click,
// scale, href, accTitle, accDescr, default; the list below adds the other lexer words to be safe). The
// test-only parse check (tests/timewarp-ramani-tests/mermaid-parse) runs every emitted diagram through
// mermaid.parse.
//
// Partial files (task 005): the Diagram writer, with the layout and the UML mapping, is in
// mermaid-emitter.diagram.cs; the labels and escaping helpers are here.
//
// Literal:
// The C# verbatim literal of the machine's Mermaid text.
//
// Behavior:
// A method group as `Type.Method` (with shortened type arguments), a lambda as its collapsed body.
//
// ShortType:
// A type name without global:: and namespaces, also inside type arguments.
//
// Quoted:
// Text in a `state "..." as Id` label: a quote would end the label.
//
// Comment:
// A `%%` comment runs to the end of the line, so only line breaks need replacing.
#endregion

using System.Text.RegularExpressions;

namespace TimeWarp.Ramani.Generators;

internal static partial class MermaidEmitter
{
  private const int MaxBehaviorLength = 80;

  private static readonly HashSet<string> Keywords = new(StringComparer.OrdinalIgnoreCase)
  {
    "accDescr", "accTitle", "as", "call", "callback", "choice", "class", "classDef", "click", "concurrent", "default",
    "direction", "end", "fork", "hide", "hide_empty", "href", "join", "left", "link", "note", "of", "over", "right",
    "root", "scale", "state", "style",
  };

  private static readonly Regex PlainIdRegex = new("^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.CultureInvariant);

  private static readonly Regex QualifierRegex = new(@"(?:[\p{L}_][\p{L}\p{Nd}_]*\.)+(?=[\p{L}_])", RegexOptions.CultureInvariant);

  private static readonly Regex WhitespaceRegex = new(@"\s+", RegexOptions.CultureInvariant);

  public static string Literal(MachineModel machineModel) => "@\"" + Emit(machineModel).Replace("\"", "\"\"") + "\"";

  public static string Emit(MachineModel machineModel)
  {
    Diagram diagram = new(machineModel);
    return diagram.Write();
  }

  private static string PseudostateKey(string name, bool isChoice) => (isChoice ? "c:" : "j:") + name;

  private static bool IsSafe(string id) =>
    PlainIdRegex.IsMatch(id)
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

  private static string Behavior(ActivityModel activityModel)
  {
    string text;
    if (activityModel.ActivityForm == ActivityForm.MethodGroup)
    {
      string name = activityModel.MethodName!.Replace("global::", string.Empty);
      int generic = name.IndexOf('<');
      string head = generic < 0 ? name : name.Substring(0, generic);
      string arguments = generic < 0 ? string.Empty : QualifierRegex.Replace(name.Substring(generic), string.Empty);
      string[] segments = head.Split('.');
      text = (segments.Length >= 2 ? segments[segments.Length - 2] + "." + segments[segments.Length - 1] : head) + arguments;
    }
    else
    {
      text = WhitespaceRegex.Replace(activityModel.Body!, " ").Trim();
    }

    return text.Length > MaxBehaviorLength ? text.Substring(0, MaxBehaviorLength - 1).TrimEnd() + "…" : text;
  }

  private static string ShortType(string typeName) => QualifierRegex.Replace(typeName.Replace("global::", string.Empty), string.Empty);

  private static string ShortQualified(string typeName) => typeName.Replace("global::", string.Empty);

  private static string Quoted(string text) => Escape(text).Replace("\"", "#quot;");

  private static string Escape(string text)
  {
    StringBuilder escapedStringBuilder = new(text.Length);
    foreach (char c in text)
    {
      escapedStringBuilder.Append
      (
        c switch
        {
          '#' => "#35;",
          ':' => "#58;",
          ';' => "#59;",
          '{' => "#123;",
          '}' => "#125;",
          '<' => "#lt;",
          '>' => "#gt;",
          '&' => "#amp;",
          '%' => "#37;",
          '`' => "#96;",
          '\\' => "#92;",
          _ when char.IsControl(c) => " ",
          _ => c.ToString(),
        }
      );
    }

    return escapedStringBuilder.ToString().Trim();
  }

  private static string Comment(string text) => WhitespaceRegex.Replace(text, " ").Trim();

  private static string Yaml(string text)
  {
    StringBuilder escapedStringBuilder = new(text.Length);
    foreach (char c in text)
    {
      escapedStringBuilder.Append(c switch { '\\' => "\\\\", '"' => "\\\"", _ when char.IsControl(c) => " ", _ => c.ToString() });
    }

    return escapedStringBuilder.ToString();
  }
}
