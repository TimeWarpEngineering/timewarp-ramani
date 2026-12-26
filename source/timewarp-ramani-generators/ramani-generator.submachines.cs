#region Purpose
// Resolves submachines across the compilation's chains: the cross-machine checks and
// the submachine data each containing machine needs.
#endregion
#region Design
// Submachines. A submachine is another chain of the same compilation, found by its type key
// (the class that holds it, fully qualified). Steps 1-3 run per chain; then ResolveSubmachines runs
// over all of them, because the checks and the emitted code of a containing machine depend on its
// submachines: SM017 (unknown entry or exit point, or no chain for the type), SM018 (unbound exit
// point), SM021 (recursion), SM023 (context type differs), SM025 (feature outside 060-009's scope).
// It marks each used machine IsSubmachine (it gets the submachine protocol) and copies into each
// submachine state the submachine's entry and exit points and its definition hash, submachines
// first, so a containing machine's hash changes when its submachine's definition does.
//
// A containing machine is not emitted when one of its submachines (directly or through others) has an
// error: its generated code calls the submachine protocol (EnterVia_, DispatchAsSubmachine, ...), which
// is only generated for an error-free submachine. It gets SM022 naming the failing submachine, so the
// author sees the Ramani diagnostic on the child rather than CS0426/CS1061 in generated code (review
// round 1, M1). A stopped read can leave a model with empty point lists. Skip checks against
// that model and propagate the failure through ReportFailedSubmachines.
//
// Deep history over a submachine state is SM025 (review round 1, M2): the history slot remembers the
// containing machine's leaf only, so restoring it would enter the submachine again instead of restoring
// its configuration (14.2.3.4.5 deep history, 14.2.3.4.7). Shallow history is fine: the remembered
// direct substate gets default entry, which for a submachine state is entering the submachine.
//
// Orthogonal regions. A machine with an orthogonal state that is used as a submachine is SM026
// here (the validator reports the single-machine SM026 cases): the submachine protocol assumes one active
// leaf per machine.
//
// ResolveSubmachines:
// Cross-machine checks and the submachine data each containing machine needs.
// An inactive submachine has no snapshot slot, so restore would lose its history (SM025).
// SM026, a machine with orthogonal regions cannot be a submachine yet.
// Submachines first: a containing machine copies its submachine's points and definition hash.
//
// ReportDeepHistory:
// SM025: deep history of a composite that can remember a submachine state (review round 1, M2).
//
// ReportFailedSubmachines:
// SM022 on a containing machine whose submachine, directly or through others, has an error or could
// not be read (review round 1, M1). Its generated code would call submachine members that were not
// generated, so it is not emitted. Repeated until nothing changes, so the failure climbs every level.
// A model-less entry is in `unread` only when no other chain generates its type (a second chain
// of one type, SM022, leaves the first one standing).
//
// ReportRecursion:
// SM021: a cycle in the "has a submachine state of type" graph. Reported once per submachine state on a cycle.
//
// PathBack:
// The machine types from `from` back to `start` through submachine states, or null when there is no path.
#endregion

namespace TimeWarp.Ramani.Generators;

