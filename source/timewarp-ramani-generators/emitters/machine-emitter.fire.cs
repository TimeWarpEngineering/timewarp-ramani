#region Purpose
// Emits the Fire methods of a transition group: guard evaluation, the fail-fast conflict check,
// the Else fallback, and the fire rows of a flat or hierarchical machine.
#endregion
#region Design
// Guard and effect methods are `<Source>On<Signal>Guard`/`Effect`, with the transition's index in
// its group appended when the group has more than one; branch guards are
// `<Pseudostate>Branch<i>Guard`.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static void EmitFireMethods
  (
    Writer writer,
    MachineModel model,
    TransitionModel[] transitions,
    TriggerModel[] triggers,
    string state,
    string nameText,
    MachineHierarchy? hierarchy
  )
  {
    foreach (IGrouping<(string Source, int TriggerId), TransitionModel> group in Groups(transitions))
    {
      TransitionModel[] rows = group.ToArray();
      if (rows[0].IsCompletion || rows[0].IsViaExit || IsInline(rows))
      {
        continue;
      }

      EmitFireMethod(writer, model, rows, triggers[group.Key.TriggerId], state, nameText, hierarchy, onEntry: false);
      if (rows[0].IsViolation)
      {
        EmitFireMethod(writer, model, rows, triggers[group.Key.TriggerId], state, nameText, hierarchy, onEntry: true);
      }
    }

    foreach (IGrouping<(string Source, int TriggerId), TransitionModel> group in Groups(transitions).Where(static group => group.Key.TriggerId < 0))
    {
      EmitFireMethod(writer, model, group.ToArray(), trigger: null, state, nameText, hierarchy, onEntry: false);
    }
  }

  // One Fire method for a group of rows of one source on one trigger (or the completion rows of one
  // source, trigger null): evaluate every guard, fail fast when two hold, fire the enabled row, else
  // the Else row, else return false. onEntry (060-007): the violated state was never entered, so the
  // rows skip its exit (see EmitFireRow).
  private static void EmitFireMethod
  (
    Writer writer,
    MachineModel model,
    TransitionModel[] rows,
    TriggerModel? trigger,
    string state,
    string nameText,
    MachineHierarchy? hierarchy,
    bool onEntry
  )
  {
    string source = rows[0].Source;
    bool isCompletion = trigger is null;
    string fireName = isCompletion ? CompletionFireName(rows[0]) : FireName(source, trigger!) + (onEntry ? "OnEntry" : string.Empty);
    writer.Line(isCompletion ? $"private bool {fireName}()" : $"private bool {fireName}({trigger!.SignalTypeName} signal)");
    writer.Open();
    if (rows.Length == 1 && rows[0] is { Guard: null, IsElse: false, IsFault: false } && rows[0].TargetKind != TransitionTargetKind.Junction)
    {
      // One unguarded row (a completion or violation transition; a signal row is inline): it fires.
      EmitFireRow(writer, model, rows, 0, trigger, targetVariable: null, hierarchy, isScoped: true, onEntry: onEntry);
      writer.Line("return true;");
      writer.Close();
      writer.Blank();
      return;
    }

    List<int> guarded = [];
    int elseRow = -1;
    for (int i = 0; i < rows.Length; i++)
    {
      TransitionModel row = rows[i];
      if (row.IsElse)
      {
        elseRow = i;
        continue;
      }

      guarded.Add(i);
      string guard = row.Guard is ActivityModel activity
        ? isCompletion
          ? $"{CallTarget(activity, CompletionMemberName(rows, i, "Guard"))}(MachineContext)"
          : $"{CallTarget(activity, MemberName(rows, i, trigger!, "Guard"))}(MachineContext, signal)"
        : "true";
      if (row.FaultType is string faultType)
      {
        // 060-008: the exception type filters the row before its guard runs.
        guard = guard == "true" ? $"signal.Exception is {faultType}" : $"signal.Exception is {faultType} && {guard}";
      }

      if (row.TargetKind == TransitionTargetKind.Junction)
      {
        writer.Line($"{state} target{i} = default;");
        string select = $"Select{JunctionIdentifier(model, row.Target)}(signal, out target{i})";
        writer.Line($"bool enabled{i} = {(guard == "true" ? select : $"{guard} && {select}")};");
      }
      else
      {
        writer.Line($"bool enabled{i} = {guard};");
      }
    }

    if (rows[0].IsFault)
    {
      // 060-008: the most specific matching exception type wins. Types that match one exception are on
      // one inheritance chain, so a row is enabled only when no deeper (more specific) row is.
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
        : trigger!.SimpleName;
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
      EmitFireRow(writer, model, rows, i, trigger, $"target{i}", hierarchy, isScoped: true, onEntry: onEntry);
      writer.Line("return true;");
      writer.Close();
      writer.Blank();
    }

    if (elseRow < 0)
    {
      writer.Line("return false;");
    }
    else if (rows[elseRow].TargetKind == TransitionTargetKind.Junction)
    {
      writer.Line($"if (!Select{JunctionIdentifier(model, rows[elseRow].Target)}(signal, out {state} elseTarget))");
      writer.Open();
      writer.Line("return false;");
      writer.Close();
      writer.Blank();
      EmitFireRow(writer, model, rows, elseRow, trigger, "elseTarget", hierarchy, onEntry: onEntry);
      writer.Line("return true;");
    }
    else
    {
      EmitFireRow(writer, model, rows, elseRow, trigger, targetVariable: null, hierarchy, onEntry: onEntry);
      writer.Line("return true;");
    }

    writer.Close();
    writer.Blank();
  }

  // Exit, effect, enter for one enabled row. Internal: effect only. Junction: the target was selected
  // with the guards. Choice: the target is selected after exit and effect.
  private static void EmitFireRow
  (
    Writer writer,
    MachineModel model,
    TransitionModel[] rows,
    int i,
    TriggerModel? trigger,
    string? targetVariable,
    MachineHierarchy? hierarchy,
    string signal = "signal",
    bool isScoped = false,
    bool onEntry = false
  )
  {
    TransitionModel row = rows[i];
    if (row.IsSignalRow && model.HasDeferrals)
    {
      // 060-007 review M9: the signal is committed once its row is about to exit or run its effect.
      // A throw from here on does not park a released signal for a second run (nothing rolls back).
      writer.Line("ReleasedInFlight = null;");
    }

    if (hierarchy is not null)
    {
      EmitHierarchicalFireRow(writer, model, rows, i, trigger, targetVariable, hierarchy, signal, isScoped, onEntry);
      return;
    }

    if (row.TargetKind == TransitionTargetKind.ExitPoint)
    {
      // 060-009: checked before anything is exited (see EmitSubmachineProtocol).
      writer.Line($"ThrowIfNotSubmachine(\"{row.Target}\");");
    }

    if (!row.IsInternal && !onEntry)
    {
      writer.Line($"Exit_{row.Source}();");
    }

    if (EffectCall(rows, i, trigger, signal) is string effectCall)
    {
      writer.Line(effectCall);
    }

    if (row.IsInternal)
    {
      return;
    }

    switch (row.TargetKind)
    {
      case TransitionTargetKind.Junction:
        writer.Line($"EnterTarget({targetVariable});");
        break;
      case TransitionTargetKind.Choice:
        PseudostateModel choice = model.Pseudostates.First(pseudostate => pseudostate.IsChoice && pseudostate.Name == row.Target);
        writer.Line($"EnterTarget(Select{choice.Identifier}(signal));");
        break;
      case TransitionTargetKind.ExitPoint:
        writer.Line($"ReachExitPoint(SubmachineResult.ExitedVia_{row.Target});");
        break;
      default:
        writer.Line($"Enter_{row.Target}();");
        break;
    }
  }

  // 060-006: exits below the source (run time), the precomputed exit path up to the LCA, the effect,
  // then the precomputed entry path and the target's default or history entry. See
  // machine-hierarchy.cs. `leaf` is the innermost active state before the first exit; Exit_<C> of a
  // composite with history remembers it. Unless the caller's block already scopes it (isScoped), a
  // block keeps `leaf` local to this row: switch sections share one scope, and a Fire method's else
  // row would clash with the `leaf` of its guarded rows.
  private static void EmitHierarchicalFireRow
  (
    Writer writer,
    MachineModel model,
    TransitionModel[] rows,
    int i,
    TriggerModel? trigger,
    string? targetVariable,
    MachineHierarchy hierarchy,
    string signal,
    bool isScoped,
    bool onEntry
  )
  {
    TransitionModel row = rows[i];
    string? effect = EffectCall(rows, i, trigger, signal);
    if (row.IsInternal)
    {
      if (effect is not null)
      {
        writer.Line(effect);
      }

      return;
    }

    string? lca = hierarchy.Lca(row);
    List<string> exitPath = row.IsLocal ? [] : hierarchy.ExitPath(row.Source, lca);
    bool exitsBelow = hierarchy[row.Source].IsComposite;
    if (onEntry)
    {
      // 060-007: the violated source was never entered; State is its parent (or the state the
      // compound transition left), so only the source's ancestors below the LCA are exited.
      exitPath.RemoveAt(0);
      exitsBelow = false;
    }
    bool needsLeaf = exitsBelow || exitPath.Any(level => hierarchy[level].History is not null);
    bool opensBlock = needsLeaf && !isScoped;
    if (opensBlock)
    {
      writer.Open();
    }

    if (row.TargetKind == TransitionTargetKind.ExitPoint)
    {
      // 060-009: checked before anything is exited (see EmitSubmachineProtocol).
      writer.Line($"ThrowIfNotSubmachine(\"{row.Target}\");");
    }

    if (needsLeaf)
    {
      writer.Line($"{model.StateTypeName} leaf = State;");
    }

    if (exitsBelow)
    {
      writer.Line($"ExitBelow({model.StateTypeName}.{row.Source}, leaf);");
    }

    foreach (string level in exitPath)
    {
      writer.Line($"Exit_{level}({(hierarchy[level].History is null ? string.Empty : "leaf")});");
    }

    if (effect is not null)
    {
      writer.Line(effect);
    }

    switch (row.TargetKind)
    {
      case TransitionTargetKind.Junction:
        writer.Line($"EnterTarget({targetVariable});");
        break;
      case TransitionTargetKind.Choice:
        PseudostateModel choice = model.Pseudostates.First(pseudostate => pseudostate.IsChoice && pseudostate.Name == row.Target);
        writer.Line($"EnterTarget(Select{choice.Identifier}(signal));");
        break;
      case TransitionTargetKind.History:
        foreach (string level in hierarchy.EntryPath(lca, row.Target))
        {
          writer.Line($"Enter_{level}();");
        }

        writer.Line($"EnterHistory_{row.Target}();");
        break;
      case TransitionTargetKind.ExitPoint:
        writer.Line($"ReachExitPoint(SubmachineResult.ExitedVia_{row.Target});");
        break;
      default:
        EmitEnterPath(writer, hierarchy, lca, row.Target);
        break;
    }

    if (opensBlock)
    {
      writer.Close();
      writer.Blank();
    }
  }
}
