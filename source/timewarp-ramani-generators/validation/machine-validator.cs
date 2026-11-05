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
// SM002 key (060-004): (source, trigger, guard), where the guard is "unguarded", "else", or the
// guard's method name or lambda text. Two lambdas that differ only in parameter names are not
// caught; the run-time overlap check is the backstop.
// SM003 (060-004): within one (source, trigger) group, an unguarded transition (or a literal `true`
// guard) beside any other transition. Reported once per group, at the second transition. The same
// rule holds for the branches of a choice or junction: a literal-`true` branch beside any other
// non-else branch provably overlaps it, and the emitted Select throws when both hold (for a choice,
// after the exit and the incoming effect have run). Reported once per pseudostate, at the second
// non-else branch. Else does not overlap: it is taken only when no other guard holds (review
// 060-004 M1).
// SM006 (060-004): a choice or junction with no Else and no literal-`true` branch. A pseudostate
// already reported as SM003 is not also SM006: it has a literal-`true` branch, so it is exhaustive.
// SM001 reachability: breadth-first from the initial pseudostate's target over every transition,
// guarded or not (a guard can hold), and through a choice or junction to all its branch targets.
// With no initial state (SM004) there is no root, so SM001 is skipped rather than flagging every
// state.
// SM010: a FinalState has no outgoing transitions by definition (14.5.2.5 no_outgoing_transitions),
// so only non-final states are checked. An internal transition is an outgoing transition, so a
// state with only internal transitions is not a dead end.
//
// Hierarchy (060-006):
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
// Phase 4 (060-007):
// - The completion transitions of one state form one group (TriggerId -1, shown as "completion")
//   for SM002 and SM003, like the rows of one signal: one unguarded completion transition beside
//   another overlaps it. Violation transitions group under the InvariantViolated trigger.
// - SM016: a completion transition from a composite state with no FinalState directly in its region
//   (14.2.3.6: entering a FinalState completes its region). A simple state always completes (on entry,
//   or when its doActivity completes, 060-008), so it is not checked.
// - SM014 needs signal-type conversions, so the interpreter reports it.
//
// Phase 4 (060-008): fault transitions of one state on one exception type form one group for SM002
// and SM003. Rows on different exception types do not overlap: the most specific matching type is
// tried first (StateBuilder Design), so `.OnFault<OracleMaxTurnsException>()` beside an unguarded
// `.OnFault()` is legal. A simple state with a doActivity completes when the activity completes.
//
// Phase 5 (060-009): the `.ViaExit` bindings of one submachine state on one exit point form one group
// for SM002 and SM003 (their TriggerIds differ per exit point). SM001 also starts from every entry
// point's target: a containing submachine state enters the machine there (14.2.3.7 entryPoint). A
// transition to an exit point reaches no state of this machine. The cross-machine rules (SM017, SM018,
// SM021) need the submachine's model and run in RamaniGenerator.Resolve.
//
// Phase 5 (060-010), regions:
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
#endregion

namespace TimeWarp.Ramani.Generators;

