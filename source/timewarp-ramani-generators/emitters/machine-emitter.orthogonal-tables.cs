#region Purpose
// Emits the tables of a machine with an orthogonal state: the parent table, the region
// tables and the configuration readers built on them.
#endregion

#region Design
// EmitOrthogonalTables:
// The parent table, the region tables and the configuration readers built on them.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static void EmitOrthogonalTables(Writer writer, MachineModel machineModel, OrthogonalLayout orthogonalLayout, string state, string nameText)
  {
    StateModel[] states = machineModel.StatesEquatableArray.ToArray();
    writer.Line("// Parent table: the composite state whose region owns each state; null in the top region.");
    writer.Line($"private static {state}? ParentOf({state} state) => state switch");
    writer.Open();
    foreach (IGrouping<string, StateModel> childrenGrouping in states.Where(static stateModel => stateModel.Parent is not null).GroupBy(static stateModel => stateModel.Parent!))
    {
      writer.Line($"{string.Join(" or ", childrenGrouping.Select(stateModel => $"{state}.{stateModel.Name}"))} => {state}.{childrenGrouping.Key},");
    }

    writer.Line("_ => null,");
    writer.Close(";");
    writer.Blank();

    writer.Line("// Region table: the id of the region that owns each state (0 is the top region).");
    writer.Line($"private static int RegionOf({state} state) => state switch");
    writer.Open();
    foreach (IGrouping<int, StateModel> regionGrouping in states.GroupBy(orthogonalLayout.RegionIdOf).OrderBy(static regionGrouping => regionGrouping.Key))
    {
      writer.Line($"{string.Join(" or ", regionGrouping.Select(stateModel => $"{state}.{stateModel.Name}"))} => {regionGrouping.Key.ToString(System.Globalization.CultureInfo.InvariantCulture)},");
    }

    writer.Line($"_ => throw new global::System.ArgumentOutOfRangeException(nameof(state), state, \"Not a state of machine '{nameText}'.\"),");
    writer.Close(";");
    writer.Blank();

    writer.Line("// The regions a composite state owns, in declaration order.");
    writer.Line($"private static int[] RegionsOf({state} state) => state switch");
    writer.Open();
    foreach (StateModel compositeStateModel in states.Where(static stateModel => stateModel.IsComposite))
    {
      writer.Line($"{state}.{compositeStateModel.Name} => {compositeStateModel.Name}Regions,");
    }

    writer.Line("_ => NoRegions,");
    writer.Close(";");
    writer.Blank();

    writer.Line("private static string RegionNameOf(int region) => region switch");
    writer.Open();
    writer.Line("0 => \"the top region\",");
    foreach (StateModel compositeStateModel in states.Where(static stateModel => stateModel.IsComposite))
    {
      int[] ids = orthogonalLayout.RegionIdsOf(compositeStateModel);
      for (int index = 0; index < ids.Length; index++)
      {
        string text = compositeStateModel.RegionsEquatableArray.Length > 0
          ? $"region '{InLiteral(compositeStateModel.RegionName(index))}' of '{compositeStateModel.Name}'"
          : $"the region of '{compositeStateModel.Name}'";
        writer.Line($"{ids[index].ToString(System.Globalization.CultureInfo.InvariantCulture)} => \"{text}\",");
      }
    }

    writer.Line("_ => \"an unknown region\",");
    writer.Close(";");
    writer.Blank();

    writer.Line("// True when state is a proper descendant of ancestor.");
    writer.Line($"private static bool IsInside({state} state, {state} ancestor)");
    writer.Open();
    writer.Line($"for ({state}? level = ParentOf(state); level is {state} current; level = ParentOf(current))");
    writer.Open();
    writer.Line("if (current == ancestor)");
    writer.Open();
    writer.Line("return true;");
    writer.Close();
    writer.Close();
    writer.Blank();
    writer.Line("return false;");
    writer.Close();
    writer.Blank();

    writer.Line("/// <summary>Returns whether <paramref name=\"state\"/> is active: its region is active and it is that region's active state.</summary>");
    writer.Line("/// <param name=\"state\">A state of this machine.</param>");
    writer.Line("/// <returns>True when the state is in the active configuration.</returns>");
    writer.Line($"public bool IsActive({state} state) => ActiveIn[RegionOf(state)] is {state} active && active == state;");
    writer.Blank();

    writer.Line("// The active states, depth first: a region's state, then each of its regions in declaration order.");
    writer.Line($"private {state}[] ActiveStateList()");
    writer.Open();
    writer.Line($"global::System.Collections.Generic.List<{state}> active = new();");
    writer.Line("CollectActive(0, active);");
    writer.Line("return active.ToArray();");
    writer.Close();
    writer.Blank();
    writer.Line($"private void CollectActive(int region, global::System.Collections.Generic.List<{state}> active)");
    writer.Open();
    writer.Line($"if (ActiveIn[region] is {state} state)");
    writer.Open();
    writer.Line("active.Add(state);");
    writer.Line("foreach (int owned in RegionsOf(state))");
    writer.Open();
    writer.Line("CollectActive(owned, active);");
    writer.Close();
    writer.Close();
    writer.Close();
    writer.Blank();
    writer.Line("private string[] ActiveStateNames()");
    writer.Open();
    writer.Line($"{state}[] active = ActiveStateList();");
    writer.Line("string[] names = new string[active.Length];");
    writer.Line("for (int i = 0; i < active.Length; i++)");
    writer.Open();
    writer.Line("names[i] = StateNameOf(active[i]);");
    writer.Close();
    writer.Blank();
    writer.Line("return names;");
    writer.Close();
    writer.Blank();

    writer.Line("// The innermost active states, one per active region chain, in configuration order.");
    writer.Line($"private {state}[] ActiveLeaves()");
    writer.Open();
    writer.Line($"global::System.Collections.Generic.List<{state}> leaves = new();");
    writer.Line("CollectLeaves(0, leaves);");
    writer.Line("return leaves.ToArray();");
    writer.Close();
    writer.Blank();
    writer.Line($"private void CollectLeaves(int region, global::System.Collections.Generic.List<{state}> leaves)");
    writer.Open();
    writer.Line($"if (ActiveIn[region] is not {state} state)");
    writer.Open();
    writer.Line("return;");
    writer.Close();
    writer.Blank();
    writer.Line("int[] owned = RegionsOf(state);");
    writer.Line("if (owned.Length == 0)");
    writer.Open();
    writer.Line("leaves.Add(state);");
    writer.Line("return;");
    writer.Close();
    writer.Blank();
    writer.Line("foreach (int inner in owned)");
    writer.Open();
    writer.Line("CollectLeaves(inner, leaves);");
    writer.Close();
    writer.Close();
    writer.Blank();
  }
}
