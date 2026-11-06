#region Purpose
// Maps a built Ramani machine (UML 2.5.1 object model) to Pele state-diagram statements: 063-001's UML ->
// Mermaid mapping, written as the statements the Mermaid parser would give Pele for that text.
#endregion
#region Design
// Same mapping and order as the generator's MermaidEmitter (063-001), so the drawing reads like the
// committed .mmd snapshots:
//   1. the top region's `[*] --> initial`;
//   2. every top-level state in declaration order. A simple state is `state "Name" as Id` plus one
//      `Id : line` statement per compartment line. A composite holds, per region, its `[*] --> initial`,
//      the history vertex (first region only) and its substates; regions are separated by dividers; its
//      compartment lines go in a `note right of` after it, because Pele (like Mermaid) refuses a composite
//      with more than one description;
//   3. connection points, then choice and junction pseudostates, at the top level;
//   4. entry-point edges, external and local transitions (internal ones are compartment lines),
//      history default edges, then choice and junction branches;
//   5. one classDef and one class statement per style class, sorted by name.
// UML 2.5.1 -> state diagram mapping (063-001's table; Pele has no shape for the rows marked *):
//   State, simple / composite            a state / a state with a document
//   Region of an orthogonal state        a divider between region documents (regions draw without names)
//   initial pseudostate                  `[*]` start in the region's document
//   FinalState                           a named state with class `final` (stroke-width:3px)
//   choice                               a `choice` state; branches labelled `[guard]` or `[else]`
//   * junction                           a state with the line `«junction»`, class `junction` (filled)
//   * shallow / deep history             a state `H` / `H*`, class `history`, in the composite's first region
//   * entry / exit point                 a top-level state with the line `«entryPoint»` / `«exitPoint»`, a
//                                        dashed class; an exit transition targets it
//   * submachine state                   class `submachine` (dashed) and the line `«submachine» Type`; each
//                                        entry reference is a line `via entry name [guard]`; each exit
//                                        binding an edge labelled `via exit name [guard] / effect`
//   entry / do / exit                    lines `entry / b`, `do / b`, `exit / b`
//   internal transition                  a line `Trigger [guard] / effect`
//   deferred trigger                     a line `Signal / defer`
//   state invariant                      a line `inv Name {condition}`
//   external / local transition          an edge `Trigger [guard] / effect`; `«local»` prefix when local
//   completion transition                an edge without a trigger
//   fault transition                     trigger `DoActivityFaulted(ExceptionType)`
// Differences from the generator, all from the run-time model: guard and behavior text is the caller's
// (RamaniDiagramOptions.DescribeBehavior), `…` when unknown; region names are not drawn (the Mermaid
// output has them only as comments); a branch with an effect still shows only its guard, as 063-001 does.
// Statement shapes follow the Mermaid parser (064-001 notes): a state named in a relation is
// `{ Type = "default", Description = "" }`, `[*]` is a StateStmt with that id, a note is a bare StateStmt
// with Note set, `Id : line` is a StateStmt with that description, and a divider is
// `{ Type = "divider" }` with its id from StateDb.GetDividerId on the same db.
// Ids: 063-001's rule, so a state has the same id in both drawings. The id is the state name when it is
// ASCII `[A-Za-z_][A-Za-z0-9_]*`, not a Mermaid keyword (the list includes `root`, Pele's root id) and
// does not end in `_start` or `_end` (Pele's ids for `[*]`); any other name, and every pseudostate,
// history vertex and connection point, gets a fresh id (a pseudostate's from its generated C# identifier,
// "pr-phase" -> "PrPhase"). Ids never reach the drawing as text.
// Text: Pele lays labels out as markup (inline HTML, `*` and `_` emphasis, `\n` and `<br>` breaks, `$$`
// TeX, `fa:fa-` icons, HTML entities) and AddDescription drops a leading colon. Text writes those
// characters as numeric entities, which Pele decodes back, so a label shows exactly the name or text it
// was given. Control characters become spaces, as in 063-001.
// Identity: vertices are compared by reference (the model's own rule: Region.Outgoing uses ReferenceEquals).
#endregion

using System.Text.RegularExpressions;
using UmlState = TimeWarp.Ramani.Uml.State;

