#region Purpose
// Emits a Mermaid stateDiagram-v2 text for one machine from its MachineModel (063-001), so the diagram
// is built from the same compile-time model as the dispatch code and cannot drift from the chain.
#endregion
#region Design
// Shape (063-001): `public const string Mermaid` on the generated partial class, next to MachineName and
// DefinitionHash, written as a verbatim literal so the generated file shows the diagram as text. It is
// emitted from the model records only, never at runtime, and only for a machine that generates (no
// Ramani error), so a diagram always matches compiled dispatch code. Rejected: a separate generated file
// (it would re-open the partial class in a second hint name and change every single-source generator
// test); a dev-cli command that writes `<machine>.mmd` (it needs the compiled assembly or a second
// interpreter run, and its output can go stale in the tree). A caller that wants a file writes
// `File.WriteAllText("x.mmd", XMachine.Mermaid)`; GitHub renders a Mermaid block or a .mmd file as is.
//
// Layout. The structure is written first: the top region's `[*] --> initial`, then every state in
// declaration order, a composite as `state "Name" as Id { ... }` holding its region's `[*]`, its history
// vertex and its substates, an orthogonal state's regions separated by `--`. Then, at the top level,
// every transition, branch and connection-point edge, in declaration order. Mermaid keeps a state in the
// scope where it was first declared, so a top-level edge to a nested state does not move it (checked with
// Mermaid 11's StateDB). Every state is declared as `state "Name" as Id`: Mermaid uses the first
// description line as the title of a state declared without an alias, which would hide the name.
//
// UML 2.5.1 -> Mermaid mapping:
//   UML element (clause)                     Mermaid
//   State, simple (14.2.3.4)                 `state "Name" as Id`
//   State, composite (14.2.3.4.1)            `state "Name" as Id { ... }`
//   Region of an orthogonal state (14.2.3.2) blocks separated by `--`; the region name is a `%% region`
//                                            comment (Mermaid draws regions without names)
//   initial pseudostate                      `[*] --> Target` inside the region's scope
//   FinalState (14.2.3.6)                    a named state with class `final` (thick border). Not `[*]`:
//                                            Mermaid's `[*]` end is anonymous and one per scope, and
//                                            Ramani's final states are named enum members that appear in
//                                            Configuration; two of them in one region would merge
//   choice (14.2.3.7)                        `state Id <<choice>>`, branches `Id --> T : [guard]`, `[else]`
//   junction (14.2.3.7)                      no Mermaid shape: a state labelled with the junction name, the
//                                            line `«junction»` and class `junction` (filled)
//   shallow / deep history (14.2.3.7)        no Mermaid shape: a state `H` / `H*` with class `history`
//                                            inside the composite (its first region); `GoToHistory(P)`
//                                            targets it and its default transition leaves it
//   entry / exit point (14.2.3.7)            no Mermaid shape: a top-level state labelled with the point
//                                            name, the line `«entryPoint»` / `«exitPoint»` and a dashed
//                                            class; `ExitVia(name)` targets the exit point
//   submachine state (14.2.3.4.7)            a simple state with class `submachine` (dashed border) and the
//                                            line `«submachine» TypeName`; each `.ViaEntry(name, when)` is a
//                                            line `via entry name [guard]`; each `.ViaExit(name, ...)`
//                                            binding is an edge from the state labelled
//                                            `via exit name [guard] / effect` (Mermaid cannot draw a
//                                            connection point reference on the border)
//   entry / exit / doActivity (14.2.3.4.3)   lines `entry / b`, `do / b`, `exit / b` in the state's
//                                            internal behavior compartment (Mermaid description lines); a
//                                            composite gets them in a `note right of` instead, because a
//                                            description line replaces a composite's title in Mermaid
//   internal transition (14.2.3.8.1)         a compartment line `Trigger [guard] / effect`, not an edge
//   deferred trigger (14.2.3.4.4)            a compartment line `Signal / defer`
//   state invariant (14.2.3.4.2)             a compartment line `inv Name {condition}`
//   external transition (14.2.3.8)           `Source --> Target : Trigger [guard] / effect` (14.2.4.9
//                                            notation); `[else]` for the else guard
//   local transition (14.2.3.8.1)            the same edge, label prefixed `«local»` (Mermaid draws no
//                                            difference between local and external)
//   completion transition (14.2.3.8.3)       an edge without a trigger: `[guard] / effect` or no label
//   OnViolation / OnFault<T>                 trigger `InvariantViolated` / `DoActivityFaulted(T)`
//   doActivity result behavior               omitted (not a UML element)
//
// Labels. A behavior or guard is shown as its method group (`Type.Method`, namespaces dropped) or its
// lambda body with whitespace collapsed, cut to MaxBehaviorLength characters with an ellipsis. Signal
// and type names drop namespaces (a trigger keeps its namespace only when two trigger types share a
// simple name).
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
#endregion

