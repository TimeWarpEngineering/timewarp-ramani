#region Purpose
// Validates a MachineModel: SM004 no initial, SM002 duplicate transition, SM003 provably
// overlapping guards, SM006 choice or junction without Else, SM008 history without default, SM001
// unreachable state, SM010 dead-end non-final state, SM016 completion transition that never fires,
// SM011 transition into another orthogonal region, SM026 feature not combined with orthogonal regions.
#endregion
#region Design
// Runs on the exact model the emitter will emit (parent draft: "Validation runs on the exact model
// to be emitted"), after the interpreter's SM005/SM012/SM013/SM023 checks. A pure function of the
// model, so it is cached with it. Severity choices and rejected options are in ramani-diagnostics.cs.
//
// SM002 key: (source, trigger, guard), where the guard is "unguarded", "else", or the
// guard's method name or lambda text. Two lambdas that differ only in parameter names are not
// caught; the run-time overlap check is the backstop.
// SM003: within one (source, trigger) group, an unguarded transition (or a literal `true`
// guard) beside any other transition. Reported once per group, at the second transition. The same
// rule holds for the branches of a choice or junction: a literal-`true` branch beside any other
// non-else branch provably overlaps it, and the emitted Select throws when both hold (for a choice,
// after the exit and the incoming effect have run). Reported once per pseudostate, at the second
// non-else branch. Else does not overlap: it is taken only when no other guard holds (review
// 060-004 M1).
// SM006: a choice or junction with no Else and no literal-`true` branch. A pseudostate
// already reported as SM003 is not also SM006: it has a literal-`true` branch, so it is exhaustive.
// SM001 reachability: breadth-first from the initial pseudostate's target over every transition,
// guarded or not (a guard can hold), and through a choice or junction to all its branch targets.
// With no initial state (SM004) there is no root, so SM001 is skipped rather than flagging every
// state.
// SM010: a FinalState has no outgoing transitions by definition (14.5.2.5 no_outgoing_transitions),
// so only non-final states are checked. An internal transition is an outgoing transition, so a
// state with only internal transitions is not a dead end.
//
// Hierarchy:
// - SM004 also for a composite state's region with no initial pseudostate (reported at the state).
// - SM001: a reached state also reaches its ancestors (they are active with it), and a reached
//   composite reaches its initial substate (default entry) and, when its history is a target, the
//   history default. Transitions of a reached composite are followed as its own (they are enabled
//   whenever a substate is active). A history entry restores only states that were active before,
//   so it adds nothing else to the reached set. A state inside a composite whose region has no
//   initial (SM004) is not reported: like the top region without one, there is no root to reach
//   it from, and SM004 is the root cause.
// - SM008: a history pseudostate with no default (Warning, see ramani-diagnostics.cs).
// - SM010: a non-final, non-composite state is a dead end only when neither it nor any ancestor has
//   an outgoing transition. A composite is not checked: its active substate handles signals first.
//
// Phase 4:
// - The completion transitions of one state form one group (TriggerId -1, shown as "completion")
//   for SM002 and SM003, like the rows of one signal: one unguarded completion transition beside
//   another overlaps it. Violation transitions group under the InvariantViolated trigger.
// - SM016: a completion transition from a composite state with no FinalState directly in its region
//   (14.2.3.6: entering a FinalState completes its region). A simple state always completes (on entry,
//   or when its doActivity completes), so it is not checked.
// - SM014 needs signal-type conversions, so the interpreter reports it.
//
// Phase 4: fault transitions of one state on one exception type form one group for SM002
// and SM003. Rows on different exception types do not overlap: the most specific matching type is
// tried first (StateBuilder Design), so `.OnFault<OracleMaxTurnsException>()` beside an unguarded
// `.OnFault()` is legal. A simple state with a doActivity completes when the activity completes.
//
// Phase 5: the `.ViaExit` bindings of one submachine state on one exit point form one group
// for SM002 and SM003 (their TriggerIds differ per exit point). SM001 also starts from every entry
// point's target: a containing submachine state enters the machine there (14.2.3.7 entryPoint). A
// transition to an exit point reaches no state of this machine. The cross-machine rules (SM017, SM018,
// SM021) need the submachine's model and run in RamaniGenerator.Resolve.
//
// Phase 5, regions:
// - SM004, SM001 and SM016 apply per region: a region with no initial is SM004 (at the `.Region(...)`
//   call); a reached composite reaches the initial of every region (default entry enters them all,
//   14.2.3.4.5); a completion transition from a composite with any region that has no FinalState never
//   fires (14.2.3.8.3: the composite completes when all its regions are final).
// - SM011: a transition with a state or history target whose source and target chains, read top down,
//   share a state S and then continue in two different regions of S. Internal transitions have no
//   other target; a local transition's target is inside its source, so it never crosses.
// - SM026: in a machine with an orthogonal state, the features the orthogonal emitter does not generate
//   (history, choice and junction, doActivity and fault rows, submachine states, entry and exit points),
//   one diagnostic per feature at its first use. Use as a submachine is checked in Resolve.
//
// ValidateRegions:
// SM011 and SM026 (see Design).
//
// ChainOf:
// The state and its ancestors, outermost first.
//
// GuardKey:
// A fault row's exception type is part of its key, so rows on two types are not duplicates.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static class MachineValidator
{
  public static ImmutableArray<DiagnosticInfo> Validate(MachineModel machineModel)
  {
    ImmutableArray<DiagnosticInfo>.Builder diagnosticsBuilder = ImmutableArray.CreateBuilder<DiagnosticInfo>();

    if (machineModel.InitialState is null)
    {
      diagnosticsBuilder.Add(DiagnosticInfo.Create(RamaniDiagnostics.NoInitialStateDiagnosticDescriptor, machineModel.LocationInfo, machineModel.MachineName, "the region"));
    }

    Dictionary<string, StateModel> byName = machineModel.StatesEquatableArray.ToDictionary(static stateModel => stateModel.Name, StringComparer.Ordinal);
    foreach (StateModel stateModel in machineModel.StatesEquatableArray)
    {
      if (stateModel.RegionsEquatableArray.Length > 0)
      {
        foreach (RegionModel regionModel in stateModel.RegionsEquatableArray.Where(static regionModel => regionModel.Initial is null))
        {
          diagnosticsBuilder.Add(DiagnosticInfo.Create(RamaniDiagnostics.NoInitialStateDiagnosticDescriptor, regionModel.LocationInfo, machineModel.MachineName, $"region '{regionModel.Name}' of state '{stateModel.Name}'"));
        }
      }
      else if (stateModel.IsComposite && stateModel.InitialSubstate is null)
      {
        diagnosticsBuilder.Add(DiagnosticInfo.Create(RamaniDiagnostics.NoInitialStateDiagnosticDescriptor, stateModel.LocationInfo, machineModel.MachineName, $"the region of composite state '{stateModel.Name}'"));
      }

      if (stateModel.HistoryModel is { Default: null } historyModel && stateModel.InitialSubstate is string initialSubstate)
      {
        diagnosticsBuilder.Add
        (
          DiagnosticInfo.Create
          (
            RamaniDiagnostics.HistoryWithoutDefaultDiagnosticDescriptor,
            historyModel.LocationInfo,
            machineModel.MachineName,
            historyModel.IsDeep ? "deep" : "shallow",
            stateModel.Name,
            initialSubstate
          )
        );
      }
    }

    foreach (StateModel stateModel in machineModel.StatesEquatableArray.Where(static stateModel => stateModel.IsComposite))
    {
      if (machineModel.TransitionsEquatableArray.FirstOrDefault(transitionModel => transitionModel.IsCompletion && transitionModel.Source == stateModel.Name) is TransitionModel completionTransitionModel
        && Enumerable.Range(0, stateModel.RegionCount).Any(index => !machineModel.StatesEquatableArray.Any(substateStateModel => substateStateModel.IsFinal && substateStateModel.Parent == stateModel.Name && substateStateModel.RegionIndex == index)))
      {
        diagnosticsBuilder.Add(DiagnosticInfo.Create(RamaniDiagnostics.CompletionNeverFiresDiagnosticDescriptor, completionTransitionModel.LocationInfo, machineModel.MachineName, stateModel.Name));
      }
    }

    TriggerModel[] triggers = machineModel.TriggersEquatableArray.ToArray();
    ValidateGroups(machineModel, triggers, diagnosticsBuilder);
    ValidatePseudostates(machineModel, diagnosticsBuilder);
    ValidateRegions(machineModel, byName, triggers, diagnosticsBuilder);

    if (machineModel.InitialState is string initial)
    {
      HashSet<string> reached = new(StringComparer.Ordinal);
      Queue<string> frontier = new();
      Reach(initial);
      foreach (ConnectionPointModel pointConnectionPointModel in machineModel.ConnectionPointsEquatableArray)
      {
        if (pointConnectionPointModel.Target is string entered && byName.ContainsKey(entered))
        {
          Reach(entered);
        }
      }

      while (frontier.Count > 0)
      {
        string source = frontier.Dequeue();
        foreach (TransitionModel transitionModel in machineModel.TransitionsEquatableArray)
        {
          if (transitionModel.Source != source)
          {
            continue;
          }

          foreach (string target in TargetsOf(machineModel, byName, transitionModel))
          {
            Reach(target);
          }
        }
      }

      void Reach(string name)
      {
        if (!reached.Add(name))
        {
          return;
        }

        frontier.Enqueue(name);
        if (!byName.TryGetValue(name, out StateModel? stateModel))
        {
          return;
        }

        if (stateModel.Parent is string parent)
        {
          Reach(parent);
        }

        foreach (string? regionInitial in stateModel.RegionInitials())
        {
          if (regionInitial is string initialSubstate)
          {
            Reach(initialSubstate);
          }
        }
      }

      foreach (StateModel stateModel in machineModel.StatesEquatableArray)
      {
        if (!reached.Contains(stateModel.Name) && !IsUnderRegionWithoutInitial(byName, stateModel))
        {
          diagnosticsBuilder.Add(DiagnosticInfo.Create(RamaniDiagnostics.UnreachableStateDiagnosticDescriptor, stateModel.LocationInfo, machineModel.MachineName, stateModel.Name));
        }
      }
    }

    foreach (StateModel stateModel in machineModel.StatesEquatableArray)
    {
      if (stateModel.IsFinal || stateModel.IsComposite)
      {
        continue;
      }

      bool hasOutgoing = false;
      for (StateModel? levelStateModel = stateModel; levelStateModel is not null && !hasOutgoing; levelStateModel = levelStateModel.Parent is string parent ? byName[parent] : null)
      {
        hasOutgoing = machineModel.TransitionsEquatableArray.Any(transitionModel => transitionModel.Source == levelStateModel.Name);
      }

      if (!hasOutgoing)
      {
        diagnosticsBuilder.Add(DiagnosticInfo.Create(RamaniDiagnostics.DeadEndStateDiagnosticDescriptor, stateModel.LocationInfo, machineModel.MachineName, stateModel.Name));
      }
    }

    return diagnosticsBuilder.ToImmutable();
  }

  private static void ValidateGroups(MachineModel machineModel, TriggerModel[] triggers, ImmutableArray<DiagnosticInfo>.Builder diagnosticsBuilder)
  {
    Dictionary<(string Source, int TriggerId, string Guard), TransitionModel> firstByKey = [];
    Dictionary<(string Source, int TriggerId, string Fault), List<TransitionModel>> groups = [];
    foreach (TransitionModel transitionModel in machineModel.TransitionsEquatableArray)
    {
      string signal = SignalName(triggers, transitionModel);
      string guard = GuardKey(transitionModel);
      if (firstByKey.TryGetValue((transitionModel.Source, transitionModel.TriggerId, guard), out TransitionModel? firstTransitionModel))
      {
        string shown = transitionModel.FaultType is string fault ? guard.Substring(fault.Length + 1) : guard;
        string signalWithGuard = shown.Length == 0 ? signal : $"{signal} with the same guard ({shown})";
        diagnosticsBuilder.Add
        (
          DiagnosticInfo.Create
          (
            RamaniDiagnostics.DuplicateTransitionDiagnosticDescriptor,
            transitionModel.LocationInfo,
            machineModel.MachineName,
            transitionModel.Source,
            signalWithGuard,
            TargetDisplay(firstTransitionModel),
            TargetDisplay(transitionModel)
          )
        );
        continue;
      }

      firstByKey.Add((transitionModel.Source, transitionModel.TriggerId, guard), transitionModel);
      if (!groups.TryGetValue((transitionModel.Source, transitionModel.TriggerId, transitionModel.FaultType ?? string.Empty), out List<TransitionModel>? group))
      {
        group = [];
        groups.Add((transitionModel.Source, transitionModel.TriggerId, transitionModel.FaultType ?? string.Empty), group);
      }

      group.Add(transitionModel);
    }

    foreach (List<TransitionModel> group in groups.Values)
    {
      if (group.Count < 2 || group.FirstOrDefault(static transitionModel => transitionModel.IsUnguarded) is not TransitionModel unguardedTransitionModel)
      {
        continue;
      }

      string signal = SignalName(triggers, unguardedTransitionModel);
      diagnosticsBuilder.Add
      (
        DiagnosticInfo.Create
        (
          RamaniDiagnostics.NondeterministicTransitionDiagnosticDescriptor,
          group[1].LocationInfo,
          machineModel.MachineName,
          $"state '{unguardedTransitionModel.Source}'",
          $"has an unguarded transition on {signal} beside {group.Count - 1} other transition(s) on {signal}, so they overlap",
          "Give each one a mutually exclusive .When(...) guard, and mark the fallback .Else()"
        )
      );
    }
  }

  private static void ValidatePseudostates(MachineModel machineModel, ImmutableArray<DiagnosticInfo>.Builder diagnosticsBuilder)
  {
    foreach (PseudostateModel pseudostateModel in machineModel.PseudostatesEquatableArray)
    {
      BranchModel[] guarded = pseudostateModel.BranchesEquatableArray.Where(static branchModel => !branchModel.IsElse).ToArray();
      if (guarded.Length > 1 && guarded.FirstOrDefault(static branchModel => branchModel.GuardActivityModel is { IsConstantTrue: true }) is BranchModel alwaysBranchModel)
      {
        diagnosticsBuilder.Add
        (
          DiagnosticInfo.Create
          (
            RamaniDiagnostics.NondeterministicTransitionDiagnosticDescriptor,
            guarded[1].LocationInfo,
            machineModel.MachineName,
            $"{pseudostateModel.KindName.ToLowerInvariant()} '{pseudostateModel.Name}'",
            $"has a branch to '{alwaysBranchModel.Target}' whose guard is always true beside {guarded.Length - 1} other guarded branch(es), so they overlap",
            "Make the always-true branch .Else(state), or give each branch a mutually exclusive guard"
          )
        );
        continue;
      }

      if (pseudostateModel.BranchesEquatableArray.Any(static branchModel => branchModel.IsElse || branchModel.GuardActivityModel is { IsConstantTrue: true }))
      {
        continue;
      }

      string consequence = pseudostateModel.IsChoice
        ? "when no guard holds after the exit and effect have run, the choice is ill formed and the step throws"
        : "when no guard holds, the compound transition is not enabled and the signal is discarded";
      diagnosticsBuilder.Add
      (
        DiagnosticInfo.Create
        (
          RamaniDiagnostics.NonExhaustiveBranchDiagnosticDescriptor,
          pseudostateModel.LocationInfo,
          machineModel.MachineName,
          pseudostateModel.KindName.ToLowerInvariant(),
          pseudostateModel.Name,
          consequence
        )
      );
    }
  }

  private static bool IsUnderRegionWithoutInitial(Dictionary<string, StateModel> byName, StateModel stateModel)
  {
    for (StateModel levelStateModel = stateModel; levelStateModel.Parent is string parent; levelStateModel = byName[parent])
    {
      string?[] initials = byName[parent].RegionInitials();
      if (levelStateModel.RegionIndex >= initials.Length || initials[levelStateModel.RegionIndex] is null)
      {
        return true;
      }
    }

    return false;
  }

  private static void ValidateRegions(MachineModel machineModel, Dictionary<string, StateModel> byName, TriggerModel[] triggers, ImmutableArray<DiagnosticInfo>.Builder diagnosticsBuilder)
  {
    foreach (TransitionModel transitionModel in machineModel.TransitionsEquatableArray)
    {
      if (transitionModel.IsInternal || transitionModel.TransitionTargetKind is not (TransitionTargetKind.State or TransitionTargetKind.History)
        || !byName.ContainsKey(transitionModel.Source) || !byName.ContainsKey(transitionModel.Target))
      {
        continue;
      }

      List<StateModel> source = ChainOf(byName, transitionModel.Source);
      List<StateModel> target = ChainOf(byName, transitionModel.Target);
      int depth = 0;
      while (depth < source.Count && depth < target.Count && source[depth].Name == target[depth].Name)
      {
        depth++;
      }

      if (depth == 0 || depth == source.Count || depth == target.Count || source[depth].RegionIndex == target[depth].RegionIndex)
      {
        continue;
      }

      StateModel pathOrthogonalStateModel = source[depth - 1];
      diagnosticsBuilder.Add
      (
        DiagnosticInfo.Create
        (
          RamaniDiagnostics.CrossRegionTransitionDiagnosticDescriptor,
          transitionModel.LocationInfo,
          machineModel.MachineName,
          transitionModel.Source,
          SignalName(triggers, transitionModel),
          transitionModel.Target,
          pathOrthogonalStateModel.RegionName(target[depth].RegionIndex),
          pathOrthogonalStateModel.Name,
          pathOrthogonalStateModel.RegionName(source[depth].RegionIndex)
        )
      );
    }

    if (!machineModel.HasOrthogonalStates)
    {
      return;
    }

    StateModel orthogonalStateModel = machineModel.StatesEquatableArray.First(static stateModel => stateModel.IsOrthogonal);
    string beside = $"the machine has orthogonal state '{orthogonalStateModel.Name}'";
    if (machineModel.StatesEquatableArray.FirstOrDefault(static stateModel => stateModel.HistoryModel is not null) is StateModel historyStateModel)
    {
      Scope(historyStateModel.HistoryModel!.LocationInfo, $"{beside} and a history pseudostate in '{historyStateModel.Name}'; history is not supported beside orthogonal regions yet");
    }

    if (machineModel.PseudostatesEquatableArray.Length > 0)
    {
      PseudostateModel pseudostateModel = machineModel.PseudostatesEquatableArray[0];
      Scope(pseudostateModel.LocationInfo, $"{beside} and {pseudostateModel.KindName.ToLowerInvariant()} '{pseudostateModel.Name}'; choice and junction are not supported beside orthogonal regions yet");
    }

    if (machineModel.StatesEquatableArray.FirstOrDefault(static stateModel => stateModel.DoActivityModel is not null) is StateModel activityStateModel)
    {
      Scope(activityStateModel.LocationInfo, $"{beside} and a doActivity in '{activityStateModel.Name}'; a doActivity is not supported beside orthogonal regions yet");
    }
    else if (machineModel.TransitionsEquatableArray.FirstOrDefault(static transitionModel => transitionModel.IsFault) is TransitionModel faultTransitionModel)
    {
      Scope(faultTransitionModel.LocationInfo, $"{beside} and a fault transition from '{faultTransitionModel.Source}'; fault transitions are not supported beside orthogonal regions yet");
    }

    if (machineModel.StatesEquatableArray.FirstOrDefault(static stateModel => stateModel.IsSubmachineState) is StateModel submachineStateModel)
    {
      Scope(submachineStateModel.LocationInfo, $"{beside} and submachine state '{submachineStateModel.Name}'; submachine states are not supported beside orthogonal regions yet");
    }

    if (machineModel.ConnectionPointsEquatableArray.Length > 0)
    {
      Scope(machineModel.ConnectionPointsEquatableArray[0].LocationInfo, $"{beside} and entry or exit points; a machine with orthogonal regions cannot be a submachine yet");
    }

    void Scope(LocationInfo locationInfo, string message) =>
      diagnosticsBuilder.Add(DiagnosticInfo.Create(RamaniDiagnostics.OrthogonalScopeDiagnosticDescriptor, locationInfo, machineModel.MachineName, message));
  }

  private static List<StateModel> ChainOf(Dictionary<string, StateModel> byName, string state)
  {
    List<StateModel> chain = [];
    HashSet<string> seen = new(StringComparer.Ordinal);
    for (string? level = state; level is not null && seen.Add(level) && byName.TryGetValue(level, out StateModel? stateModel); level = stateModel.Parent)
    {
      chain.Add(stateModel);
    }

    chain.Reverse();
    return chain;
  }

  private static IEnumerable<string> TargetsOf(MachineModel machineModel, Dictionary<string, StateModel> byName, TransitionModel transitionModel)
  {
    if (transitionModel.TransitionTargetKind == TransitionTargetKind.State)
    {
      return [transitionModel.Target];
    }

    if (transitionModel.TransitionTargetKind == TransitionTargetKind.ExitPoint)
    {
      return [];
    }

    if (transitionModel.TransitionTargetKind == TransitionTargetKind.History)
    {
      return byName[transitionModel.Target].HistoryModel is { Default: string @default } ? [transitionModel.Target, @default] : [transitionModel.Target];
    }

    return machineModel.PseudostatesEquatableArray
      .Where(pseudostateModel => pseudostateModel.Name == transitionModel.Target)
      .SelectMany(static pseudostateModel => pseudostateModel.BranchesEquatableArray.Select(static branchModel => branchModel.Target));
  }

  private static string SignalName(TriggerModel[] triggers, TransitionModel transitionModel) =>
    transitionModel.ViaExitPoint is string exitPoint ? $"exit point '{exitPoint}'" :
    transitionModel.IsCompletion ? "completion" : transitionModel.FaultType is string fault ? $"fault {fault}" : triggers[transitionModel.TriggerId].SimpleName;

  private static string GuardKey(TransitionModel transitionModel) =>
    (transitionModel.FaultType is string fault ? fault + "|" : string.Empty)
    + (transitionModel.IsElse ? "else" : transitionModel.GuardActivityModel is ActivityModel guardActivityModel ? guardActivityModel.Display : string.Empty);

  private static string TargetDisplay(TransitionModel transitionModel) => transitionModel switch
  {
    { IsInternal: true } => $"{transitionModel.Target}, internal",
    { TransitionTargetKind: TransitionTargetKind.Choice } => $"choice {transitionModel.Target}",
    { TransitionTargetKind: TransitionTargetKind.Junction } => $"junction {transitionModel.Target}",
    { TransitionTargetKind: TransitionTargetKind.History } => $"history of {transitionModel.Target}",
    { TransitionTargetKind: TransitionTargetKind.ExitPoint } => $"exit point {transitionModel.Target}",
    { IsLocal: true } => $"{transitionModel.Target}, local",
    _ => transitionModel.Target,
  };
}