namespace TimeWarp.Ramani.Pele;

internal sealed partial class StatementWriter
{
  private const int MaxBehaviorLength = 80;

  private const string Elided = "…";

  private static readonly HashSet<string> Keywords = new(StringComparer.OrdinalIgnoreCase)
  {
    "accDescr", "accTitle", "as", "call", "callback", "choice", "class", "classDef", "click", "concurrent", "default",
    "direction", "end", "fork", "hide", "hide_empty", "href", "join", "left", "link", "note", "of", "over", "right",
    "root", "scale", "state", "style",
  };

  private readonly TimeWarp.Ramani.StateMachineDefinition Definition;
  private readonly StateDb Db;
  private readonly RamaniDiagramOptions Options;
  private readonly List<UmlState> States = [];
  private readonly Dictionary<UmlState, int> Order = new(ReferenceEqualityComparer.Instance);
  private readonly List<Pseudostate> Branching = [];
  private readonly List<Transition> Transitions = [];
  private readonly Dictionary<object, string> Ids = new(ReferenceEqualityComparer.Instance);
  private readonly Dictionary<UmlState, string> HistoryIds = new(ReferenceEqualityComparer.Instance);
  private readonly HashSet<string> Used = new(StringComparer.Ordinal);
  private readonly SortedDictionary<string, List<string>> Classes = new(StringComparer.Ordinal);
  private readonly HashSet<string> DuplicateSignalNames = new(StringComparer.Ordinal);

  public StatementWriter(TimeWarp.Ramani.StateMachineDefinition definition, StateDb db, RamaniDiagramOptions options)
  {
    Definition = definition;
    Db = db;
    Options = options;
    foreach (Region region in definition.Regions)
    {
      Collect(region);
    }

    FindDuplicateSignalNames();

    // State names first, so a fresh id never takes a state's own name.
    foreach (UmlState state in States)
    {
      string name = state.Name!;
      if (IsSafe(name) && Used.Add(name))
      {
        Ids[state] = name;
      }
    }

    foreach (UmlState state in States)
    {
      if (!Ids.ContainsKey(state))
      {
        Ids[state] = Fresh(state.Name!);
      }
    }

    foreach (UmlState state in States)
    {
      if (HistoryOf(state) is not null)
      {
        HistoryIds[state] = Fresh(state.Name + "_H");
      }
    }

    foreach (Pseudostate pseudostate in Branching)
    {
      Ids[pseudostate] = Fresh(IdentifierOf(pseudostate.Name ?? string.Empty));
    }

    foreach (Pseudostate point in definition.ConnectionPoints)
    {
      Ids[point] = Fresh(point.Name ?? "point");
    }
  }

  public List<Stmt> Write()
  {
    List<Stmt> doc = [];
    if (Options.Direction is string direction)
    {
      doc.Add(new DirectionStmt(direction));
    }

    Region top = Definition.Regions[0];
    if (InitialTarget(top) is Vertex initial)
    {
      doc.Add(Relation("[*]", IdOf(initial), null));
    }

    foreach (Region region in Definition.Regions)
    {
      foreach (Vertex vertex in region.Subvertices)
      {
        if (vertex is UmlState state)
        {
          WriteState(doc, state);
        }
      }
    }

    foreach (Pseudostate point in Definition.ConnectionPoints)
    {
      string id = Ids[point];
      bool entry = point.Kind == PseudostateKind.EntryPoint;
      doc.Add(Declared(id, point.Name ?? string.Empty));
      doc.Add(Line(id, entry ? "«entryPoint»" : "«exitPoint»"));
      AddClass(entry ? "entryPoint" : "exitPoint", id);
    }

    foreach (Pseudostate pseudostate in Branching)
    {
      string id = Ids[pseudostate];
      if (pseudostate.Kind == PseudostateKind.Choice)
      {
        doc.Add(new StateStmt(id) { Type = "choice" });
      }
      else
      {
        doc.Add(Declared(id, pseudostate.Name ?? string.Empty));
        doc.Add(Line(id, "«junction»"));
        AddClass("junction", id);
      }
    }

    foreach (Pseudostate point in Definition.ConnectionPoints)
    {
      if (point.Kind != PseudostateKind.EntryPoint)
      {
        continue;
      }

      foreach (Transition transition in Transitions)
      {
        if (ReferenceEquals(transition.Source, point))
        {
          doc.Add(Relation(Ids[point], IdOf(transition.Target), null));
        }
      }
    }

    foreach (Transition transition in Ordered())
    {
      doc.Add(Relation(SourceId(transition), IdOf(transition.Target), TransitionLabel(transition)));
    }

    foreach (UmlState state in States)
    {
      if (HistoryOf(state) is Pseudostate history)
      {
        foreach (Transition transition in history.Container!.Outgoing(history))
        {
          doc.Add(Relation(HistoryIds[state], IdOf(transition.Target), null));
        }
      }
    }

    foreach (Pseudostate pseudostate in Branching)
    {
      foreach (Transition branch in pseudostate.Container!.Outgoing(pseudostate))
      {
        string label = branch.Guard is { IsElse: true } ? "[else]" : branch.Guard is { } guard ? $"[{Describe(guard.Specification)}]" : string.Empty;
        doc.Add(Relation(Ids[pseudostate], IdOf(branch.Target), Text(label)));
      }
    }

    foreach (KeyValuePair<string, List<string>> entry in Classes)
    {
      doc.Add(new ClassDefStmt(entry.Key, ClassStyle(entry.Key)));
      doc.Add(new ApplyClassStmt(string.Join(",", entry.Value), entry.Key));
    }

    return doc;
  }

