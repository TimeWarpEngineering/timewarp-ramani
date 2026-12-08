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
  private static void EmitOrthogonalEnterPath(Writer writer, OrthogonalLayout layout, List<string> path, int index)
  {
    StateModel current = layout[path[index]];
    writer.Line($"Enter_{current.Name}();");
    if (index == path.Count - 1)
    {
      if (current.IsComposite)
      {
        writer.Line($"EnterInitial_{current.Name}();");
      }

      return;
    }

    StateModel next = layout[path[index + 1]];
    for (int region = 0; region < current.RegionCount; region++)
    {
      if (region == next.RegionIndex)
      {
        EmitOrthogonalEnterPath(writer, layout, path, index + 1);
      }
      else
      {
        EmitRegionInitial(writer, layout, current, region);
      }
    }
  }

  private static void EmitRegionInitial(Writer writer, OrthogonalLayout layout, StateModel composite, int region)
  {
    string initial = composite.RegionInitials()[region]!;
    writer.Line($"Enter_{initial}();");
    if (layout[initial].IsComposite)
    {
      writer.Line($"EnterInitial_{initial}();");
    }
  }

  private static void EmitOrthogonalEnter(Writer writer, MachineModel model, OrthogonalLayout layout, StateModel s, string state)
  {
    writer.Line($"private void Enter_{s.Name}()");
    writer.Open();
    if (model.HasInvariants)
    {
      writer.Line($"if (IsEntryBlocked({state}.{s.Name}))");
      writer.Open();
      writer.Line("return;");
      writer.Close();
      writer.Blank();
    }

    if (s.Invariants.Length > 0)
    {
      writer.Line($"if (FirstViolatedInvariantOf({state}.{s.Name}) is string violated)");
      writer.Open();
      writer.Line($"PendingEntryViolations.Add((new global::TimeWarp.Ramani.InvariantViolated(\"{s.Name}\", violated), {state}.{s.Name}));");
      writer.Line("return;");
      writer.Close();
      writer.Blank();
    }

    writer.Line($"ActiveIn[{layout.RegionIdOf(s).ToString(System.Globalization.CultureInfo.InvariantCulture)}] = {state}.{s.Name};");
    if (model.HasInvariants)
    {
      writer.Line("HasEnteredState = true;");
    }

    if (s.Entry is ActivityModel entry)
    {
      writer.Line($"{CallTarget(entry, $"{s.Name}EntryBehavior")}(MachineContext);");
    }

    if (!s.IsFinal && !s.IsComposite && model.Transitions.Any(transition => transition.IsCompletion && transition.Source == s.Name))
    {
      writer.Line($"CompletionPool.Enqueue({state}.{s.Name});");
    }

    if (s.IsFinal && s.Parent is string parent && model.Transitions.Any(transition => transition.IsCompletion && transition.Source == parent))
    {
      StateModel owner = layout[parent];
      List<string> others = [];
      bool canComplete = true;
      for (int region = 0; region < owner.RegionCount; region++)
      {
        if (region == s.RegionIndex)
        {
          continue;
        }

        string[] regionFinals = model.States
          .Where(final => final.IsFinal && final.Parent == parent && final.RegionIndex == region)
          .Select(final => $"{state}.{final.Name}")
          .ToArray();
        canComplete &= regionFinals.Length > 0;
        others.Add($"ActiveIn[{layout.RegionIdsOf(owner)[region].ToString(System.Globalization.CultureInfo.InvariantCulture)}] is {string.Join(" or ", regionFinals)}");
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

  private static void EmitOrthogonalExit(Writer writer, OrthogonalLayout layout, StateModel s)
  {
    writer.Line($"private void Exit_{s.Name}()");
    writer.Open();
    int[] regions = layout.RegionIdsOf(s);
    for (int i = regions.Length - 1; i >= 0; i--)
    {
      writer.Line($"ExitRegion({regions[i].ToString(System.Globalization.CultureInfo.InvariantCulture)});");
    }

    if (s.Exit is ActivityModel exit)
    {
      writer.Line($"{CallTarget(exit, $"{s.Name}ExitBehavior")}(MachineContext);");
    }

    writer.Line($"ActiveIn[{layout.RegionIdOf(s).ToString(System.Globalization.CultureInfo.InvariantCulture)}] = null;");
    writer.Close();
    writer.Blank();
  }

  private static void EmitOrthogonalEntries(Writer writer, OrthogonalLayout layout, StateModel[] states, string state, string nameText)
  {
    writer.Line("// Exits the region's active state, and every active state below it (UML 2.5.1 14.2.3.4.6).");
    writer.Line("private void ExitRegion(int region)");
    writer.Open();
    writer.Line($"switch (ActiveIn[region])");
    writer.Open();
    foreach (StateModel s in states)
    {
      writer.Line($"case {state}.{s.Name}:");
      writer.Indent();
      writer.Line($"Exit_{s.Name}();");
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

    foreach (StateModel composite in states.Where(static s => s.IsComposite))
    {
      writer.Line($"// Default entry of {composite.Name}: the initial transition of each of its regions, in declaration order (UML 2.5.1 14.2.3.4.5).");
      writer.Line($"private void EnterInitial_{composite.Name}()");
      writer.Open();
      for (int region = 0; region < composite.RegionCount; region++)
      {
        EmitRegionInitial(writer, layout, composite, region);
      }

      writer.Close();
      writer.Blank();
    }
  }
}
