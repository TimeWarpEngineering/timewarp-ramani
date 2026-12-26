#region Purpose
// Emits the Fire methods of a transition group: guard evaluation, the fail-fast conflict check,
// the Else fallback, and the fire rows of a flat or hierarchical machine.
#endregion
#region Design
// Guard and effect methods are `<Source>On<Signal>Guard`/`Effect`, with the transition's index in
// its group appended when the group has more than one; branch guards are
// `<Pseudostate>Branch<i>Guard`.
//
// EmitFireMethod:
// One Fire method for a group of rows of one source on one trigger (or the completion rows of one
// source, trigger null): evaluate every guard, fail fast when two hold, fire the enabled row, else
// the Else row, else return false. onEntry: the violated state was never entered, so the
// rows skip its exit (see EmitFireRow).
// One unguarded row (a completion or violation transition; a signal row is inline): it fires.
// The exception type filters the row before its guard runs.
// The most specific matching exception type wins. Types that match one exception are on
// one inheritance chain, so a row is enabled only when no deeper (more specific) row is.
//
// EmitFireRow:
// Exit, effect, enter for one enabled row. Internal: effect only. Junction: the target was selected
// with the guards. Choice: the target is selected after exit and effect.
// The signal is committed once its row is about to exit or run its effect.
// A throw from here on does not park a released signal for a second run (external effects remain).
// Checked before anything is exited (see EmitSubmachineProtocol).
//
// EmitHierarchicalFireRow:
// Exits below the source (run time), the precomputed exit path up to the LCA, the effect,
// then the precomputed entry path and the target's default or history entry. See
// machine-hierarchy.cs. `leaf` is the innermost active state before the first exit; Exit_<C> of a
// composite with history remembers it. Unless the caller's block already scopes it (isScoped), a
// block keeps `leaf` local to this row: switch sections share one scope, and a Fire method's else
// row would clash with the `leaf` of its guarded rows.
// The violated source was never entered; State is its parent (or the state the
// compound transition left), so only the source's ancestors below the LCA are exited.
// Checked before anything is exited (see EmitSubmachineProtocol).
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static void EmitInitialRow(Writer writer, string target) =>
    writer.Line($"StepTransitions?.Add(new(\"{target}\", 0, global::TimeWarp.Ramani.Uml.PseudostateKind.Initial));");

  private static void EmitStateRow(Writer writer, TransitionModel rowTransitionModel) =>
    writer.Line($"StepTransitions?.Add(new(\"{rowTransitionModel.Source}\", {rowTransitionModel.SourceOrdinal}));");

  private static void EmitFireMethods
  (
    Writer writer,
    MachineModel machineModel,
    TransitionModel[] transitions,
    TriggerModel[] triggers,
    string state,
    string nameText,
    MachineHierarchy? machineHierarchy
  )
  {
    foreach (IGrouping<(string Source, int TriggerId), TransitionModel> groupGrouping in Groups(transitions))
    {
      TransitionModel[] rows = groupGrouping.ToArray();
      if (rows[0].IsCompletion || rows[0].IsViaExit || IsInline(rows))
      {
        continue;
      }

      EmitFireMethod(writer, machineModel, rows, triggers[groupGrouping.Key.TriggerId], state, nameText, machineHierarchy, onEntry: false);
      if (rows[0].IsViolation)
      {
        EmitFireMethod(writer, machineModel, rows, triggers[groupGrouping.Key.TriggerId], state, nameText, machineHierarchy, onEntry: true);
      }
    }

    foreach (IGrouping<(string Source, int TriggerId), TransitionModel> groupGrouping in Groups(transitions).Where(static grouping => grouping.Key.TriggerId < 0))
    {
      EmitFireMethod(writer, machineModel, groupGrouping.ToArray(), triggerModel: null, state, nameText, machineHierarchy, onEntry: false);
    }
  }

  private static void EmitFireMethod
  (
    Writer writer,
    MachineModel machineModel,
    TransitionModel[] rows,
    TriggerModel? triggerModel,
    string state,
    string nameText,
    MachineHierarchy? machineHierarchy,
    bool onEntry
  )
  {
    string source = rows[0].Source;
    bool isCompletion = triggerModel is null;
    string fireName = isCompletion ? CompletionFireName(rows[0]) : FireName(source, triggerModel!) + (onEntry ? "OnEntry" : string.Empty);
    writer.Line(isCompletion ? $"private bool {fireName}()" : $"private bool {fireName}({triggerModel!.SignalTypeName} signal)");
    writer.Open();
    if (rows.Length == 1 && rows[0] is { GuardActivityModel: null, IsElse: false, IsFault: false } && rows[0].TransitionTargetKind != TransitionTargetKind.Junction)
    {
      EmitFireRow(writer, machineModel, rows, 0, triggerModel, targetVariable: null, machineHierarchy, isScoped: true, onEntry: onEntry);
      writer.Line("return true;");
      writer.Close();
      writer.Blank();
      return;
    }

    List<int> guarded = [];
    int elseRow = -1;
    for (int i = 0; i < rows.Length; i++)
    {
      TransitionModel rowTransitionModel = rows[i];
      if (rowTransitionModel.IsElse)
      {
        elseRow = i;
        continue;
      }

      guarded.Add(i);
      string guard = rowTransitionModel.GuardActivityModel is ActivityModel activityModel
        ? isCompletion
          ? $"{CallTarget(activityModel, CompletionMemberName(rows, i, "Guard"))}(MachineContext)"
          : $"{CallTarget(activityModel, MemberName(rows, i, triggerModel!, "Guard"))}(MachineContext, signal)"
        : "true";
      if (rowTransitionModel.FaultType is string faultType)
      {
        guard = guard == "true" ? $"signal.Exception is {faultType}" : $"signal.Exception is {faultType} && {guard}";
      }

      if (rowTransitionModel.TransitionTargetKind == TransitionTargetKind.Junction)
      {
        writer.Line($"{state} target{i} = default;");
        writer.Line($"int target{i}Branch = default;");
        string select = $"Select{JunctionIdentifier(machineModel, rowTransitionModel.Target)}(signal, out target{i}, out target{i}Branch)";
        writer.Line($"bool enabled{i} = {(guard == "true" ? select : $"{guard} && {select}")};");
      }
      else
      {
        writer.Line($"bool enabled{i} = {guard};");
      }
    }

    if (rows[0].IsFault)
    {
      foreach (int i in guarded.OrderBy(i => rows[i].FaultDepth))
      {
        int[] deeper = guarded.Where(j => rows[j].FaultDepth > rows[i].FaultDepth).ToArray();
        if (deeper.Length > 0)
        {
          writer.Line($"enabled{i} = enabled{i} && !({string.Join(" || ", deeper.Select(static j => $"enabled{j}"))});");
        }
      }
    }

    if (guarded.Count > 1)
    {
      writer.Line($"if ({string.Join(" + ", guarded.Select(static i => $"(enabled{i} ? 1 : 0)"))} > 1)");
      writer.Open();
      string on = rows[0].ViaExitPoint is string exitPoint ? $"exit point '{exitPoint}'"
        : isCompletion ? "its completion event"
        : rows[0].IsFault ? "a doActivity fault"
        : triggerModel!.SimpleName;
      writer.Line($"throw {ConflictException(nameText, $"state '{source}'", on)};");
      writer.Close();
    }

    if (guarded.Count > 0)
    {
      writer.Blank();
    }

    foreach (int i in guarded)
    {
      writer.Line($"if (enabled{i})");
      writer.Open();
      EmitFireRow(writer, machineModel, rows, i, triggerModel, $"target{i}", machineHierarchy, isScoped: true, onEntry: onEntry);
      writer.Line("return true;");
      writer.Close();
      writer.Blank();
    }

    if (elseRow < 0)
    {
      writer.Line("return false;");
    }
    else if (rows[elseRow].TransitionTargetKind == TransitionTargetKind.Junction)
    {
      writer.Line($"if (!Select{JunctionIdentifier(machineModel, rows[elseRow].Target)}(signal, out {state} elseTarget, out int elseTargetBranch))");
      writer.Open();
      writer.Line("return false;");
      writer.Close();
      writer.Blank();
      EmitFireRow(writer, machineModel, rows, elseRow, triggerModel, "elseTarget", machineHierarchy, onEntry: onEntry);
      writer.Line("return true;");
    }
    else
    {
      EmitFireRow(writer, machineModel, rows, elseRow, triggerModel, targetVariable: null, machineHierarchy, onEntry: onEntry);
      writer.Line("return true;");
    }

    writer.Close();
    writer.Blank();
  }

  private static void EmitFireRow
  (
    Writer writer,
    MachineModel machineModel,
    TransitionModel[] rows,
    int i,
    TriggerModel? triggerModel,
    string? targetVariable,
    MachineHierarchy? machineHierarchy,
    string signal = "signal",
    bool isScoped = false,
    bool onEntry = false
  )
  {
    TransitionModel rowTransitionModel = rows[i];
    EmitStateRow(writer, rowTransitionModel);
    if (rowTransitionModel.TransitionTargetKind == TransitionTargetKind.Junction)
    {
      writer.Line($"StepTransitions?.Add(new(\"{InLiteral(rowTransitionModel.Target)}\", {targetVariable}Branch, global::TimeWarp.Ramani.Uml.PseudostateKind.Junction));");
    }

    if (rowTransitionModel.IsSignalRow && machineModel.HasDeferrals)
    {
      writer.Line("ReleasedInFlight = null;");
    }

    if (machineHierarchy is not null)
    {
      EmitHierarchicalFireRow(writer, machineModel, rows, i, triggerModel, targetVariable, machineHierarchy, signal, isScoped, onEntry);
      return;
    }

    if (rowTransitionModel.TransitionTargetKind == TransitionTargetKind.ExitPoint)
    {
      writer.Line($"ThrowIfNotSubmachine(\"{rowTransitionModel.Target}\");");
    }

    if (!rowTransitionModel.IsInternal && !onEntry)
    {
      writer.Line($"Exit_{rowTransitionModel.Source}();");
    }

    if (EffectCall(rows, i, triggerModel, signal) is string effectCall)
    {
      writer.Line(effectCall);
    }

    if (rowTransitionModel.IsInternal)
    {
      return;
    }

    switch (rowTransitionModel.TransitionTargetKind)
    {
      case TransitionTargetKind.Junction:
        writer.Line($"EnterTarget({targetVariable});");
        break;
      case TransitionTargetKind.Choice:
        PseudostateModel choicePseudostateModel = machineModel.PseudostatesEquatableArray.First(pseudostateModel => pseudostateModel.IsChoice && pseudostateModel.Name == rowTransitionModel.Target);
        writer.Line($"EnterTarget(Select{choicePseudostateModel.Identifier}(signal));");
        break;
      case TransitionTargetKind.ExitPoint:
        writer.Line($"ReachExitPoint(SubmachineResult.ExitedVia_{rowTransitionModel.Target});");
        break;
      default:
        writer.Line($"Enter_{rowTransitionModel.Target}();");
        break;
    }
  }

  private static void EmitHierarchicalFireRow
  (
    Writer writer,
    MachineModel machineModel,
    TransitionModel[] rows,
    int i,
    TriggerModel? triggerModel,
    string? targetVariable,
    MachineHierarchy machineHierarchy,
    string signal,
    bool isScoped,
    bool onEntry
  )
  {
    TransitionModel rowTransitionModel = rows[i];
    string? effect = EffectCall(rows, i, triggerModel, signal);
    if (rowTransitionModel.IsInternal)
    {
      if (effect is not null)
      {
        writer.Line(effect);
      }

      return;
    }

    string? lca = machineHierarchy.Lca(rowTransitionModel);
    List<string> exitPath = rowTransitionModel.IsLocal ? [] : machineHierarchy.ExitPath(rowTransitionModel.Source, lca);
    bool exitsBelow = machineHierarchy[rowTransitionModel.Source].IsComposite;
    if (onEntry)
    {
      exitPath.RemoveAt(0);
      exitsBelow = false;
    }
    bool needsLeaf = exitsBelow || exitPath.Any(level => machineHierarchy[level].HistoryModel is not null);
    bool opensBlock = needsLeaf && !isScoped;
    if (opensBlock)
    {
      writer.Open();
    }

    if (rowTransitionModel.TransitionTargetKind == TransitionTargetKind.ExitPoint)
    {
      writer.Line($"ThrowIfNotSubmachine(\"{rowTransitionModel.Target}\");");
    }

    if (needsLeaf)
    {
      writer.Line($"{machineModel.StateTypeName} leaf = State;");
    }

    if (exitsBelow)
    {
      writer.Line($"ExitBelow({machineModel.StateTypeName}.{rowTransitionModel.Source}, leaf);");
    }

    foreach (string level in exitPath)
    {
      writer.Line($"Exit_{level}({(machineHierarchy[level].HistoryModel is null ? string.Empty : "leaf")});");
    }

    if (effect is not null)
    {
      writer.Line(effect);
    }

    switch (rowTransitionModel.TransitionTargetKind)
    {
      case TransitionTargetKind.Junction:
        writer.Line($"EnterTarget({targetVariable});");
        break;
      case TransitionTargetKind.Choice:
        PseudostateModel choicePseudostateModel = machineModel.PseudostatesEquatableArray.First(pseudostateModel => pseudostateModel.IsChoice && pseudostateModel.Name == rowTransitionModel.Target);
        writer.Line($"EnterTarget(Select{choicePseudostateModel.Identifier}(signal));");
        break;
      case TransitionTargetKind.History:
        foreach (string level in machineHierarchy.EntryPath(lca, rowTransitionModel.Target))
        {
          writer.Line($"Enter_{level}();");
        }

        writer.Line($"EnterHistory_{rowTransitionModel.Target}();");
        break;
      case TransitionTargetKind.ExitPoint:
        writer.Line($"ReachExitPoint(SubmachineResult.ExitedVia_{rowTransitionModel.Target});");
        break;
      default:
        EmitEnterPath(writer, machineHierarchy, lca, rowTransitionModel.Target);
        break;
    }

    if (opensBlock)
    {
      writer.Close();
      writer.Blank();
    }
  }
}
