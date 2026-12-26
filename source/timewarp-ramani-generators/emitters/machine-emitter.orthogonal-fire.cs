#region Purpose
// Emits the Select methods and fire rows of a machine with an orthogonal state.
#endregion

#region Design
// EmitOrthogonalSelects:
// Select: for (source, signal id) the row the enabled transition is, evaluating guards only; -1 when
// none is enabled. SelectCompletion and SelectViolation do the same for completion and violation rows.
//
// IsSelectInline:
// One unguarded row that is the whole group is selected without a method.
//
// EmitOrthogonalFireRows:
// FireRow: exit, effect, enter for one row (by its index). FireRowOnEntry: the same for a violation row of
// a state that was refused on entry, which is not exited because it was never entered.
// A machine with no rows (one that only refuses) gets an empty body, not an empty switch (CS1522).
//
// EmitOrthogonalRowBody:
// A local transition (14.2.3.8.1) exits only the region of its source that holds the target. The
// entry path starts below the source, so it re-enters that region alone and never default-enters the
// source's other regions, which stay as they are (conformance test
// Local_transition_into_a_nested_composite_Should_LeaveTheOtherRegionsAlone).
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static void EmitOrthogonalSelects(Writer writer, MachineModel machineModel, TransitionModel[] transitions, TriggerModel[] triggers, string state, string nameText)
  {
    Dictionary<TransitionModel, int> indexes = new();
    for (int i = 0; i < transitions.Length; i++)
    {
      indexes[transitions[i]] = i;
    }

    TransitionModel[][] groups = Groups(transitions).Select(static grouping => grouping.ToArray()).ToArray();
    TransitionModel[][] signalGroups = groups.Where(static rows => rows[0].IsSignalRow).ToArray();
    writer.Line($"private int Select({state} source, int signalId, {SignalType} signal)");
    writer.Open();
    if (signalGroups.Length > 0)
    {
      writer.Line("switch (source, signalId)");
      writer.Open();
      foreach (TransitionModel[] rows in signalGroups)
      {
        TriggerModel triggerModel = triggers[rows[0].TriggerId];
        writer.Line($"case ({state}.{rows[0].Source}, {triggerModel.ConstName}):");
        writer.Indent();
        writer.Line(IsSelectInline(rows)
          ? $"return {indexes[rows[0]].ToString(System.Globalization.CultureInfo.InvariantCulture)};"
          : $"return Select{rows[0].Source}On{SignalStem(triggerModel)}(({triggerModel.SignalTypeName})signal);");
        writer.Outdent();
      }

      writer.Close();
      writer.Blank();
    }

    writer.Line("return -1;");
    writer.Close();
    writer.Blank();

    if (machineModel.HasCompletions)
    {
      writer.Line($"private int SelectCompletion({state} state) => state switch");
      writer.Open();
      foreach (TransitionModel[] rows in groups.Where(static rows => rows[0].IsCompletion))
      {
        writer.Line(IsSelectInline(rows)
          ? $"{state}.{rows[0].Source} => {indexes[rows[0]].ToString(System.Globalization.CultureInfo.InvariantCulture)},"
          : $"{state}.{rows[0].Source} => Select{rows[0].Source}Completion(),");
      }

      writer.Line("_ => -1,");
      writer.Close(";");
      writer.Blank();
    }

    if (machineModel.HasInvariants)
    {
      writer.Line($"private int SelectViolation({state} state, global::TimeWarp.Ramani.InvariantViolated signal) => state switch");
      writer.Open();
      foreach (TransitionModel[] rows in groups.Where(static rows => rows[0].IsViolation))
      {
        TriggerModel triggerModel = triggers[rows[0].TriggerId];
        writer.Line(IsSelectInline(rows)
          ? $"{state}.{rows[0].Source} => {indexes[rows[0]].ToString(System.Globalization.CultureInfo.InvariantCulture)},"
          : $"{state}.{rows[0].Source} => Select{rows[0].Source}On{SignalStem(triggerModel)}(signal),");
      }

      writer.Line("_ => -1,");
      writer.Close(";");
      writer.Blank();
    }

    foreach (TransitionModel[] rows in groups.Where(static rows => !IsSelectInline(rows)))
    {
      bool isCompletion = rows[0].IsCompletion;
      TriggerModel? triggerModel = isCompletion ? null : triggers[rows[0].TriggerId];
      string signalName = triggerModel?.SimpleName ?? "completion";
      writer.Line(isCompletion
        ? $"private int Select{rows[0].Source}Completion()"
        : $"private int Select{rows[0].Source}On{SignalStem(triggerModel!)}({triggerModel!.SignalTypeName} signal)");
      writer.Open();
      List<(int Index, string Name)> guarded = [];
      for (int i = 0; i < rows.Length; i++)
      {
        if (rows[i].IsElse || rows[i].GuardActivityModel is null)
        {
          continue;
        }

        string guard = isCompletion
          ? $"{CallTarget(rows[i].GuardActivityModel!, CompletionMemberName(rows, i, "Guard"))}(MachineContext)"
          : $"{CallTarget(rows[i].GuardActivityModel!, MemberName(rows, i, triggerModel!, "Guard"))}(MachineContext, signal)";
        string enabled = $"enabled{i.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
        writer.Line($"bool {enabled} = {guard};");
        guarded.Add((i, enabled));
      }

      if (guarded.Count > 1)
      {
        writer.Line($"if ({string.Join(" + ", guarded.Select(static g => $"({g.Name} ? 1 : 0)"))} > 1)");
        writer.Open();
        writer.Line($"throw {ConflictException(nameText, $"state '{rows[0].Source}'", signalName)};");
        writer.Close();
      }

      writer.Blank();
      foreach ((int index, string enabled) in guarded)
      {
        writer.Line($"if ({enabled})");
        writer.Open();
        writer.Line($"return {indexes[rows[index]].ToString(System.Globalization.CultureInfo.InvariantCulture)};");
        writer.Close();
        writer.Blank();
      }

      TransitionModel? fallbackTransitionModel = rows.FirstOrDefault(static rowTransitionModel => rowTransitionModel.IsElse || rowTransitionModel.GuardActivityModel is null);
      writer.Line(fallbackTransitionModel is null ? "return -1;" : $"return {indexes[fallbackTransitionModel].ToString(System.Globalization.CultureInfo.InvariantCulture)};");
      writer.Close();
      writer.Blank();
    }
  }

  private static bool IsSelectInline(TransitionModel[] rows) => rows.Length == 1 && rows[0] is { GuardActivityModel: null, IsElse: false };

  private static void EmitOrthogonalFireRows(Writer writer, MachineModel machineModel, OrthogonalLayout orthogonalLayout, TransitionModel[] transitions, TriggerModel[] triggers, string state)
  {
    Dictionary<TransitionModel, (TransitionModel[] Rows, int Index)> groupOf = new();
    foreach (IGrouping<(string Source, int TriggerId), TransitionModel> groupGrouping in Groups(transitions))
    {
      TransitionModel[] rows = groupGrouping.ToArray();
      for (int i = 0; i < rows.Length; i++)
      {
        groupOf[rows[i]] = (rows, i);
      }
    }

    writer.Line($"private void FireRow(int row, {SignalType}? signal)");
    writer.Open();
    if (transitions.Length > 0)
    {
      writer.Line("switch (row)");
      writer.Open();
      for (int i = 0; i < transitions.Length; i++)
      {
        writer.Line($"case {i.ToString(System.Globalization.CultureInfo.InvariantCulture)}:");
        writer.Indent();
        EmitStateRow(writer, transitions[i]);
        EmitOrthogonalRowBody(writer, orthogonalLayout, transitions[i], groupOf[transitions[i]], triggers, isOnEntry: false);
        writer.Line("return;");
        writer.Outdent();
      }

      writer.Close();
    }

    writer.Close();
    writer.Blank();

    if (!machineModel.HasInvariants)
    {
      return;
    }

    writer.Line("private void FireRowOnEntry(int row, global::TimeWarp.Ramani.InvariantViolated signal)");
    writer.Open();
    writer.Line("switch (row)");
    writer.Open();
    for (int i = 0; i < transitions.Length; i++)
    {
      if (!transitions[i].IsViolation)
      {
        continue;
      }

      writer.Line($"case {i.ToString(System.Globalization.CultureInfo.InvariantCulture)}:");
      writer.Indent();
      EmitStateRow(writer, transitions[i]);
      EmitOrthogonalRowBody(writer, orthogonalLayout, transitions[i], groupOf[transitions[i]], triggers, isOnEntry: true);
      writer.Line("return;");
      writer.Outdent();
    }

    writer.Close();
    writer.Close();
    writer.Blank();
  }

  private static void EmitOrthogonalRowBody
  (
    Writer writer,
    OrthogonalLayout orthogonalLayout,
    TransitionModel rowTransitionModel,
    (TransitionModel[] Rows, int Index) group,
    TriggerModel[] triggers,
    bool isOnEntry
  )
  {
    TriggerModel? triggerModel = rowTransitionModel.IsCompletion ? null : triggers[rowTransitionModel.TriggerId];
    string signal = triggerModel is null ? "signal" : isOnEntry ? "signal" : $"({triggerModel.SignalTypeName})signal!";
    string? effect = EffectCall(group.Rows, group.Index, triggerModel, signal);
    if (rowTransitionModel.IsInternal)
    {
      if (effect is not null)
      {
        writer.Line(effect);
      }

      return;
    }

    List<string> path;
    if (rowTransitionModel.IsLocal)
    {
      writer.Line($"ExitRegion({orthogonalLayout.LocalRegionId(rowTransitionModel).ToString(System.Globalization.CultureInfo.InvariantCulture)});");
      path = orthogonalLayout.MachineHierarchy.EntryPath(rowTransitionModel.Source, rowTransitionModel.Target);
    }
    else
    {
      string root = orthogonalLayout.ExitRoot(rowTransitionModel);
      if (!(isOnEntry && root == rowTransitionModel.Source))
      {
        writer.Line($"Exit_{root}();");
      }

      path = orthogonalLayout.MachineHierarchy.EntryPath(orthogonalLayout.MachineHierarchy.Lca(rowTransitionModel), rowTransitionModel.Target);
    }

    if (effect is not null)
    {
      writer.Line(effect);
    }

    EmitOrthogonalEnterPath(writer, orthogonalLayout, path, 0);
  }
}