internal static class MachineValidator
{
  public static ImmutableArray<DiagnosticInfo> Validate(MachineModel model)
  {
    ImmutableArray<DiagnosticInfo>.Builder diagnostics = ImmutableArray.CreateBuilder<DiagnosticInfo>();

    if (model.InitialState is null)
    {
      diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.NoInitialState, model.Location, model.MachineName, "the region"));
    }

    Dictionary<string, StateModel> byName = model.States.ToDictionary(static state => state.Name, StringComparer.Ordinal);
    foreach (StateModel state in model.States)
    {
      if (state.Regions.Length > 0)
      {
        foreach (RegionModel region in state.Regions.Where(static region => region.Initial is null))
        {
          diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.NoInitialState, region.Location, model.MachineName, $"region '{region.Name}' of state '{state.Name}'"));
        }
      }
      else if (state.IsComposite && state.InitialSubstate is null)
      {
        diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.NoInitialState, state.Location, model.MachineName, $"the region of composite state '{state.Name}'"));
      }

      if (state.History is { Default: null } history && state.InitialSubstate is string initialSubstate)
      {
        diagnostics.Add
        (
          DiagnosticInfo.Create
          (
            RamaniDiagnostics.HistoryWithoutDefault,
            history.Location,
            model.MachineName,
            history.IsDeep ? "deep" : "shallow",
            state.Name,
            initialSubstate
          )
        );
      }
    }

    foreach (StateModel state in model.States.Where(static state => state.IsComposite))
    {
      if (model.Transitions.FirstOrDefault(transition => transition.IsCompletion && transition.Source == state.Name) is TransitionModel completion
        && Enumerable.Range(0, state.RegionCount).Any(index => !model.States.Any(substate => substate.IsFinal && substate.Parent == state.Name && substate.RegionIndex == index)))
      {
        diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.CompletionNeverFires, completion.Location, model.MachineName, state.Name));
      }
    }

    TriggerModel[] triggers = model.Triggers.ToArray();
    ValidateGroups(model, triggers, diagnostics);
    ValidatePseudostates(model, diagnostics);
    ValidateRegions(model, byName, triggers, diagnostics);

    if (model.InitialState is string initial)
    {
      HashSet<string> reached = new(StringComparer.Ordinal);
      Queue<string> frontier = new();
      Reach(initial);
      foreach (ConnectionPointModel point in model.ConnectionPoints)
      {
        if (point.Target is string entered && byName.ContainsKey(entered))
        {
          Reach(entered);
        }
      }

      while (frontier.Count > 0)
      {
        string source = frontier.Dequeue();
        foreach (TransitionModel transition in model.Transitions)
        {
          if (transition.Source != source)
          {
            continue;
          }

          foreach (string target in TargetsOf(model, byName, transition))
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
        if (!byName.TryGetValue(name, out StateModel? state))
        {
          return;
        }

        if (state.Parent is string parent)
        {
          Reach(parent);
        }

        foreach (string? regionInitial in state.RegionInitials())
        {
          if (regionInitial is string initialSubstate)
          {
            Reach(initialSubstate);
          }
        }
      }

      foreach (StateModel state in model.States)
      {
        if (!reached.Contains(state.Name) && !IsUnderRegionWithoutInitial(byName, state))
        {
          diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.UnreachableState, state.Location, model.MachineName, state.Name));
        }
      }
    }

    foreach (StateModel state in model.States)
    {
      if (state.IsFinal || state.IsComposite)
      {
        continue;
      }

      bool hasOutgoing = false;
      for (StateModel? level = state; level is not null && !hasOutgoing; level = level.Parent is string parent ? byName[parent] : null)
      {
        hasOutgoing = model.Transitions.Any(transition => transition.Source == level.Name);
      }

      if (!hasOutgoing)
      {
        diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.DeadEndState, state.Location, model.MachineName, state.Name));
      }
    }

    return diagnostics.ToImmutable();
  }

  private static void ValidateGroups(MachineModel model, TriggerModel[] triggers, ImmutableArray<DiagnosticInfo>.Builder diagnostics)
  {
    Dictionary<(string Source, int TriggerId, string Guard), TransitionModel> firstByKey = [];
    Dictionary<(string Source, int TriggerId, string Fault), List<TransitionModel>> groups = [];
    foreach (TransitionModel transition in model.Transitions)
    {
      string signal = SignalName(triggers, transition);
      string guard = GuardKey(transition);
      if (firstByKey.TryGetValue((transition.Source, transition.TriggerId, guard), out TransitionModel? first))
      {
        string shown = transition.FaultType is string fault ? guard.Substring(fault.Length + 1) : guard;
        string signalWithGuard = shown.Length == 0 ? signal : $"{signal} with the same guard ({shown})";
        diagnostics.Add
        (
          DiagnosticInfo.Create
          (
            RamaniDiagnostics.DuplicateTransition,
            transition.Location,
            model.MachineName,
            transition.Source,
            signalWithGuard,
            TargetDisplay(first),
            TargetDisplay(transition)
          )
        );
        continue;
      }

      firstByKey.Add((transition.Source, transition.TriggerId, guard), transition);
      if (!groups.TryGetValue((transition.Source, transition.TriggerId, transition.FaultType ?? string.Empty), out List<TransitionModel>? group))
      {
        group = [];
        groups.Add((transition.Source, transition.TriggerId, transition.FaultType ?? string.Empty), group);
      }

      group.Add(transition);
    }

    foreach (List<TransitionModel> group in groups.Values)
    {
      if (group.Count < 2 || group.FirstOrDefault(static transition => transition.IsUnguarded) is not TransitionModel unguarded)
      {
        continue;
      }

      string signal = SignalName(triggers, unguarded);
      diagnostics.Add
      (
        DiagnosticInfo.Create
        (
          RamaniDiagnostics.NondeterministicTransition,
          group[1].Location,
          model.MachineName,
          $"state '{unguarded.Source}'",
          $"has an unguarded transition on {signal} beside {group.Count - 1} other transition(s) on {signal}, so they overlap",
          "Give each one a mutually exclusive .When(...) guard, and mark the fallback .Else()"
        )
      );
    }
  }

  private static void ValidatePseudostates(MachineModel model, ImmutableArray<DiagnosticInfo>.Builder diagnostics)
  {
    foreach (PseudostateModel pseudostate in model.Pseudostates)
    {
      BranchModel[] guarded = pseudostate.Branches.Where(static branch => !branch.IsElse).ToArray();
      if (guarded.Length > 1 && guarded.FirstOrDefault(static branch => branch.Guard is { IsConstantTrue: true }) is BranchModel always)
      {
        diagnostics.Add
        (
          DiagnosticInfo.Create
          (
            RamaniDiagnostics.NondeterministicTransition,
            guarded[1].Location,
            model.MachineName,
            $"{pseudostate.KindName.ToLowerInvariant()} '{pseudostate.Name}'",
            $"has a branch to '{always.Target}' whose guard is always true beside {guarded.Length - 1} other guarded branch(es), so they overlap",
            "Make the always-true branch .Else(state), or give each branch a mutually exclusive guard"
          )
        );
        continue;
      }

      if (pseudostate.Branches.Any(static branch => branch.IsElse || branch.Guard is { IsConstantTrue: true }))
      {
        continue;
      }

      string consequence = pseudostate.IsChoice
        ? "when no guard holds after the exit and effect have run, the choice is ill formed and the step throws"
        : "when no guard holds, the compound transition is not enabled and the signal is discarded";
      diagnostics.Add
      (
        DiagnosticInfo.Create
        (
          RamaniDiagnostics.NonExhaustiveBranch,
          pseudostate.Location,
          model.MachineName,
          pseudostate.KindName.ToLowerInvariant(),
          pseudostate.Name,
          consequence
        )
      );
    }
  }

  private static bool IsUnderRegionWithoutInitial(Dictionary<string, StateModel> byName, StateModel state)
  {
    for (StateModel level = state; level.Parent is string parent; level = byName[parent])
    {
      string?[] initials = byName[parent].RegionInitials();
      if (level.RegionIndex >= initials.Length || initials[level.RegionIndex] is null)
      {
        return true;
      }
    }

    return false;
  }

  // 060-010: SM011 and SM026 (see Design).
  private static void ValidateRegions(MachineModel model, Dictionary<string, StateModel> byName, TriggerModel[] triggers, ImmutableArray<DiagnosticInfo>.Builder diagnostics)
  {
    foreach (TransitionModel transition in model.Transitions)
    {
      if (transition.IsInternal || transition.TargetKind is not (TransitionTargetKind.State or TransitionTargetKind.History)
        || !byName.ContainsKey(transition.Source) || !byName.ContainsKey(transition.Target))
      {
        continue;
      }

      List<StateModel> source = ChainOf(byName, transition.Source);
      List<StateModel> target = ChainOf(byName, transition.Target);
      int depth = 0;
      while (depth < source.Count && depth < target.Count && source[depth].Name == target[depth].Name)
      {
        depth++;
      }

      if (depth == 0 || depth == source.Count || depth == target.Count || source[depth].RegionIndex == target[depth].RegionIndex)
      {
        continue;
      }

      StateModel orthogonal = source[depth - 1];
      diagnostics.Add
      (
        DiagnosticInfo.Create
        (
          RamaniDiagnostics.CrossRegionTransition,
          transition.Location,
          model.MachineName,
          transition.Source,
          SignalName(triggers, transition),
          transition.Target,
          orthogonal.RegionName(target[depth].RegionIndex),
          orthogonal.Name,
          orthogonal.RegionName(source[depth].RegionIndex)
        )
      );
    }

    if (!model.HasOrthogonalStates)
    {
      return;
    }

    StateModel orthogonalState = model.States.First(static state => state.IsOrthogonal);
    string beside = $"the machine has orthogonal state '{orthogonalState.Name}'";
    if (model.States.FirstOrDefault(static state => state.History is not null) is StateModel historyState)
    {
      Scope(historyState.History!.Location, $"{beside} and a history pseudostate in '{historyState.Name}'; history is not supported beside orthogonal regions yet");
    }

    if (model.Pseudostates.Length > 0)
    {
      PseudostateModel pseudostate = model.Pseudostates[0];
      Scope(pseudostate.Location, $"{beside} and {pseudostate.KindName.ToLowerInvariant()} '{pseudostate.Name}'; choice and junction are not supported beside orthogonal regions yet");
    }

    if (model.States.FirstOrDefault(static state => state.DoActivity is not null) is StateModel activityState)
    {
      Scope(activityState.Location, $"{beside} and a doActivity in '{activityState.Name}'; a doActivity is not supported beside orthogonal regions yet");
    }
    else if (model.Transitions.FirstOrDefault(static transition => transition.IsFault) is TransitionModel fault)
    {
      Scope(fault.Location, $"{beside} and a fault transition from '{fault.Source}'; fault transitions are not supported beside orthogonal regions yet");
    }

    if (model.States.FirstOrDefault(static state => state.IsSubmachineState) is StateModel submachineState)
    {
      Scope(submachineState.Location, $"{beside} and submachine state '{submachineState.Name}'; submachine states are not supported beside orthogonal regions yet");
    }

    if (model.ConnectionPoints.Length > 0)
    {
      Scope(model.ConnectionPoints[0].Location, $"{beside} and entry or exit points; a machine with orthogonal regions cannot be a submachine yet");
    }

    void Scope(LocationInfo location, string message) =>
      diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.OrthogonalScope, location, model.MachineName, message));
  }

  // The state and its ancestors, outermost first.
  private static List<StateModel> ChainOf(Dictionary<string, StateModel> byName, string state)
  {
    List<StateModel> chain = [];
    HashSet<string> seen = new(StringComparer.Ordinal);
    for (string? level = state; level is not null && seen.Add(level) && byName.TryGetValue(level, out StateModel? model); level = model.Parent)
    {
      chain.Add(model);
    }

    chain.Reverse();
    return chain;
  }

  private static IEnumerable<string> TargetsOf(MachineModel model, Dictionary<string, StateModel> byName, TransitionModel transition)
  {
    if (transition.TargetKind == TransitionTargetKind.State)
    {
      return [transition.Target];
    }

    if (transition.TargetKind == TransitionTargetKind.ExitPoint)
    {
      return [];
    }

    if (transition.TargetKind == TransitionTargetKind.History)
    {
      return byName[transition.Target].History is { Default: string @default } ? [transition.Target, @default] : [transition.Target];
    }

    return model.Pseudostates
      .Where(pseudostate => pseudostate.Name == transition.Target)
      .SelectMany(static pseudostate => pseudostate.Branches.Select(static branch => branch.Target));
  }

  private static string SignalName(TriggerModel[] triggers, TransitionModel transition) =>
    transition.ViaExitPoint is string exitPoint ? $"exit point '{exitPoint}'" :
    transition.IsCompletion ? "completion" : transition.FaultType is string fault ? $"fault {fault}" : triggers[transition.TriggerId].SimpleName;

  // 060-008: a fault row's exception type is part of its key, so rows on two types are not duplicates.
  private static string GuardKey(TransitionModel transition) =>
    (transition.FaultType is string fault ? fault + "|" : string.Empty)
    + (transition.IsElse ? "else" : transition.Guard is ActivityModel guard ? guard.Display : string.Empty);

  private static string TargetDisplay(TransitionModel transition) => transition switch
  {
    { IsInternal: true } => $"{transition.Target}, internal",
    { TargetKind: TransitionTargetKind.Choice } => $"choice {transition.Target}",
    { TargetKind: TransitionTargetKind.Junction } => $"junction {transition.Target}",
    { TargetKind: TransitionTargetKind.History } => $"history of {transition.Target}",
    { TargetKind: TransitionTargetKind.ExitPoint } => $"exit point {transition.Target}",
    { IsLocal: true } => $"{transition.Target}, local",
    _ => transition.Target,
  };
}