public sealed partial class RamaniGenerator
{
  private static void ResolveSubmachines(List<Resolved> resolved)
  {
    Dictionary<string, Resolved> byType = new(StringComparer.Ordinal);
    foreach (Resolved entryResolved in resolved)
    {
      if (entryResolved.TypeKey is string typeKey && entryResolved.MachineModel is not null && !byType.ContainsKey(typeKey))
      {
        byType.Add(typeKey, entryResolved);
      }
    }

    HashSet<string> unread = new(resolved.Where(entryResolved => entryResolved.TypeKey is not null && !byType.ContainsKey(entryResolved.TypeKey)).Select(static entryResolved => entryResolved.TypeKey!), StringComparer.Ordinal);

    HashSet<string> used = new(StringComparer.Ordinal);
    foreach (Resolved entryResolved in resolved)
    {
      if (entryResolved.MachineModel is not MachineModel machineModel)
      {
        continue;
      }

      foreach (StateModel stateModel in machineModel.StatesEquatableArray)
      {
        if (stateModel.SubmachineModel is not SubmachineModel submachineModel || unread.Contains(submachineModel.TypeName))
        {
          continue;
        }

        if (!byType.TryGetValue(submachineModel.TypeName, out Resolved? childResolved) || childResolved.MachineModel is not MachineModel childMachineModel)
        {
          entryResolved.Diagnostics.Add
          (
            DiagnosticInfo.Create
            (
              RamaniDiagnostics.UnknownConnectionPointDiagnosticDescriptor,
              submachineModel.LocationInfo,
              machineModel.MachineName,
              $"submachine state '{stateModel.Name}' refers to '{submachineModel.TypeName}', which has no Ramani machine chain in this compilation, " +
              "so it declares no entry or exit point"
            )
          );
          continue;
        }

        used.Add(submachineModel.TypeName);
        if (HasError(childResolved.Diagnostics))
        {
          continue;
        }

        if (childMachineModel.ContextTypeName != machineModel.ContextTypeName)
        {
          entryResolved.Diagnostics.Add
          (
            DiagnosticInfo.Create
            (
              RamaniDiagnostics.IllFormedMachineDiagnosticDescriptor,
              submachineModel.LocationInfo,
              machineModel.MachineName,
              $"the submachine '{childMachineModel.MachineName}' of state '{stateModel.Name}' runs over context {childMachineModel.ContextTypeName}, not " +
              $"{machineModel.ContextTypeName}; a submachine shares its containing machine's context object (Build throws)"
            )
          );
        }

        string[] entryPoints = childMachineModel.ConnectionPointsEquatableArray.Where(static connectionPointModel => connectionPointModel.IsEntry).Select(static connectionPointModel => connectionPointModel.Name).ToArray();
        string[] exitPoints = childMachineModel.ConnectionPointsEquatableArray.Where(static connectionPointModel => !connectionPointModel.IsEntry).Select(static connectionPointModel => connectionPointModel.Name).ToArray();
        foreach (EntryReferenceModel referenceEntryReferenceModel in submachineModel.EntriesEquatableArray)
        {
          if (!entryPoints.Contains(referenceEntryReferenceModel.Name, StringComparer.Ordinal))
          {
            entryResolved.Diagnostics.Add
            (
              DiagnosticInfo.Create
              (
                RamaniDiagnostics.UnknownConnectionPointDiagnosticDescriptor,
                referenceEntryReferenceModel.LocationInfo,
                machineModel.MachineName,
                $"submachine state '{stateModel.Name}' enters through '{referenceEntryReferenceModel.Name}', which is not an entry point of '{childMachineModel.MachineName}' " +
                $"(its entry points: {List(entryPoints)})"
              )
            );
          }
        }

        HashSet<string> bound = new(StringComparer.Ordinal);
        foreach (TransitionModel bindingTransitionModel in machineModel.TransitionsEquatableArray.Where(transitionModel => transitionModel.Source == stateModel.Name && transitionModel.IsViaExit))
        {
          bound.Add(bindingTransitionModel.ViaExitPoint!);
          if (!exitPoints.Contains(bindingTransitionModel.ViaExitPoint!, StringComparer.Ordinal))
          {
            entryResolved.Diagnostics.Add
            (
              DiagnosticInfo.Create
              (
                RamaniDiagnostics.UnknownConnectionPointDiagnosticDescriptor,
                bindingTransitionModel.LocationInfo,
                machineModel.MachineName,
                $"submachine state '{stateModel.Name}' binds '{bindingTransitionModel.ViaExitPoint}', which is not an exit point of '{childMachineModel.MachineName}' " +
                $"(its exit points: {List(exitPoints)})"
              )
            );
          }
        }

        foreach (string exitPoint in exitPoints.Where(point => !bound.Contains(point)))
        {
          entryResolved.Diagnostics.Add
          (
            DiagnosticInfo.Create(RamaniDiagnostics.UnboundExitPointDiagnosticDescriptor, stateModel.LocationInfo, machineModel.MachineName, stateModel.Name, exitPoint, childMachineModel.MachineName)
          );
        }
      }
    }

    ReportRecursion(resolved, byType);
    foreach (Resolved entryResolved in resolved)
    {
      if (entryResolved.MachineModel is not MachineModel machineModel)
      {
        continue;
      }

      bool isSubmachine = entryResolved.TypeKey is string typeKey && used.Contains(typeKey);
      if (isSubmachine != machineModel.IsSubmachine)
      {
        entryResolved.MachineModel = machineModel = machineModel with { IsSubmachine = isSubmachine };
      }

      if (machineModel.HasSubmachineProtocol)
      {
        string role = machineModel.IsSubmachine ? "is used as a submachine" : "declares entry or exit points";
        ReportScope(entryResolved, machineModel, machineModel.HasDeferrals, $"the machine {role} and defers signals; deferral inside a submachine is not supported yet");
        ReportScope(entryResolved, machineModel, machineModel.HasInvariants, $"the machine {role} and has state invariants; invariants inside a submachine are not supported yet");
        ReportScope(entryResolved, machineModel, machineModel.HasDoActivities, $"the machine {role} and has a doActivity; a doActivity inside a submachine is not supported yet");
      }

      if (machineModel.IsSubmachine)
      {
        foreach (StateModel stateModel in machineModel.StatesEquatableArray)
        {
          if (stateModel.HistoryModel is HistoryModel historyModel)
          {
            entryResolved.Diagnostics.Add
            (
              DiagnosticInfo.Create
              (
                RamaniDiagnostics.SubmachineScopeDiagnosticDescriptor,
                historyModel.LocationInfo,
                machineModel.MachineName,
                $"state '{stateModel.Name}' declares history inside a submachine. Restoring a snapshot taken while the submachine is inactive would lose that history"
              )
            );
          }
        }
      }

      if (machineModel.IsSubmachine && machineModel.HasOrthogonalStates)
      {
        entryResolved.Diagnostics.Add
        (
          DiagnosticInfo.Create
          (
            RamaniDiagnostics.OrthogonalScopeDiagnosticDescriptor,
            machineModel.LocationInfo,
            machineModel.MachineName,
            "the machine is used as a submachine and has an orthogonal state; a machine with orthogonal regions cannot be a submachine yet"
          )
        );
      }

      if (machineModel.HasSubmachineStates)
      {
        ReportScope(entryResolved, machineModel, machineModel.HasDeferrals, "the machine has a submachine state and defers signals; deferral beside a submachine is not supported yet");
        ReportScope(entryResolved, machineModel, machineModel.HasDoActivities, "the machine has a submachine state and a doActivity; a doActivity beside a submachine is not supported yet");
        ReportDeepHistory(entryResolved, machineModel);
      }
    }

    ReportFailedSubmachines(resolved, unread);

    HashSet<Resolved> done = [];
    foreach (Resolved entryResolved in resolved)
    {
      Complete(entryResolved, byType, done, []);
    }
  }

