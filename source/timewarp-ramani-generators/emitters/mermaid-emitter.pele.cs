#region Purpose
// Maps a statically read MachineModel to Pele state-diagram statements, so a machine found in source draws
// without its generated code or the run-time StateMachineDefinition.
#endregion
#region Design
// A nested class of MermaidEmitter shared with Ramani.Roslyn, so it reads the machine with the
// emitter's own helpers: ids (IsSafe), labels (Behavior, ShortType, ShortQualified), pseudostate keys and class
// styles. The statements are the ones the Mermaid parser would give Pele for MermaidEmitter's text, in the same
// order (MermaidEmitter.Diagram is the reference). The reader builds statements directly and the generator
// emits C# that constructs them, so both retain the same source labels:
//   1. the top region's `[*] --> initial`;
//   2. each top-level state: a simple state with one description line per compartment line, a composite with a
//      document per region (dividers between), its `[*]`, its history vertex and its substates, and its
//      compartment as a note on the right;
//   3. a machine-wide RefuseOthers note, connection points, choice and junction pseudostates;
//   4. entry-point edges, external and local transitions, history default edges, then branches;
//   5. one classDef and class statement per style class, sorted by name.
// Text goes through PeleLabel instead of the emitter's Mermaid escaping, because Pele reads statement text as
// label markup, not as Mermaid source.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MermaidEmitter
{
  internal static string PeleLabel(string text)
  {
    StringBuilder escapedStringBuilder = new(text.Length);
    foreach (char c in text.Trim())
    {
      escapedStringBuilder.Append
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

    return escapedStringBuilder.ToString().Trim();
  }

  internal abstract class PeleWriter<TStatement>
  {
    private readonly MachineModel MachineModel;
    private readonly HashSet<string> Used = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> StateIds = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> HistoryIds = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> PseudostateIds = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> ConnectionPointIds = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, List<string>> ClassesSortedDictionary = new(StringComparer.Ordinal);
    private readonly HashSet<string> DuplicateSignalNames;

    protected PeleWriter(MachineModel machineModel)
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

    public List<TStatement> Write()
    {
      List<TStatement> doc = [];
      if (MachineModel.InitialState is string initial)
      {
        doc.Add(Relation("[*]", StateId(initial), null));
      }

      foreach (StateModel stateModel in MachineModel.StatesEquatableArray.Where(static stateModel => stateModel.Parent is null))
      {
        WriteState(doc, stateModel);
      }

      if (MachineModel.MachineRefuseOthersActivityModel is not null && MachineModel.InitialState is string top)
      {
        doc.Add(Note(StateId(top), "«machine» others / refuse", "left of"));
      }

      foreach (ConnectionPointModel pointConnectionPointModel in MachineModel.ConnectionPointsEquatableArray)
      {
        string id = ConnectionPointIds[pointConnectionPointModel.Name];
        doc.Add(Declared(id, pointConnectionPointModel.Name));
        doc.Add(Line(id, pointConnectionPointModel.IsEntry ? "«entryPoint»" : "«exitPoint»"));
        AddClass(pointConnectionPointModel.IsEntry ? "entryPoint" : "exitPoint", id);
      }

      foreach (PseudostateModel pseudostateModel in MachineModel.PseudostatesEquatableArray)
      {
        string id = PseudostateIds[PseudostateKey(pseudostateModel.Name, pseudostateModel.IsChoice)];
        if (pseudostateModel.IsChoice)
        {
          doc.Add(Choice(id));
        }
        else
        {
          doc.Add(Declared(id, pseudostateModel.Name));
          doc.Add(Line(id, "«junction»"));
          AddClass("junction", id);
        }
      }

      foreach (ConnectionPointModel pointConnectionPointModel in MachineModel.ConnectionPointsEquatableArray.Where(static connectionPointModel => connectionPointModel.IsEntry))
      {
        doc.Add(Relation(ConnectionPointIds[pointConnectionPointModel.Name], StateId(pointConnectionPointModel.Target!), null));
      }

      foreach (TransitionModel transitionModel in MachineModel.TransitionsEquatableArray.Where(static transitionModel => !transitionModel.IsInternal))
      {
        doc.Add(Relation(StateId(transitionModel.Source), TargetId(transitionModel), TransitionLabel(transitionModel)));
      }

      foreach (StateModel stateModel in MachineModel.StatesEquatableArray)
      {
        if (stateModel.HistoryModel is HistoryModel { Default: string target })
        {
          doc.Add(Relation(HistoryIds[stateModel.Name], StateId(target), null));
        }
      }

      foreach (PseudostateModel pseudostateModel in MachineModel.PseudostatesEquatableArray)
      {
        string id = PseudostateIds[PseudostateKey(pseudostateModel.Name, pseudostateModel.IsChoice)];
        foreach (BranchModel branchModel in pseudostateModel.BranchesEquatableArray)
        {
          string label = branchModel.IsElse ? "[else]" : branchModel.GuardActivityModel is ActivityModel guardActivityModel ? $"[{Behavior(guardActivityModel)}]" : string.Empty;
          doc.Add(Relation(id, StateId(branchModel.Target), label));
        }
      }

      foreach (KeyValuePair<string, List<string>> keyValuePair in ClassesSortedDictionary)
      {
        doc.Add(ClassDefinition(keyValuePair.Key, ClassStyle(keyValuePair.Key)));
        doc.Add(ApplyClass(string.Join(",", keyValuePair.Value), keyValuePair.Key));
      }

      return doc;
    }

    private void WriteState(List<TStatement> doc, StateModel stateModel)
    {
      string id = StateIds[stateModel.Name];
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
        doc.Add(Declared(id, stateModel.Name));
        foreach (string line in compartment)
        {
          doc.Add(Line(id, line));
        }

        return;
      }

      List<TStatement> childrenDoc = [];
      string?[] initials = stateModel.RegionInitials();
      StateModel[] children = [.. MachineModel.StatesEquatableArray.Where(childStateModel => childStateModel.Parent == stateModel.Name)];
      for (int region = 0; region < stateModel.RegionCount; region++)
      {
        if (region > 0)
        {
          childrenDoc.Add(Divider());
        }

        if (initials[region] is string initial)
        {
          childrenDoc.Add(Relation("[*]", StateId(initial), null));
        }

        if (region == 0 && stateModel.HistoryModel is HistoryModel historyModel)
        {
          string historyId = HistoryIds[stateModel.Name];
          childrenDoc.Add(Declared(historyId, historyModel.IsDeep ? "H*" : "H"));
          AddClass("history", historyId);
        }

        foreach (StateModel childStateModel in children.Where(childStateModel => childStateModel.RegionIndex == region))
        {
          WriteState(childrenDoc, childStateModel);
        }
      }

      doc.Add(Line(id, PeleLabel(stateModel.Name), childrenDoc));
      if (compartment.Count > 0)
      {
        doc.Add(Note(id, string.Join("\n", compartment), "right of"));
      }
    }

    private List<string> Compartment(StateModel stateModel)
    {
      List<string> lines = [];
      if (stateModel.SubmachineModel is SubmachineModel submachineModel)
      {
        lines.Add(PeleLabel($"«submachine» {ShortType(submachineModel.TypeName)}"));
      }

      if (stateModel.EntryActivityModel is ActivityModel activityModel)
      {
        lines.Add(PeleLabel($"entry / {Behavior(activityModel)}"));
      }

      if (stateModel.DoActivityModel is DoActivityModel doActivityModel)
      {
        lines.Add(PeleLabel($"do / {Behavior(doActivityModel.ActivityModel)}"));
      }

      if (stateModel.ExitActivityModel is ActivityModel exitActivityModel)
      {
        lines.Add(PeleLabel($"exit / {Behavior(exitActivityModel)}"));
      }

      foreach (TransitionModel transitionModel in MachineModel.TransitionsEquatableArray.Where(transitionModel => transitionModel.IsInternal && transitionModel.Source == stateModel.Name))
      {
        lines.Add(PeleLabel(Label(TriggerText(transitionModel), transitionModel.GuardActivityModel, transitionModel.IsElse, transitionModel.EffectActivityModel)));
      }

      foreach (string deferred in stateModel.DeferredEquatableArray)
      {
        lines.Add(PeleLabel($"{ShortType(deferred)} / defer"));
      }

      foreach (RefusalModel refusalModel in stateModel.RefusalsEquatableArray)
      {
        lines.Add(PeleLabel($"{refusalModel.SimpleName} / refuse"));
      }

      if (stateModel.RefuseOthersActivityModel is not null)
      {
        lines.Add(PeleLabel("others / refuse"));
      }

      foreach (InvariantModel invariantModel in stateModel.InvariantsEquatableArray)
      {
        lines.Add(PeleLabel($"inv {invariantModel.Name} {{{Behavior(invariantModel.ConditionActivityModel)}}}"));
      }

      if (stateModel.SubmachineModel is SubmachineModel referenceSubmachineModel)
      {
        foreach (EntryReferenceModel viaEntryReferenceModel in referenceSubmachineModel.EntriesEquatableArray)
        {
          lines.Add(PeleLabel(viaEntryReferenceModel.GuardActivityModel is ActivityModel guardActivityModel ? $"via entry {viaEntryReferenceModel.Name} [{Behavior(guardActivityModel)}]" : $"via entry {viaEntryReferenceModel.Name}"));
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

    private string TargetId(TransitionModel transitionModel) => transitionModel.TransitionTargetKind switch
    {
      TransitionTargetKind.Choice => PseudostateIds[PseudostateKey(transitionModel.Target, isChoice: true)],
      TransitionTargetKind.Junction => PseudostateIds[PseudostateKey(transitionModel.Target, isChoice: false)],
      TransitionTargetKind.History => HistoryIds[transitionModel.Target],
      TransitionTargetKind.ExitPoint => ConnectionPointIds[transitionModel.Target],
      _ => StateId(transitionModel.Target),
    };

    private string StateId(string name) => StateIds.TryGetValue(name, out string? id) ? id : Fresh(name);

    private TStatement Declared(string id, string name) => Line(id, PeleLabel(name));

    private TStatement Relation(string from, string to, string? label) =>
      Edge(from, to, string.IsNullOrEmpty(label) ? null : PeleLabel(label));

    protected abstract TStatement Line(string id, string text, List<TStatement>? children = null);
    protected abstract TStatement Edge(string from, string to, string? label);
    protected abstract TStatement Note(string id, string text, string position);
    protected abstract TStatement Choice(string id);
    protected abstract TStatement Divider();
    protected abstract TStatement ClassDefinition(string id, string style);
    protected abstract TStatement ApplyClass(string ids, string style);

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
  }
}
