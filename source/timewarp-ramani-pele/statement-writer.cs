#region Purpose
// Maps a built Ramani machine (UML 2.5.1 object model) to Pele state-diagram statements: 063-001's UML ->
// Mermaid mapping, written as the statements the Mermaid parser would give Pele for that text.
#endregion
#region Design
// Same mapping and order as the generator's MermaidEmitter, so the drawing reads like the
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
// Task 012: a machine-wide RefuseOthers is one `note left of` the top region's initial state, with the line
// `«machine» others / refuse`, after the top-level states (the generator's mapping); no per-state line.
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
// Statement shapes and ids are in statement-writer.ids.cs Design; label text in statement-writer.text.cs.
// Identity: vertices are compared by reference (the model's own rule: Region.Outgoing uses ReferenceEquals).
//
// StatementWriter constructor:
// State names first, so a fresh id never takes a state's own name.
//
// Collect:
// Post-order: the generator adds a composite after its substates, so its transitions follow theirs.
//
// FindDuplicateSignalNames:
// A trigger keeps its namespace only when two signal types share a simple name.
//
// Ordered:
// External and local transitions out of states (and out of a submachine state's exit references), in the
// generator's order: by source state, a composite after its substates (post-order), and each state's own
// transitions in declaration order (the index breaks ties).
#endregion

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

  private readonly TimeWarp.Ramani.StateMachineDefinition StateMachineDefinition;
  private readonly StateDb StateDb;
  private readonly RamaniDiagramOptions RamaniDiagramOptions;
  private readonly List<UmlState> States = [];
  private readonly Dictionary<UmlState, int> Order = new(ReferenceEqualityComparer.Instance);
  private readonly List<Pseudostate> Branching = [];
  private readonly List<Transition> Transitions = [];
  private readonly Dictionary<object, string> Ids = new(ReferenceEqualityComparer.Instance);
  private readonly Dictionary<UmlState, string> HistoryIds = new(ReferenceEqualityComparer.Instance);
  private readonly HashSet<string> Used = new(StringComparer.Ordinal);
  private readonly SortedDictionary<string, List<string>> ClassesSortedDictionary = new(StringComparer.Ordinal);
  private readonly HashSet<string> DuplicateSignalNames = new(StringComparer.Ordinal);

  public StatementWriter(TimeWarp.Ramani.StateMachineDefinition stateMachineDefinition, StateDb stateDb, RamaniDiagramOptions ramaniDiagramOptions)
  {
    StateMachineDefinition = stateMachineDefinition;
    StateDb = stateDb;
    RamaniDiagramOptions = ramaniDiagramOptions;
    foreach (Region region in stateMachineDefinition.Regions)
    {
      Collect(region);
    }

    FindDuplicateSignalNames();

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

    foreach (Pseudostate pointPseudostate in stateMachineDefinition.ConnectionPoints)
    {
      Ids[pointPseudostate] = Fresh(pointPseudostate.Name ?? "point");
    }
  }

  public List<Stmt> Write()
  {
    List<Stmt> doc = [];
    if (RamaniDiagramOptions.Direction is string direction)
    {
      doc.Add(new DirectionStmt(direction));
    }

    Region topRegion = StateMachineDefinition.Regions[0];
    if (InitialTarget(topRegion) is Vertex initialVertex)
    {
      doc.Add(Relation("[*]", IdOf(initialVertex), null));
    }

    foreach (Region region in StateMachineDefinition.Regions)
    {
      foreach (Vertex vertex in region.Subvertices)
      {
        if (vertex is UmlState state)
        {
          WriteState(doc, state);
        }
      }
    }

    if (StateMachineDefinition.RefuseOthersDelegate is not null && InitialTarget(topRegion) is Vertex machineNoteTargetVertex)
    {
      doc.Add(new StateStmt(IdOf(machineNoteTargetVertex)) { StateNote = new StateNote(Text("«machine» others / refuse"), "left of") });
    }

    foreach (Pseudostate pointPseudostate in StateMachineDefinition.ConnectionPoints)
    {
      string id = Ids[pointPseudostate];
      bool entry = pointPseudostate.PseudostateKind == PseudostateKind.EntryPoint;
      doc.Add(Declared(id, pointPseudostate.Name ?? string.Empty));
      doc.Add(Line(id, entry ? "«entryPoint»" : "«exitPoint»"));
      AddClass(entry ? "entryPoint" : "exitPoint", id);
    }

    foreach (Pseudostate pseudostate in Branching)
    {
      string id = Ids[pseudostate];
      if (pseudostate.PseudostateKind == PseudostateKind.Choice)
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

    foreach (Pseudostate pointPseudostate in StateMachineDefinition.ConnectionPoints)
    {
      if (pointPseudostate.PseudostateKind != PseudostateKind.EntryPoint)
      {
        continue;
      }

      foreach (Transition transition in Transitions)
      {
        if (ReferenceEquals(transition.SourceVertex, pointPseudostate))
        {
          doc.Add(Relation(Ids[pointPseudostate], IdOf(transition.TargetVertex), null));
        }
      }
    }

    foreach (Transition transition in Ordered())
    {
      doc.Add(Relation(SourceId(transition), IdOf(transition.TargetVertex), TransitionLabel(transition)));
    }

    foreach (UmlState state in States)
    {
      if (HistoryOf(state) is Pseudostate historyPseudostate)
      {
        foreach (Transition transition in historyPseudostate.ContainerRegion!.Outgoing(historyPseudostate))
        {
          doc.Add(Relation(HistoryIds[state], IdOf(transition.TargetVertex), null));
        }
      }
    }

    foreach (Pseudostate pseudostate in Branching)
    {
      foreach (Transition branchTransition in pseudostate.ContainerRegion!.Outgoing(pseudostate))
      {
        string label = branchTransition.GuardConstraint is { IsElse: true } ? "[else]" : branchTransition.GuardConstraint is { } guardConstraint ? $"[{Describe(guardConstraint.SpecificationDelegate)}]" : string.Empty;
        doc.Add(Relation(Ids[pseudostate], IdOf(branchTransition.TargetVertex), Text(label)));
      }
    }

    foreach (KeyValuePair<string, List<string>> keyValuePair in ClassesSortedDictionary)
    {
      doc.Add(new ClassDefStmt(keyValuePair.Key, ClassStyle(keyValuePair.Key)));
      doc.Add(new ApplyClassStmt(string.Join(",", keyValuePair.Value), keyValuePair.Key));
    }

    return doc;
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
          foreach (Region ownedRegion in state.Regions)
          {
            Collect(ownedRegion);
          }

          Order[state] = Order.Count;
          break;
        case Pseudostate { PseudostateKind: PseudostateKind.Choice or PseudostateKind.Junction } pseudostate:
          Branching.Add(pseudostate);
          break;
      }
    }
  }

  private void FindDuplicateSignalNames()
  {
    Dictionary<string, Type> seen = new(StringComparer.Ordinal);
    void See(Type type)
    {
      string name = ShortType(type);
      if (seen.TryGetValue(name, out Type? otherType))
      {
        if (otherType != type)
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

    StateStmt compositeStateStmt = Declared(id, state.Name!);
    compositeStateStmt.Doc = [];
    for (int index = 0; index < state.Regions.Count; index++)
    {
      Region region = state.Regions[index];
      if (index > 0)
      {
        compositeStateStmt.Doc.Add(new StateStmt(StateDb.GetDividerId()) { Type = "divider" });
      }

      if (InitialTarget(region) is Vertex initialVertex)
      {
        compositeStateStmt.Doc.Add(Relation("[*]", IdOf(initialVertex), null));
      }

      if (index == 0 && region.HistoryPseudostate is Pseudostate historyPseudostate)
      {
        string historyId = HistoryIds[state];
        compositeStateStmt.Doc.Add(Declared(historyId, historyPseudostate.PseudostateKind == PseudostateKind.DeepHistory ? "H*" : "H"));
        AddClass("history", historyId);
      }

      foreach (Vertex vertex in region.Subvertices)
      {
        if (vertex is UmlState childState)
        {
          WriteState(compositeStateStmt.Doc, childState);
        }
      }
    }

    doc.Add(compositeStateStmt);
    if (compartment.Count > 0)
    {
      doc.Add(new StateStmt(id) { StateNote = new StateNote(string.Join("\n", compartment), "right of") });
    }
  }

  private List<Transition> Ordered()
  {
    List<(int Order, int Index, Transition Transition)> found = [];
    for (int index = 0; index < Transitions.Count; index++)
    {
      Transition transition = Transitions[index];
      if (transition.TransitionKind == TransitionKind.Internal || SourceState(transition) is not UmlState sourceState)
      {
        continue;
      }

      found.Add((Order[sourceState], index, transition));
    }

    found.Sort(static (a, b) => a.Order != b.Order ? a.Order.CompareTo(b.Order) : a.Index.CompareTo(b.Index));
    List<Transition> ordered = new(found.Count);
    foreach ((_, _, Transition transition) in found)
    {
      ordered.Add(transition);
    }

    return ordered;
  }

  private static UmlState? SourceState(Transition transition) => transition.SourceVertex switch
  {
    UmlState state => state,
    ConnectionPointReference connectionPointReference => connectionPointReference.OwnerState,
    _ => null,
  };

  private string SourceId(Transition transition) => Ids[SourceState(transition)!];

  private static Pseudostate? HistoryOf(UmlState state) => state.Regions.Count > 0 ? state.Regions[0].HistoryPseudostate : null;

  private static Vertex? InitialTarget(Region region)
  {
    foreach (Transition transition in region.Outgoing(region.InitialPseudostate))
    {
      return transition.TargetVertex;
    }

    return null;
  }
}