  /// <summary>
  /// <paramref name="text"/> as Pele label text: control characters as spaces, trimmed, and every character
  /// Pele reads as markup written as a numeric entity, which Pele decodes back.
  /// </summary>
  public static string Text(string text)
  {
    StringBuilder escaped = new(text.Length);
    foreach (char c in text.Trim())
    {
      escaped.Append
      (
        c switch
        {
          '&' => "&amp;",
          '<' => "&lt;",
          '>' => "&gt;",
          '\\' => "&#92;",
          '*' => "&#42;",
          '_' => "&#95;",
          '$' => "&#36;",
          ':' => "&#58;",
          'ﬂ' => "&#64258;",
          _ when char.IsControl(c) => " ",
          _ => c.ToString(),
        }
      );
    }

    return escaped.ToString().Trim();
  }

  private void Collect(Region region)
  {
    Transitions.AddRange(region.Transitions);
    foreach (Vertex vertex in region.Subvertices)
    {
      switch (vertex)
      {
        case UmlState state:
          States.Add(state);
          foreach (Region owned in state.Regions)
          {
            Collect(owned);
          }

          // Post-order: the generator adds a composite after its substates, so its transitions follow theirs.
          Order[state] = Order.Count;
          break;
        case Pseudostate { Kind: PseudostateKind.Choice or PseudostateKind.Junction } pseudostate:
          Branching.Add(pseudostate);
          break;
      }
    }
  }

  // A trigger keeps its namespace only when two signal types share a simple name (063-001).
  private void FindDuplicateSignalNames()
  {
    Dictionary<string, Type> seen = new(StringComparer.Ordinal);
    void See(Type type)
    {
      string name = ShortType(type);
      if (seen.TryGetValue(name, out Type? other))
      {
        if (other != type)
        {
          DuplicateSignalNames.Add(name);
        }
      }
      else
      {
        seen[name] = type;
      }
    }

    foreach (Transition transition in Transitions)
    {
      foreach (Trigger trigger in transition.Triggers)
      {
        See(trigger.SignalType);
      }
    }

    foreach (UmlState state in States)
    {
      foreach (Trigger trigger in state.DeferrableTriggers)
      {
        See(trigger.SignalType);
      }
    }
  }