  private static void ReportScope(Resolved entryResolved, MachineModel machineModel, bool condition, string message)
  {
    if (condition)
    {
      entryResolved.Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.SubmachineScopeDiagnosticDescriptor, machineModel.LocationInfo, machineModel.MachineName, message));
    }
  }

  private static void ReportDeepHistory(Resolved entryResolved, MachineModel machineModel)
  {
    Dictionary<string, StateModel> byName = new(StringComparer.Ordinal);
    foreach (StateModel stateModel in machineModel.StatesEquatableArray)
    {
      byName[stateModel.Name] = stateModel;
    }

    foreach (StateModel compositeStateModel in machineModel.StatesEquatableArray)
    {
      if (compositeStateModel.HistoryModel is not HistoryModel { IsDeep: true } historyModel)
      {
        continue;
      }

      string[] remembered = machineModel.StatesEquatableArray
        .Where(stateModel => stateModel.SubmachineModel is not null && IsBelow(stateModel, compositeStateModel.Name, byName))
        .Select(static stateModel => stateModel.Name)
        .ToArray();
      if (remembered.Length == 0)
      {
        continue;
      }

      entryResolved.Diagnostics.Add
      (
        DiagnosticInfo.Create
        (
          RamaniDiagnostics.SubmachineScopeDiagnosticDescriptor,
          historyModel.LocationInfo,
          machineModel.MachineName,
          $"the deep history of '{compositeStateModel.Name}' can remember the submachine state {string.Join(", ", remembered.Select(static name => $"'{name}'"))}; " +
          "restoring the submachine's configuration from deep history is not supported yet (UML 2.5.1 14.2.3.4.5, 14.2.3.4.7). Use HistoryKind.Shallow, " +
          "which enters the submachine by default entry"
        )
      );
    }
  }

  private static bool IsBelow(StateModel stateModel, string composite, Dictionary<string, StateModel> byName)
  {
    string? parent = stateModel.Parent;
    HashSet<string> seen = new(StringComparer.Ordinal);
    while (parent is not null && seen.Add(parent))
    {
      if (parent == composite)
      {
        return true;
      }

      parent = byName.TryGetValue(parent, out StateModel? nextStateModel) ? nextStateModel.Parent : null;
    }

    return false;
  }

  private static void ReportFailedSubmachines(List<Resolved> resolved, HashSet<string> unread)
  {
    HashSet<string> failed = new(unread, StringComparer.Ordinal);
    foreach (Resolved entryResolved in resolved)
    {
      if (entryResolved.TypeKey is string typeKey && entryResolved.MachineModel is not null && HasError(entryResolved.Diagnostics))
      {
        failed.Add(typeKey);
      }
    }

    bool changed = true;
    while (changed)
    {
      changed = false;
      foreach (Resolved entryResolved in resolved)
      {
        if (entryResolved.MachineModel is not MachineModel machineModel || HasError(entryResolved.Diagnostics))
        {
          continue;
        }

        foreach (StateModel stateModel in machineModel.StatesEquatableArray)
        {
          if (stateModel.SubmachineModel is SubmachineModel submachineModel && failed.Contains(submachineModel.TypeName))
          {
            entryResolved.Diagnostics.Add
            (
              DiagnosticInfo.Create
              (
                RamaniDiagnostics.NotGeneratedDiagnosticDescriptor,
                submachineModel.LocationInfo,
                $"the submachine '{submachineModel.TypeName}' of state '{stateModel.Name}' in machine '{machineModel.MachineName}' has errors and is not generated; " +
                "fix its diagnostics first"
              )
            );
            entryResolved.MachineModel = null;
            if (entryResolved.TypeKey is string typeKey)
            {
              failed.Add(typeKey);
            }

            changed = true;
            break;
          }
        }
      }
    }
  }

  private static void ReportRecursion(List<Resolved> resolved, Dictionary<string, Resolved> byType)
  {
    foreach (Resolved entryResolved in resolved)
    {
      if (entryResolved.MachineModel is not MachineModel machineModel || entryResolved.TypeKey is not string start)
      {
        continue;
      }

      foreach (StateModel stateModel in machineModel.StatesEquatableArray.Where(static stateModel => stateModel.SubmachineModel is not null))
      {
        if (PathBack(stateModel.SubmachineModel!.TypeName, start, byType, [start]) is List<string> path)
        {
          string chain = string.Join(" -> ", path.Select(type => byType.TryGetValue(type, out Resolved? onResolved) ? onResolved.MachineModel!.MachineName : type));
          entryResolved.Diagnostics.Add(DiagnosticInfo.Create(RamaniDiagnostics.SubmachineRecursionDiagnosticDescriptor, stateModel.SubmachineModel.LocationInfo, machineModel.MachineName, stateModel.Name, chain));
        }
      }
    }
  }

  private static List<string>? PathBack(string from, string start, Dictionary<string, Resolved> byType, List<string> path)
  {
    if (from == start)
    {
      return [.. path, from];
    }

    if (path.Contains(from, StringComparer.Ordinal) || !byType.TryGetValue(from, out Resolved? nextResolved) || nextResolved.MachineModel is not MachineModel machineModel)
    {
      return null;
    }

    path.Add(from);
    foreach (StateModel stateModel in machineModel.StatesEquatableArray.Where(static stateModel => stateModel.SubmachineModel is not null))
    {
      if (PathBack(stateModel.SubmachineModel!.TypeName, start, byType, path) is List<string> found)
      {
        return found;
      }
    }

    path.RemoveAt(path.Count - 1);
    return null;
  }

  private static void Complete(Resolved entryResolved, Dictionary<string, Resolved> byType, HashSet<Resolved> done, HashSet<Resolved> visiting)
  {
    if (entryResolved.MachineModel is not MachineModel machineModel || done.Contains(entryResolved) || !visiting.Add(entryResolved))
    {
      return;
    }

    if (machineModel.HasSubmachineStates)
    {
      ImmutableArray<StateModel>.Builder statesBuilder = ImmutableArray.CreateBuilder<StateModel>();
      foreach (StateModel stateModel in machineModel.StatesEquatableArray)
      {
        if (stateModel.SubmachineModel is SubmachineModel submachineModel && byType.TryGetValue(submachineModel.TypeName, out Resolved? childResolved) && childResolved.MachineModel is not null)
        {
          Complete(childResolved, byType, done, visiting);
          MachineModel childMachineModel = childResolved.MachineModel!;
          statesBuilder.Add
          (
            stateModel with
            {
              SubmachineModel = submachineModel with
              {
                DefinitionHash = visiting.Contains(childResolved) ? null : MachineDefinitionHash.Compute(childMachineModel),
                EntryPointsEquatableArray = new EquatableArray<string>(childMachineModel.ConnectionPointsEquatableArray.Where(static connectionPointModel => connectionPointModel.IsEntry).Select(static connectionPointModel => connectionPointModel.Name).ToImmutableArray()),
                ExitPointsEquatableArray = new EquatableArray<string>(childMachineModel.ConnectionPointsEquatableArray.Where(static connectionPointModel => !connectionPointModel.IsEntry).Select(static connectionPointModel => connectionPointModel.Name).ToImmutableArray()),
              },
            }
          );
        }
        else
        {
          statesBuilder.Add(stateModel);
        }
      }

      entryResolved.MachineModel = machineModel with { StatesEquatableArray = new EquatableArray<StateModel>(statesBuilder.ToImmutable()) };
    }

    visiting.Remove(entryResolved);
    done.Add(entryResolved);
  }

  private static string List(string[] names) => names.Length == 0 ? "none" : string.Join(", ", names);
}
