#region Purpose
// Writes one machine's Mermaid stateDiagram-v2 text: the state structure, then every transition,
// branch and connection-point edge, with the UML to Mermaid mapping.
#endregion
#region Design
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
//   machine-wide RefuseOthers                one `note left of <initial state>` with `«machine» others /
//                                            refuse`, after the top-level states; no per-state line
//
// Diagram constructor:
// State names first, so a fresh id never takes a state's own name.
//
// Compartment:
// The internal behavior compartment (14.2.4.4), already escaped.
// A refusal is a state line, like a deferral, so it reads apart from an arrow
// (a transition) and from nothing at all (an ignored pair).
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MermaidEmitter
{
  private sealed class Diagram
  {
    private readonly MachineModel MachineModel;
    private readonly StringBuilder TextStringBuilder = new();
    private readonly HashSet<string> Used = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> StateIds = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> HistoryIds = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> PseudostateIds = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> ConnectionPointIds = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, List<string>> ClassesSortedDictionary = new(StringComparer.Ordinal);
    private readonly HashSet<string> DuplicateSignalNames;
    private int Depth;

    public Diagram(MachineModel machineModel)
    {
      MachineModel = machineModel;
      DuplicateSignalNames = new HashSet<string>
      (
        machineModel.TriggersEquatableArray.GroupBy(static triggerModel => triggerModel.SimpleName, StringComparer.Ordinal).Where(static grouping => grouping.Count() > 1).Select(static grouping => grouping.Key),
        StringComparer.Ordinal
      );

      foreach (StateModel stateModel in machineModel.StatesEquatableArray)
      {
        if (IsSafe(stateModel.Name) && Used.Add(stateModel.Name))
        {
          StateIds[stateModel.Name] = stateModel.Name;
        }
      }

      foreach (StateModel stateModel in machineModel.StatesEquatableArray)
      {
        if (!StateIds.ContainsKey(stateModel.Name))
        {
          StateIds[stateModel.Name] = Fresh(stateModel.Name);
        }
      }

      foreach (StateModel stateModel in machineModel.StatesEquatableArray)
      {
        if (stateModel.HistoryModel is not null)
        {
          HistoryIds[stateModel.Name] = Fresh(stateModel.Name + "_H");
        }
      }

      foreach (PseudostateModel pseudostateModel in machineModel.PseudostatesEquatableArray)
      {
        PseudostateIds[PseudostateKey(pseudostateModel.Name, pseudostateModel.IsChoice)] = Fresh(pseudostateModel.Identifier);
      }

      foreach (ConnectionPointModel pointConnectionPointModel in machineModel.ConnectionPointsEquatableArray)
      {
        ConnectionPointIds[pointConnectionPointModel.Name] = Fresh(pointConnectionPointModel.Name);
      }
    }

    public string Write()
    {
      TextStringBuilder.Append("---\n");
      TextStringBuilder.Append("title: \"").Append(Yaml(MachineModel.MachineName)).Append("\"\n");
      TextStringBuilder.Append("---\n");
      TextStringBuilder.Append("stateDiagram-v2\n");
      Depth = 1;

      if (MachineModel.InitialState is string initial)
      {
        Line($"[*] --> {StateId(initial)}");
      }

      foreach (StateModel stateModel in MachineModel.StatesEquatableArray.Where(static stateModel => stateModel.Parent is null))
      {
        WriteState(stateModel);
      }

      if (MachineModel.MachineRefuseOthersActivityModel is not null && MachineModel.InitialState is string top)
      {
        Line($"note left of {StateId(top)}");
        Depth++;
        Line(Escape("«machine» others / refuse"));
        Depth--;
        Line("end note");
      }

      foreach (ConnectionPointModel pointConnectionPointModel in MachineModel.ConnectionPointsEquatableArray)
      {
        string id = ConnectionPointIds[pointConnectionPointModel.Name];
        Line($"state \"{Quoted(pointConnectionPointModel.Name)}\" as {id}");
        Line($"{id} : {(pointConnectionPointModel.IsEntry ? "«entryPoint»" : "«exitPoint»")}");
        AddClass(pointConnectionPointModel.IsEntry ? "entryPoint" : "exitPoint", id);
      }

      foreach (PseudostateModel pseudostateModel in MachineModel.PseudostatesEquatableArray)
      {
        string id = PseudostateIds[PseudostateKey(pseudostateModel.Name, pseudostateModel.IsChoice)];
        if (pseudostateModel.IsChoice)
        {
          Line($"state {id} <<choice>>");
        }
        else
        {
          Line($"state \"{Quoted(pseudostateModel.Name)}\" as {id}");
          Line($"{id} : «junction»");
          AddClass("junction", id);
        }
      }

      foreach (ConnectionPointModel pointConnectionPointModel in MachineModel.ConnectionPointsEquatableArray.Where(static connectionPointModel => connectionPointModel.IsEntry))
      {
        Line($"{ConnectionPointIds[pointConnectionPointModel.Name]} --> {StateId(pointConnectionPointModel.Target!)}");
      }

      foreach (TransitionModel transitionModel in MachineModel.TransitionsEquatableArray.Where(static transitionModel => !transitionModel.IsInternal))
      {
        Edge(StateId(transitionModel.Source), TargetId(transitionModel), TransitionLabel(transitionModel));
      }

      foreach (StateModel stateModel in MachineModel.StatesEquatableArray)
      {
        if (stateModel.HistoryModel is HistoryModel { Default: string target })
        {
          Line($"{HistoryIds[stateModel.Name]} --> {StateId(target)}");
        }
      }

      foreach (PseudostateModel pseudostateModel in MachineModel.PseudostatesEquatableArray)
      {
        string id = PseudostateIds[PseudostateKey(pseudostateModel.Name, pseudostateModel.IsChoice)];
        foreach (BranchModel branchModel in pseudostateModel.BranchesEquatableArray)
        {
          Edge(id, StateId(branchModel.Target), branchModel.IsElse ? "[else]" : branchModel.GuardActivityModel is ActivityModel guardActivityModel ? $"[{Behavior(guardActivityModel)}]" : string.Empty);
        }
      }

      foreach (KeyValuePair<string, List<string>> keyValuePair in ClassesSortedDictionary)
      {
        Line($"classDef {keyValuePair.Key} {ClassStyle(keyValuePair.Key)}");
        Line($"class {string.Join(",", keyValuePair.Value)} {keyValuePair.Key}");
      }

      return TextStringBuilder.ToString();
    }

    private void WriteState(StateModel stateModel)
    {
      string id = StateIds[stateModel.Name];
      string label = $"state \"{Quoted(stateModel.Name)}\" as {id}";
      List<string> compartment = Compartment(stateModel);
      if (stateModel.IsFinal)
      {
        AddClass("final", id);
      }

      if (stateModel.IsSubmachineState)
      {
        AddClass("submachine", id);
      }

      if (stateModel.RegionCount == 0)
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
      string?[] initials = stateModel.RegionInitials();
      StateModel[] children = MachineModel.StatesEquatableArray.Where(childStateModel => childStateModel.Parent == stateModel.Name).ToArray();
      for (int region = 0; region < stateModel.RegionCount; region++)
      {
        if (region > 0)
        {
          Line("--");
        }

        if (stateModel.RegionsEquatableArray.Length > 0)
        {
          Line($"%% region {Comment(stateModel.RegionName(region))}");
        }

        if (initials[region] is string initial)
        {
          Line($"[*] --> {StateId(initial)}");
        }

        if (region == 0 && stateModel.HistoryModel is HistoryModel historyModel)
        {
          string historyId = HistoryIds[stateModel.Name];
          Line($"state \"{(historyModel.IsDeep ? "H*" : "H")}\" as {historyId}");
          AddClass("history", historyId);
        }

        foreach (StateModel childStateModel in children.Where(childStateModel => childStateModel.RegionIndex == region))
        {
          WriteState(childStateModel);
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

    private List<string> Compartment(StateModel stateModel)
    {
      List<string> lines = [];
      if (stateModel.SubmachineModel is SubmachineModel submachineModel)
      {
        lines.Add(Escape($"«submachine» {ShortType(submachineModel.TypeName)}"));
      }

      if (stateModel.EntryActivityModel is ActivityModel activityModel)
      {
        lines.Add(Escape($"entry / {Behavior(activityModel)}"));
      }

      if (stateModel.DoActivityModel is DoActivityModel doActivityModel)
      {
        lines.Add(Escape($"do / {Behavior(doActivityModel.ActivityModel)}"));
      }

      if (stateModel.ExitActivityModel is ActivityModel exitActivityModel)
      {
        lines.Add(Escape($"exit / {Behavior(exitActivityModel)}"));
      }

      foreach (TransitionModel transitionModel in MachineModel.TransitionsEquatableArray.Where(transitionModel => transitionModel.IsInternal && transitionModel.Source == stateModel.Name))
      {
        lines.Add(Escape(Label(TriggerText(transitionModel), transitionModel.GuardActivityModel, transitionModel.IsElse, transitionModel.EffectActivityModel)));
      }

      foreach (string deferred in stateModel.DeferredEquatableArray)
      {
        lines.Add(Escape($"{ShortType(deferred)} / defer"));
      }

      foreach (RefusalModel refusalModel in stateModel.RefusalsEquatableArray)
      {
        lines.Add(Escape($"{refusalModel.SimpleName} / refuse"));
      }

      if (stateModel.RefuseOthersActivityModel is not null)
      {
        lines.Add(Escape("others / refuse"));
      }

      foreach (InvariantModel invariantModel in stateModel.InvariantsEquatableArray)
      {
        lines.Add(Escape($"inv {invariantModel.Name} {{{Behavior(invariantModel.ConditionActivityModel)}}}"));
      }

      if (stateModel.SubmachineModel is SubmachineModel referenceSubmachineModel)
      {
        foreach (EntryReferenceModel viaEntryReferenceModel in referenceSubmachineModel.EntriesEquatableArray)
        {
          lines.Add(Escape(viaEntryReferenceModel.GuardActivityModel is ActivityModel guardActivityModel ? $"via entry {viaEntryReferenceModel.Name} [{Behavior(guardActivityModel)}]" : $"via entry {viaEntryReferenceModel.Name}"));
        }
      }

      return lines;
    }

    private string TransitionLabel(TransitionModel transitionModel)
    {
      string trigger = transitionModel.IsViaExit ? $"via exit {transitionModel.ViaExitPoint}" : TriggerText(transitionModel);
      string label = Label(trigger, transitionModel.GuardActivityModel, transitionModel.IsElse, transitionModel.EffectActivityModel);
      return transitionModel.IsLocal ? ("«local» " + label).TrimEnd() : label;
    }

    private string TriggerText(TransitionModel transitionModel)
    {
      if (transitionModel.IsCompletion || transitionModel.IsViaExit || transitionModel.TriggerId < 0 || transitionModel.TriggerId >= MachineModel.TriggersEquatableArray.Length)
      {
        return string.Empty;
      }

      TriggerModel triggerModel = MachineModel.TriggersEquatableArray[transitionModel.TriggerId];
      string name = DuplicateSignalNames.Contains(triggerModel.SimpleName) ? ShortQualified(triggerModel.SignalTypeName) : triggerModel.SimpleName;
      return transitionModel.FaultType is string fault ? $"{name}({ShortType(fault)})" : name;
    }

    private static string Label(string trigger, ActivityModel? guardActivityModel, bool isElse, ActivityModel? effectActivityModel)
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
      else if (guardActivityModel is not null)
      {
        parts.Add($"[{Behavior(guardActivityModel)}]");
      }

      if (effectActivityModel is not null)
      {
        parts.Add($"/ {Behavior(effectActivityModel)}");
      }

      return string.Join(" ", parts);
    }

    private void Edge(string from, string to, string label) =>
      Line(label.Length == 0 ? $"{from} --> {to}" : $"{from} --> {to} : {Escape(label)}");

    private string TargetId(TransitionModel transitionModel) => transitionModel.TransitionTargetKind switch
    {
      TransitionTargetKind.Choice => PseudostateIds[PseudostateKey(transitionModel.Target, isChoice: true)],
      TransitionTargetKind.Junction => PseudostateIds[PseudostateKey(transitionModel.Target, isChoice: false)],
      TransitionTargetKind.History => HistoryIds[transitionModel.Target],
      TransitionTargetKind.ExitPoint => ConnectionPointIds[transitionModel.Target],
      _ => StateId(transitionModel.Target),
    };

    private string StateId(string name) => StateIds.TryGetValue(name, out string? id) ? id : Fresh(name);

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
        candidate = $"{root}_{suffix}";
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

    private void Line(string line) => TextStringBuilder.Append(' ', Depth * 2).Append(line).Append('\n');
  }
}