  private void WriteState(List<Stmt> doc, UmlState state)
  {
    string id = Ids[state];
    List<string> compartment = Compartment(state);
    if (state is FinalState)
    {
      AddClass("final", id);
    }

    if (state.IsSubmachineState)
    {
      AddClass("submachine", id);
    }

    if (!state.IsComposite)
    {
      doc.Add(Declared(id, state.Name!));
      foreach (string line in compartment)
      {
        doc.Add(Line(id, line));
      }

      return;
    }

    StateStmt composite = Declared(id, state.Name!);
    composite.Doc = [];
    for (int index = 0; index < state.Regions.Count; index++)
    {
      Region region = state.Regions[index];
      if (index > 0)
      {
        composite.Doc.Add(new StateStmt(Db.GetDividerId()) { Type = "divider" });
      }

      if (InitialTarget(region) is Vertex initial)
      {
        composite.Doc.Add(Relation("[*]", IdOf(initial), null));
      }

      if (index == 0 && region.History is Pseudostate history)
      {
        string historyId = HistoryIds[state];
        composite.Doc.Add(Declared(historyId, history.Kind == PseudostateKind.DeepHistory ? "H*" : "H"));
        AddClass("history", historyId);
      }

      foreach (Vertex vertex in region.Subvertices)
      {
        if (vertex is UmlState child)
        {
          WriteState(composite.Doc, child);
        }
      }
    }

    doc.Add(composite);
    if (compartment.Count > 0)
    {
      doc.Add(new StateStmt(id) { Note = new StateNote(string.Join("\n", compartment), "right of") });
    }
  }

  // The internal behavior compartment (UML 2.5.1 14.2.4.4), as Pele text.
  private List<string> Compartment(UmlState state)
  {
    List<string> lines = [];
    if (state.Submachine is Type submachine)
    {
      lines.Add(Text($"«submachine» {ShortType(submachine)}"));
    }

    if (state.Entry is Delegate entry)
    {
      lines.Add(Text($"entry / {Describe(entry)}"));
    }

    if (state.DoActivity is Delegate doActivity)
    {
      lines.Add(Text($"do / {Describe(doActivity)}"));
    }

    if (state.Exit is Delegate exit)
    {
      lines.Add(Text($"exit / {Describe(exit)}"));
    }

    foreach (Transition transition in Transitions)
    {
      if (transition.Kind == TransitionKind.Internal && ReferenceEquals(transition.Source, state))
      {
        lines.Add(Text(Label(TriggerText(transition), transition.Guard, transition.Effect)));
      }
    }

    foreach (Trigger deferred in state.DeferrableTriggers)
    {
      lines.Add(Text($"{SignalName(deferred.SignalType)} / defer"));
    }

    foreach (Constraint invariant in state.Invariants)
    {
      lines.Add(Text($"inv {invariant.Name} {{{Describe(invariant.Specification)}}}"));
    }

    foreach (ConnectionPointReference via in state.Connections)
    {
      if (via.Kind == PseudostateKind.EntryPoint)
      {
        lines.Add(Text(via.Guard is Delegate guard ? $"via entry {via.Name} [{Describe(guard)}]" : $"via entry {via.Name}"));
      }
    }

    return lines;
  }

  // External and local transitions out of states (and out of a submachine state's exit references), in the
  // generator's order: by source state, a composite after its substates (post-order), and each state's own
  // transitions in declaration order (the index breaks ties).
  private List<Transition> Ordered()
  {
    List<(int Order, int Index, Transition Transition)> found = [];
    for (int index = 0; index < Transitions.Count; index++)
    {
      Transition transition = Transitions[index];
      if (transition.Kind == TransitionKind.Internal || SourceState(transition) is not UmlState source)
      {
        continue;
      }

      found.Add((Order[source], index, transition));
    }

    found.Sort(static (a, b) => a.Order != b.Order ? a.Order.CompareTo(b.Order) : a.Index.CompareTo(b.Index));
    List<Transition> ordered = new(found.Count);
    foreach ((_, _, Transition transition) in found)
    {
      ordered.Add(transition);
    }

    return ordered;
  }

  private static UmlState? SourceState(Transition transition) => transition.Source switch
  {
    UmlState state => state,
    ConnectionPointReference reference => reference.Owner,
    _ => null,
  };

  private string SourceId(Transition transition) => Ids[SourceState(transition)!];

  private string TransitionLabel(Transition transition)
  {
    string trigger = transition.Source is ConnectionPointReference exit ? $"via exit {exit.Name}" : TriggerText(transition);
    string label = Label(trigger, transition.Guard, transition.Effect);
    return Text(transition.Kind == TransitionKind.Local ? ("«local» " + label).TrimEnd() : label);
  }

