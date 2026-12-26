#region Purpose
// Emits entry and exit for a machine with an orthogonal state: Enter_X, EnterInitial_X
// over every region, Exit_X and the precomputed entry paths.
#endregion
#region Design
// Entry and exit (14.2.3.4.5, 14.2.3.4.6). Enter_X sets the slot and runs the entry behavior;
// EnterInitial_X enters every region of a composite through its initial transition, in declaration
// order. A transition into a substate of one region of an orthogonal state enters the other regions by
// their initial transitions (14.2.3.4.5 "the other orthogonal Regions are entered by default"); the
// path's region is entered at its place in declaration order. Exit_X exits its regions first, in
// reverse declaration order (the mirror of entry; 14.2.3.4.6 leaves the order between regions open),
// then runs its exit behavior. Each transition exits one state, the outermost state it leaves (its
// exit root: the source's ancestor in the least common ancestor region), so every active state below
// it, in every region, is exited by the same call.
//
// EmitOrthogonalEnterPath:
// Enter_ for each state of the path, outermost first. At an orthogonal state the path continues in its
// region and every other region is entered by default, in declaration order (UML 2.5.1 14.2.3.4.5). The
// target, when composite, gets default entry.
//
// EmitOrthogonalEnter:
// Enter_X: refused entry (060-007 invariants), the region slot, the entry behavior, then the completion
// event of a simple state, or of the parent once every one of its regions holds a FinalState.
//
// EmitOrthogonalExit:
// Exit_X: its regions first, in reverse declaration order, then its exit behavior, then its slot.
//
// EmitOrthogonalEntries:
// ExitRegion (the region's active state and everything below it) and EnterInitial_<C> (default entry of
// every region of a composite, in declaration order).
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static void EmitOrthogonalEnterPath(Writer writer, OrthogonalLayout orthogonalLayout, List<string> path, int index)
  {
    StateModel currentStateModel = orthogonalLayout[path[index]];
    writer.Line($"Enter_{currentStateModel.Name}();");
    if (index == path.Count - 1)
    {
      if (currentStateModel.IsComposite)
      {
        writer.Line($"EnterInitial_{currentStateModel.Name}();");
      }

      return;
    }

    StateModel nextStateModel = orthogonalLayout[path[index + 1]];
    for (int region = 0; region < currentStateModel.RegionCount; region++)
    {
      if (region == nextStateModel.RegionIndex)
      {
        EmitOrthogonalEnterPath(writer, orthogonalLayout, path, index + 1);
      }
      else
      {
        EmitRegionInitial(writer, orthogonalLayout, currentStateModel, region);
      }
    }
  }

  private static void EmitRegionInitial(Writer writer, OrthogonalLayout orthogonalLayout, StateModel compositeStateModel, int region)
  {
    string initial = compositeStateModel.RegionInitials()[region]!;
    EmitInitialRow(writer, initial);
    writer.Line($"Enter_{initial}();");
    if (orthogonalLayout[initial].IsComposite)
    {
      writer.Line($"EnterInitial_{initial}();");
    }
  }

  private static void EmitOrthogonalEnter(Writer writer, MachineModel machineModel, OrthogonalLayout orthogonalLayout, StateModel stateModel, string state)
  {
    writer.Line($"private void Enter_{stateModel.Name}()");
    writer.Open();
    if (machineModel.HasInvariants)
    {
      writer.Line($"if (IsEntryBlocked({state}.{stateModel.Name}))");
      writer.Open();
      writer.Line("return;");
      writer.Close();
      writer.Blank();
    }

    if (stateModel.InvariantsEquatableArray.Length > 0)
    {
      writer.Line($"if (FirstViolatedInvariantOf({state}.{stateModel.Name}) is string violated)");
      writer.Open();
      writer.Line($"PendingEntryViolations.Add((new global::TimeWarp.Ramani.InvariantViolated(\"{stateModel.Name}\", violated), {state}.{stateModel.Name}));");
      writer.Line("return;");
      writer.Close();
      writer.Blank();
    }

    writer.Line($"ActiveIn[{orthogonalLayout.RegionIdOf(stateModel).ToString(System.Globalization.CultureInfo.InvariantCulture)}] = {state}.{stateModel.Name};");
    if (machineModel.HasInvariants)
    {
      writer.Line("HasEnteredState = true;");
    }

    if (stateModel.EntryActivityModel is ActivityModel activityModel)
    {
      writer.Line($"{CallTarget(activityModel, $"{stateModel.Name}EntryBehavior")}(MachineContext);");
    }

    if (!stateModel.IsFinal && !stateModel.IsComposite && machineModel.TransitionsEquatableArray.Any(transitionModel => transitionModel.IsCompletion && transitionModel.Source == stateModel.Name))
    {
      writer.Line($"CompletionPool.Enqueue({state}.{stateModel.Name});");
    }

    if (stateModel.IsFinal && stateModel.Parent is string parent && machineModel.TransitionsEquatableArray.Any(transitionModel => transitionModel.IsCompletion && transitionModel.Source == parent))
    {
      StateModel ownerStateModel = orthogonalLayout[parent];
      List<string> others = [];
      bool canComplete = true;
      for (int region = 0; region < ownerStateModel.RegionCount; region++)
      {
        if (region == stateModel.RegionIndex)
        {
          continue;
        }

        string[] regionFinals = machineModel.StatesEquatableArray
          .Where(finalStateModel => finalStateModel.IsFinal && finalStateModel.Parent == parent && finalStateModel.RegionIndex == region)
          .Select(finalStateModel => $"{state}.{finalStateModel.Name}")
          .ToArray();
        canComplete &= regionFinals.Length > 0;
        others.Add($"ActiveIn[{orthogonalLayout.RegionIdsOf(ownerStateModel)[region].ToString(System.Globalization.CultureInfo.InvariantCulture)}] is {string.Join(" or ", regionFinals)}");
      }

      if (canComplete && others.Count == 0)
      {
        writer.Line($"CompletionPool.Enqueue({state}.{parent});");
      }
      else if (canComplete)
      {
        writer.Line($"if ({string.Join(" && ", others)})");
        writer.Open();
        writer.Line($"CompletionPool.Enqueue({state}.{parent});");
        writer.Close();
      }
    }

    writer.Close();
    writer.Blank();
  }

  private static void EmitOrthogonalExit(Writer writer, OrthogonalLayout orthogonalLayout, StateModel stateModel)
  {
    writer.Line($"private void Exit_{stateModel.Name}()");
    writer.Open();
    int[] regions = orthogonalLayout.RegionIdsOf(stateModel);
    for (int i = regions.Length - 1; i >= 0; i--)
    {
      writer.Line($"ExitRegion({regions[i].ToString(System.Globalization.CultureInfo.InvariantCulture)});");
    }

    if (stateModel.ExitActivityModel is ActivityModel exitActivityModel)
    {
      writer.Line($"{CallTarget(exitActivityModel, $"{stateModel.Name}ExitBehavior")}(MachineContext);");
    }

    writer.Line($"ActiveIn[{orthogonalLayout.RegionIdOf(stateModel).ToString(System.Globalization.CultureInfo.InvariantCulture)}] = null;");
    writer.Close();
    writer.Blank();
  }

  private static void EmitOrthogonalEntries(Writer writer, OrthogonalLayout orthogonalLayout, StateModel[] states, string state, string nameText)
  {
    writer.Line("// Exits the region's active state, and every active state below it (UML 2.5.1 14.2.3.4.6).");
    writer.Line("private void ExitRegion(int region)");
    writer.Open();
    writer.Line($"switch (ActiveIn[region])");
    writer.Open();
    foreach (StateModel stateModel in states)
    {
      writer.Line($"case {state}.{stateModel.Name}:");
      writer.Indent();
      writer.Line($"Exit_{stateModel.Name}();");
      writer.Line("return;");
      writer.Outdent();
    }

    writer.Line("case null:");
    writer.Indent();
    writer.Line("return;");
    writer.Outdent();
    writer.Line("default:");
    writer.Indent();
    writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}': \" + RegionNameOf(region) + \" holds an unknown state.\");");
    writer.Outdent();
    writer.Close();
    writer.Close();
    writer.Blank();

    foreach (StateModel compositeStateModel in states.Where(static stateModel => stateModel.IsComposite))
    {
      writer.Line($"// Default entry of {compositeStateModel.Name}: the initial transition of each of its regions, in declaration order (UML 2.5.1 14.2.3.4.5).");
      writer.Line($"private void EnterInitial_{compositeStateModel.Name}()");
      writer.Open();
      for (int region = 0; region < compositeStateModel.RegionCount; region++)
      {
        EmitRegionInitial(writer, orthogonalLayout, compositeStateModel, region);
      }

      writer.Close();
      writer.Blank();
    }
  }
}