using System.Text.RegularExpressions;

namespace TimeWarp.Ramani.Generators;

internal static class MermaidEmitter
{
  private const int MaxBehaviorLength = 80;

  private static readonly HashSet<string> Keywords = new(StringComparer.OrdinalIgnoreCase)
  {
    "accDescr", "accTitle", "as", "call", "callback", "choice", "class", "classDef", "click", "concurrent", "default",
    "direction", "end", "fork", "hide", "hide_empty", "href", "join", "left", "link", "note", "of", "over", "right",
    "root", "scale", "state", "style",
  };

  private static readonly Regex PlainId = new("^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.CultureInvariant);

  private static readonly Regex Qualifier = new(@"(?:[\p{L}_][\p{L}\p{Nd}_]*\.)+(?=[\p{L}_])", RegexOptions.CultureInvariant);

  private static readonly Regex Whitespace = new(@"\s+", RegexOptions.CultureInvariant);

  /// <summary>The C# verbatim literal of the machine's Mermaid text.</summary>
  public static string Literal(MachineModel model) => "@\"" + Emit(model).Replace("\"", "\"\"") + "\"";

  public static string Emit(MachineModel model)
  {
    Diagram diagram = new(model);
    return diagram.Write();
  }

  private sealed class Diagram
  {
    private readonly MachineModel Model;
    private readonly StringBuilder Text = new();
    private readonly HashSet<string> Used = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> StateIds = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> HistoryIds = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> PseudostateIds = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> ConnectionPointIds = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, List<string>> Classes = new(StringComparer.Ordinal);
    private readonly HashSet<string> DuplicateSignalNames;
    private int Depth;

    public Diagram(MachineModel model)
    {
      Model = model;
      DuplicateSignalNames = new HashSet<string>
      (
        model.Triggers.GroupBy(static trigger => trigger.SimpleName, StringComparer.Ordinal).Where(static group => group.Count() > 1).Select(static group => group.Key),
        StringComparer.Ordinal
      );

      // State names first, so a fresh id never takes a state's own name.
      foreach (StateModel state in model.States)
      {
        if (IsSafe(state.Name) && Used.Add(state.Name))
        {
          StateIds[state.Name] = state.Name;
        }
      }

      foreach (StateModel state in model.States)
      {
        if (!StateIds.ContainsKey(state.Name))
        {
          StateIds[state.Name] = Fresh(state.Name);
        }
      }

      foreach (StateModel state in model.States)
      {
        if (state.History is not null)
        {
          HistoryIds[state.Name] = Fresh(state.Name + "_H");
        }
      }

      foreach (PseudostateModel pseudostate in model.Pseudostates)
      {
        PseudostateIds[PseudostateKey(pseudostate.Name, pseudostate.IsChoice)] = Fresh(pseudostate.Identifier);
      }

      foreach (ConnectionPointModel point in model.ConnectionPoints)
      {
        ConnectionPointIds[point.Name] = Fresh(point.Name);
      }
    }

    public string Write()
    {
      Text.Append("---\n");
      Text.Append("title: \"").Append(Yaml(Model.MachineName)).Append("\"\n");
      Text.Append("---\n");
      Text.Append("stateDiagram-v2\n");
      Depth = 1;

      if (Model.InitialState is string initial)
      {
        Line($"[*] --> {StateId(initial)}");
      }

      foreach (StateModel state in Model.States.Where(static state => state.Parent is null))
      {
        WriteState(state);
      }

      foreach (ConnectionPointModel point in Model.ConnectionPoints)
      {
        string id = ConnectionPointIds[point.Name];
        Line($"state \"{Quoted(point.Name)}\" as {id}");
        Line($"{id} : {(point.IsEntry ? "«entryPoint»" : "«exitPoint»")}");
        AddClass(point.IsEntry ? "entryPoint" : "exitPoint", id);
      }

      foreach (PseudostateModel pseudostate in Model.Pseudostates)
      {
        string id = PseudostateIds[PseudostateKey(pseudostate.Name, pseudostate.IsChoice)];
        if (pseudostate.IsChoice)
        {
          Line($"state {id} <<choice>>");
        }
        else
        {
          Line($"state \"{Quoted(pseudostate.Name)}\" as {id}");
          Line($"{id} : «junction»");
          AddClass("junction", id);
        }
      }

      foreach (ConnectionPointModel point in Model.ConnectionPoints.Where(static point => point.IsEntry))
      {
        Line($"{ConnectionPointIds[point.Name]} --> {StateId(point.Target!)}");
      }

      foreach (TransitionModel transition in Model.Transitions.Where(static transition => !transition.IsInternal))
      {
        Edge(StateId(transition.Source), TargetId(transition), TransitionLabel(transition));
      }

      foreach (StateModel state in Model.States)
      {
        if (state.History is HistoryModel { Default: string target })
        {
          Line($"{HistoryIds[state.Name]} --> {StateId(target)}");
        }
      }

      foreach (PseudostateModel pseudostate in Model.Pseudostates)
      {
        string id = PseudostateIds[PseudostateKey(pseudostate.Name, pseudostate.IsChoice)];
        foreach (BranchModel branch in pseudostate.Branches)
        {
          Edge(id, StateId(branch.Target), branch.IsElse ? "[else]" : branch.Guard is ActivityModel guard ? $"[{Behavior(guard)}]" : string.Empty);
        }
      }

      foreach (KeyValuePair<string, List<string>> entry in Classes)
      {
        Line($"classDef {entry.Key} {ClassStyle(entry.Key)}");
        Line($"class {string.Join(",", entry.Value)} {entry.Key}");
      }

      return Text.ToString();
    }

    private void WriteState(StateModel state)
    {
      string id = StateIds[state.Name];
      string label = $"state \"{Quoted(state.Name)}\" as {id}";
      List<string> compartment = Compartment(state);
      if (state.IsFinal)
      {
        AddClass("final", id);
      }

      if (state.IsSubmachineState)
      {
        AddClass("submachine", id);
      }

      if (state.RegionCount == 0)
      {
        Line(label);
        foreach (string line in compartment)
        {
          Line($"{id} : {line}");
        }

        return;
      }

      Line(label + " {");
      Depth++;
      string?[] initials = state.RegionInitials();
      StateModel[] children = Model.States.Where(child => child.Parent == state.Name).ToArray();
      for (int region = 0; region < state.RegionCount; region++)
      {
        if (region > 0)
        {
          Line("--");
        }

        if (state.Regions.Length > 0)
        {
          Line($"%% region {Comment(state.RegionName(region))}");
        }

        if (initials[region] is string initial)
        {
          Line($"[*] --> {StateId(initial)}");
        }

        if (region == 0 && state.History is HistoryModel history)
        {
          string historyId = HistoryIds[state.Name];
          Line($"state \"{(history.IsDeep ? "H*" : "H")}\" as {historyId}");
          AddClass("history", historyId);
        }

        foreach (StateModel child in children.Where(child => child.RegionIndex == region))
        {
          WriteState(child);
        }
      }

      Depth--;
      Line("}");
      if (compartment.Count > 0)
      {
        Line($"note right of {id}");
        Depth++;
        foreach (string line in compartment)
        {
          Line(line);
        }

        Depth--;
        Line("end note");
      }
    }

    // The internal behavior compartment (14.2.4.4), already escaped.
    private List<string> Compartment(StateModel state)
    {
      List<string> lines = [];
      if (state.Submachine is SubmachineModel submachine)
      {
        lines.Add(Escape($"«submachine» {ShortType(submachine.TypeName)}"));
      }

      if (state.Entry is ActivityModel entry)
      {
        lines.Add(Escape($"entry / {Behavior(entry)}"));
      }

      if (state.DoActivity is DoActivityModel doActivity)
      {
        lines.Add(Escape($"do / {Behavior(doActivity.Activity)}"));
      }

      if (state.Exit is ActivityModel exit)
      {
        lines.Add(Escape($"exit / {Behavior(exit)}"));
      }

      foreach (TransitionModel transition in Model.Transitions.Where(transition => transition.IsInternal && transition.Source == state.Name))
      {
        lines.Add(Escape(Label(TriggerText(transition), transition.Guard, transition.IsElse, transition.Effect)));
      }

      foreach (string deferred in state.Deferred)
      {
        lines.Add(Escape($"{ShortType(deferred)} / defer"));
      }

      foreach (InvariantModel invariant in state.Invariants)
      {
        lines.Add(Escape($"inv {invariant.Name} {{{Behavior(invariant.Condition)}}}"));
      }

      if (state.Submachine is SubmachineModel reference)
      {
        foreach (EntryReferenceModel via in reference.Entries)
        {
          lines.Add(Escape(via.Guard is ActivityModel guard ? $"via entry {via.Name} [{Behavior(guard)}]" : $"via entry {via.Name}"));
        }
      }

      return lines;
    }

    private string TransitionLabel(TransitionModel transition)
    {
      string trigger = transition.IsViaExit ? $"via exit {transition.ViaExitPoint}" : TriggerText(transition);
      string label = Label(trigger, transition.Guard, transition.IsElse, transition.Effect);
      return transition.IsLocal ? ("«local» " + label).TrimEnd() : label;
    }

    private string TriggerText(TransitionModel transition)
    {
      if (transition.IsCompletion || transition.IsViaExit || transition.TriggerId < 0 || transition.TriggerId >= Model.Triggers.Length)
      {
        return string.Empty;
      }

      TriggerModel trigger = Model.Triggers[transition.TriggerId];
      string name = DuplicateSignalNames.Contains(trigger.SimpleName) ? ShortQualified(trigger.SignalTypeName) : trigger.SimpleName;
      return transition.FaultType is string fault ? $"{name}({ShortType(fault)})" : name;
    }

    private static string Label(string trigger, ActivityModel? guard, bool isElse, ActivityModel? effect)
    {
      List<string> parts = [];
      if (trigger.Length > 0)
      {
        parts.Add(trigger);
      }

      if (isElse)
      {
        parts.Add("[else]");
      }
      else if (guard is not null)
      {
        parts.Add($"[{Behavior(guard)}]");
      }

      if (effect is not null)
      {
        parts.Add($"/ {Behavior(effect)}");
      }

      return string.Join(" ", parts);
    }

    private void Edge(string from, string to, string label) =>
      Line(label.Length == 0 ? $"{from} --> {to}" : $"{from} --> {to} : {Escape(label)}");

    private string TargetId(TransitionModel transition) => transition.TargetKind switch
    {
      TransitionTargetKind.Choice => PseudostateIds[PseudostateKey(transition.Target, isChoice: true)],
      TransitionTargetKind.Junction => PseudostateIds[PseudostateKey(transition.Target, isChoice: false)],
      TransitionTargetKind.History => HistoryIds[transition.Target],
      TransitionTargetKind.ExitPoint => ConnectionPointIds[transition.Target],
      _ => StateId(transition.Target),
    };

    private string StateId(string name) => StateIds.TryGetValue(name, out string? id) ? id : Fresh(name);

    private string Fresh(string name)
    {
      StringBuilder sanitized = new();
      foreach (char c in name)
      {
        sanitized.Append(c is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or (>= '0' and <= '9') or '_' ? c : '_');
      }

      string root = sanitized.Length == 0 || char.IsDigit(sanitized[0]) ? "v_" + sanitized : sanitized.ToString();
      string candidate = root;
      for (int suffix = 2; !IsSafe(candidate) || Used.Contains(candidate); suffix++)
      {
        candidate = $"{root}_{suffix}";
      }

      Used.Add(candidate);
      return candidate;
    }

    private void AddClass(string name, string id)
    {
      if (!Classes.TryGetValue(name, out List<string>? ids))
      {
        Classes[name] = ids = [];
      }

      ids.Add(id);
    }

    private void Line(string line) => Text.Append(' ', Depth * 2).Append(line).Append('\n');
  }

  private static string PseudostateKey(string name, bool isChoice) => (isChoice ? "c:" : "j:") + name;

  private static bool IsSafe(string id) =>
    PlainId.IsMatch(id)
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

  // A method group as `Type.Method` (with shortened type arguments), a lambda as its collapsed body.
  private static string Behavior(ActivityModel activity)
  {
    string text;
    if (activity.Form == ActivityForm.MethodGroup)
    {
      string name = activity.MethodName!.Replace("global::", string.Empty);
      int generic = name.IndexOf('<');
      string head = generic < 0 ? name : name.Substring(0, generic);
      string arguments = generic < 0 ? string.Empty : Qualifier.Replace(name.Substring(generic), string.Empty);
      string[] segments = head.Split('.');
      text = (segments.Length >= 2 ? segments[segments.Length - 2] + "." + segments[segments.Length - 1] : head) + arguments;
    }
    else
    {
      text = Whitespace.Replace(activity.Body!, " ").Trim();
    }

    return text.Length > MaxBehaviorLength ? text.Substring(0, MaxBehaviorLength - 1).TrimEnd() + "…" : text;
  }

  // A type name without global:: and namespaces, also inside type arguments.
  private static string ShortType(string typeName) => Qualifier.Replace(typeName.Replace("global::", string.Empty), string.Empty);

  private static string ShortQualified(string typeName) => typeName.Replace("global::", string.Empty);

  // Text in a `state "..." as Id` label: a quote would end the label.
  private static string Quoted(string text) => Escape(text).Replace("\"", "#quot;");

  private static string Escape(string text)
  {
    StringBuilder escaped = new(text.Length);
    foreach (char c in text)
    {
      escaped.Append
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

    return escaped.ToString().Trim();
  }

  // A `%%` comment runs to the end of the line, so only line breaks need replacing.
  private static string Comment(string text) => Whitespace.Replace(text, " ").Trim();

  private static string Yaml(string text)
  {
    StringBuilder escaped = new(text.Length);
    foreach (char c in text)
    {
      escaped.Append(c switch { '\\' => "\\\\", '"' => "\\\"", _ when char.IsControl(c) => " ", _ => c.ToString() });
    }

    return escaped.ToString();
  }
}