  private string TriggerText(Transition transition)
  {
    if (transition.Source is ConnectionPointReference)
    {
      return string.Empty;
    }

    List<string> names = [];
    foreach (Trigger trigger in transition.Triggers)
    {
      string name = SignalName(trigger.SignalType);
      names.Add(transition.FaultType is Type fault ? $"{name}({ShortType(fault)})" : name);
    }

    return string.Join(", ", names);
  }

  private string Label(string trigger, Constraint? guard, Delegate? effect)
  {
    List<string> parts = [];
    if (trigger.Length > 0)
    {
      parts.Add(trigger);
    }

    if (guard is { IsElse: true })
    {
      parts.Add("[else]");
    }
    else if (guard is not null)
    {
      parts.Add($"[{Describe(guard.Specification)}]");
    }

    if (effect is not null)
    {
      parts.Add($"/ {Describe(effect)}");
    }

    return string.Join(" ", parts);
  }

  private string Describe(Delegate? behavior)
  {
    string? text = behavior is null ? null : Options.DescribeBehavior?.Invoke(behavior);
    if (string.IsNullOrWhiteSpace(text))
    {
      return Elided;
    }

    text = Whitespace().Replace(text, " ").Trim();
    return text.Length > MaxBehaviorLength ? text[..(MaxBehaviorLength - 1)].TrimEnd() + Elided : text;
  }

  private string SignalName(Type type) => DuplicateSignalNames.Contains(ShortType(type)) ? QualifiedType(type) : ShortType(type);

  // The generator's C# identifier for a pseudostate name ("pr-phase" -> "PrPhase"), the root of its id.
  private static string IdentifierOf(string name)
  {
    StringBuilder identifier = new();
    bool upper = true;
    foreach (char c in name)
    {
      if (!char.IsLetterOrDigit(c))
      {
        upper = true;
        continue;
      }

      identifier.Append(upper ? char.ToUpperInvariant(c) : c);
      upper = false;
    }

    return identifier.Length > 0 && char.IsDigit(identifier[0]) ? "Pseudostate" + identifier : identifier.ToString();
  }

  private static Pseudostate? HistoryOf(UmlState state) => state.Regions.Count > 0 ? state.Regions[0].History : null;

  private static Vertex? InitialTarget(Region region)
  {
    foreach (Transition transition in region.Outgoing(region.Initial))
    {
      return transition.Target;
    }

    return null;
  }

  private string IdOf(Vertex vertex) => vertex switch
  {
    Pseudostate { Kind: PseudostateKind.DeepHistory or PseudostateKind.ShallowHistory } history => HistoryIds[history.Container!.State!],
    _ => Ids[vertex],
  };

  // `state "Name" as Id`: the name is the state's label.
  private static StateStmt Declared(string id, string name) => new(id) { Type = "default", Description = Text(name) };

  // `Id : line`: one more line in the state's compartment (already Pele text).
  private static StateStmt Line(string id, string line) => new(id) { Type = "default", Description = line };

  private static RelationStmt Relation(string from, string to, string? label) =>
    new(Named(from), Named(to), string.IsNullOrEmpty(label) ? null : label);

  private static StateStmt Named(string id) => new(id) { Type = "default", Description = "" };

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
      candidate = $"{root}_{suffix.ToString(CultureInfo.InvariantCulture)}";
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

  // A type name without its namespace, also inside type arguments: List`1[Foo.Bar] -> List<Bar>.
  private static string ShortType(Type type)
  {
    string name = type.Name;
    int tick = name.IndexOf('`', StringComparison.Ordinal);
    if (tick < 0 || !type.IsGenericType)
    {
      return name;
    }

    StringBuilder text = new(name[..tick]);
    text.Append('<');
    Type[] arguments = type.GenericTypeArguments;
    for (int i = 0; i < arguments.Length; i++)
    {
      if (i > 0)
      {
        text.Append(", ");
      }

      text.Append(ShortType(arguments[i]));
    }

    return text.Append('>').ToString();
  }

  private static string QualifiedType(Type type) => type.Namespace is { Length: > 0 } space ? $"{space}.{ShortType(type)}" : ShortType(type);

  [GeneratedRegex("^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.CultureInvariant)]
  private static partial Regex PlainId();

  [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
  private static partial Regex Whitespace();
}
