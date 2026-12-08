#region Purpose
// Emits the composite-state support of a hierarchical machine: the parent and history
// tables, Restore's hierarchy checks, and the precomputed entry and exit paths.
#endregion
#region Design
// Composite states, emitted only when the model is hierarchical (some state has a parent);
// a flat machine's code is unchanged apart from Restore refusing history slots. See
// machine-hierarchy.cs for the LCA rules.
// - State is the innermost active state. The active configuration is State and its ancestors,
//   read through the parent table `ParentOf` (a switch, so enum values need not be dense);
//   Configuration lists it outermost first (ActiveStatesOf) with the history slots.
// - Dispatch walks from State outward: for each active state, innermost first, it tries every
//   matching signal id; the first state with an enabled transition fires it. So a substate's
//   transition overrides a conflicting one of its container (14.2.3.9.4 firing priorities), and
//   signal-type specificity only orders transitions of one state.
// - Fire: `leaf = State` is captured, the active states below a composite source are exited at run
//   time (ExitBelow, innermost first), then the precomputed ExitPath (Exit_<s>(), Exit_<parent>() ...
//   up to the LCA), then the effect, then the precomputed EntryPath (Enter_<a>() ... Enter_<target>())
//   and the target's default entry (EnterInitial_<target>() when composite) or history entry
//   (EnterHistory_<c>()). Exits run before the effect: a side effect that commits progress belongs
//   in the effect, so that a failed exit leaves it undone (example.md ordering hazard).
// - Exit_X of a nested state sets State to its parent after the exit behavior, so a behavior that
//   throws leaves State at the innermost state not yet left (14.2.3.4.6).
// - History (14.2.3.7, 14.2.3.4.5): one `<C>History` field per composite with a history
//   pseudostate, written by Exit_<C>(leaf) after its exit behavior: the leaf (deep) or the direct
//   substate on the leaf's chain (shallow). EnterHistory_<C>() switches on it with a precomputed
//   entry path per remembered state; a remembered FinalState, or no value yet, takes the default
//   history transition, else default entry. A deep value whose leaf is a FinalState below a nested
//   composite P enters down to P and gives P default entry (the rule applied at that level).
// - Choice and junction targets are entered from the top region (EnterTarget).
//
// EmitRestoreHierarchy:
// The configuration is a chain from a top-level state down to a simple or final state,
// each the child of the one before (14.2.3.4.4: one active substate per active composite's
// region), and each history slot names a composite with a history pseudostate and a remembered
// path below it. Every check runs before anything changes.
// A shallow slot is one direct substate; a deep slot is a chain down to a simple or final state.
//
// EmitHierarchyTables:
// The parent table and the configuration readers built on it.
//
// EmitHierarchyEntries:
// ExitBelow/ExitState (run-time exit of the active states below a composite source),
// EnterInitial_<C> (default entry) and EnterHistory_<C> (history entry).
// Deep: a FinalState below a nested composite P; P gets default entry.
//
// EmitEnterPath:
// Enter_ for each state from below `from` down to target, outermost first, then the target's
// default entry when it is composite. `from` null means the top region.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static void EmitRestoreHierarchy(Writer writer, MachineModel model, string state, string nameText, StateModel[] histories)
  {
    const string NotValid = "global::TimeWarp.Ramani.MachineConfigurationNotValidException";
    writer.Line("global::TimeWarp.Ramani.MachineConfiguration configuration = snapshot.Configuration;");
    writer.Line("if (configuration.ActiveStates.Count == 0)");
    writer.Open();
    writer.Line($"throw new {NotValid}(MachineName, configuration, \"a started machine has at least one active state\");");
    writer.Close();
    writer.Blank();
    writer.Line($"{state}? parent = null;");
    writer.Line($"{state} leaf = default;");
    writer.Line("foreach (string name in configuration.ActiveStates)");
    writer.Open();
    writer.Line($"if (!TryStateOf(name, out {state} active) || ParentOf(active) != parent)");
    writer.Open();
    writer.Line("string expected = parent is " + state + " outer ? \"a substate of '\" + StateNameOf(outer) + \"'\" : \"a state of the top region\";");
    writer.Line($"throw new {NotValid}(MachineName, configuration, \"'\" + name + \"' is not \" + expected + \" of machine '{nameText}'\");");
    writer.Close();
    writer.Blank();
    writer.Line("parent = active;");
    writer.Line("leaf = active;");
    writer.Close();
    writer.Blank();
    writer.Line("if (IsComposite(leaf))");
    writer.Open();
    writer.Line($"throw new {NotValid}(MachineName, configuration, \"composite state '\" + StateNameOf(leaf) + \"' has no active substate\");");
    writer.Close();
    writer.Blank();
    foreach (StateModel composite in histories)
    {
      writer.Line($"{state}? {Camel(composite.Name)}History = null;");
    }

    writer.Line("foreach (global::TimeWarp.Ramani.MachineHistorySlot slot in configuration.History)");
    writer.Open();
    writer.Line("switch (slot.State)");
    writer.Open();
    foreach (StateModel composite in histories)
    {
      string local = $"{Camel(composite.Name)}History";
      writer.Line($"case \"{composite.Name}\" when {local} is null:");
      writer.Indent();
      writer.Line($"{local} = RememberedOf({state}.{composite.Name}, slot, isDeep: {(composite.History!.IsDeep ? "true" : "false")}, configuration);");
      writer.Line("break;");
      writer.Outdent();
    }

    writer.Line("default:");
    writer.Indent();
    writer.Line($"throw new {NotValid}(MachineName, configuration, \"'\" + slot.State + \"' is not a composite state with a history pseudostate, or has two history slots\");");
    writer.Outdent();
    writer.Close();
    writer.Close();
    writer.Blank();
    EmitRestoreSubmachines(writer, model, "configuration", "leaf", "context");
    writer.Line("MachineContext = context;");
    writer.Line("State = leaf;");
    foreach (StateModel composite in histories)
    {
      writer.Line($"{composite.Name}History = {Camel(composite.Name)}History;");
    }

    EmitRestoreDeferred(writer, model);
    EmitRestoreTail(writer, model);
    writer.Close();
    writer.Blank();

    if (histories.Length == 0)
    {
      return;
    }

    writer.Line($"private static {state} RememberedOf({state} composite, global::TimeWarp.Ramani.MachineHistorySlot slot, bool isDeep, global::TimeWarp.Ramani.MachineConfiguration configuration)");
    writer.Open();
    writer.Line("if (slot.Configuration.Count == 0 || !isDeep && slot.Configuration.Count != 1)");
    writer.Open();
    writer.Line($"throw new {NotValid}(MachineName, configuration, \"the history slot of '\" + slot.State + \"' must remember \" + (isDeep ? \"a path of states\" : \"exactly one direct substate\"));");
    writer.Close();
    writer.Blank();
    writer.Line($"{state} parent = composite;");
    writer.Line("foreach (string name in slot.Configuration)");
    writer.Open();
    writer.Line($"if (!TryStateOf(name, out {state} remembered) || ParentOf(remembered) != parent)");
    writer.Open();
    writer.Line($"throw new {NotValid}(MachineName, configuration, \"the history slot of '\" + slot.State + \"' remembers '\" + name + \"', which is not a substate of '\" + StateNameOf(parent) + \"'\");");
    writer.Close();
    writer.Blank();
    writer.Line("parent = remembered;");
    writer.Close();
    writer.Blank();
    writer.Line("if (isDeep && IsComposite(parent))");
    writer.Open();
    writer.Line($"throw new {NotValid}(MachineName, configuration, \"the deep history slot of '\" + slot.State + \"' ends in composite state '\" + StateNameOf(parent) + \"'\");");
    writer.Close();
    writer.Blank();
    writer.Line("return parent;");
    writer.Close();
    writer.Blank();
  }

  private static void EmitHierarchyTables(Writer writer, MachineHierarchy hierarchy, StateModel[] histories, string state)
  {
    writer.Line("// Parent table: the composite state whose region owns each state; null in the top region.");
    writer.Line($"private static {state}? ParentOf({state} state) => state switch");
    writer.Open();
    foreach (IGrouping<string?, StateModel> group in hierarchy.States.Where(static s => s.Parent is not null).GroupBy(static s => s.Parent))
    {
      writer.Line($"{string.Join(" or ", group.Select(s => $"{state}.{s.Name}"))} => {state}.{group.Key},");
    }

    writer.Line("_ => null,");
    writer.Close(";");
    writer.Blank();

    StateModel[] composites = hierarchy.States.Where(static s => s.IsComposite).ToArray();
    writer.Line($"private static bool IsComposite({state} state) => state is {string.Join(" or ", composites.Select(s => $"{state}.{s.Name}"))};");
    writer.Blank();

    writer.Line("// The active configuration, outermost first (UML 2.5.1 14.2.3.4.4).");
    writer.Line($"private static string[] ActiveStatesOf({state} leaf)");
    writer.Open();
    writer.Line("global::System.Collections.Generic.List<string> path = new();");
    writer.Line($"for ({state}? level = leaf; level is {state} current; level = ParentOf(current))");
    writer.Open();
    writer.Line("path.Add(StateNameOf(current));");
    writer.Close();
    writer.Blank();
    writer.Line("path.Reverse();");
    writer.Line("return path.ToArray();");
    writer.Close();
    writer.Blank();

    if (histories.Length == 0)
    {
      return;
    }

    writer.Line("// The states below composite on the chain of a remembered state, outermost first.");
    writer.Line($"private static string[] PathBelow({state} composite, {state} remembered)");
    writer.Open();
    writer.Line("global::System.Collections.Generic.List<string> path = new();");
    writer.Line($"for ({state}? level = remembered; level is {state} current && current != composite; level = ParentOf(current))");
    writer.Open();
    writer.Line("path.Add(StateNameOf(current));");
    writer.Close();
    writer.Blank();
    writer.Line("path.Reverse();");
    writer.Line("return path.ToArray();");
    writer.Close();
    writer.Blank();

    writer.Line("private global::TimeWarp.Ramani.MachineHistorySlot[] HistorySlots()");
    writer.Open();
    writer.Line("global::System.Collections.Generic.List<global::TimeWarp.Ramani.MachineHistorySlot> slots = new();");
    foreach (StateModel composite in histories)
    {
      string local = $"remembered{composite.Name}";
      writer.Line($"if ({composite.Name}History is {state} {local})");
      writer.Open();
      writer.Line($"slots.Add(new global::TimeWarp.Ramani.MachineHistorySlot(\"{composite.Name}\", PathBelow({state}.{composite.Name}, {local})));");
      writer.Close();
      writer.Blank();
    }

    writer.Line("return slots.ToArray();");
    writer.Close();
    writer.Blank();
  }

  private static void EmitHierarchyEntries(Writer writer, MachineHierarchy hierarchy, TransitionModel[] transitions, string state, string nameText)
  {
    StateModel[] nested = hierarchy.States.Where(static s => s.Parent is not null).ToArray();
    bool hasCompositeSource = transitions.Any(row => !row.IsInternal && hierarchy[row.Source].IsComposite);
    if (hasCompositeSource)
    {
      writer.Line("// Exits the active states below source, innermost first (UML 2.5.1 14.2.3.4.6).");
      writer.Line($"private void ExitBelow({state} source, {state} leaf)");
      writer.Open();
      writer.Line("while (State != source)");
      writer.Open();
      writer.Line("ExitState(State, leaf);");
      writer.Close();
      writer.Close();
      writer.Blank();
      writer.Line($"private void ExitState({state} state, {state} leaf)");
      writer.Open();
      writer.Line("switch (state)");
      writer.Open();
      foreach (StateModel s in nested)
      {
        writer.Line($"case {state}.{s.Name}:");
        writer.Indent();
        writer.Line($"Exit_{s.Name}({(s.History is null ? string.Empty : "leaf")});");
        writer.Line("return;");
        writer.Outdent();
      }

      writer.Line("default:");
      writer.Indent();
      writer.Line($"throw new global::System.ArgumentOutOfRangeException(nameof(state), state, \"Not a substate of machine '{nameText}'.\");");
      writer.Outdent();
      writer.Close();
      writer.Close();
      writer.Blank();
    }

    foreach (StateModel composite in hierarchy.States.Where(static s => s.IsComposite))
    {
      string initial = composite.InitialSubstate!;
      writer.Line($"// Default entry of {composite.Name}: its region's initial transition (UML 2.5.1 14.2.3.4.5).");
      writer.Line($"private void EnterInitial_{composite.Name}()");
      writer.Open();
      EmitEnterPath(writer, hierarchy, composite.Name, initial);
      writer.Close();
      writer.Blank();

      if (composite.History is not HistoryModel history)
      {
        continue;
      }

      string kind = history.IsDeep ? "deep" : "shallow";
      writer.Line($"// History entry of {composite.Name} ({kind}): restore the remembered {(history.IsDeep ? "configuration" : "direct substate")}; on first");
      writer.Line("// entry, or when it was a FinalState, take the default history transition (UML 2.5.1 14.2.3.4.5).");
      writer.Line($"private void EnterHistory_{composite.Name}()");
      writer.Open();
      writer.Line($"switch ({composite.Name}History)");
      writer.Open();
      IEnumerable<StateModel> remembered = history.IsDeep
        ? hierarchy.DescendantsOf(composite.Name).Where(static s => !s.IsComposite)
        : hierarchy.ChildrenOf(composite.Name);
      foreach (StateModel s in remembered)
      {
        if (s.IsFinal && s.Parent == composite.Name)
        {
          continue;
        }

        writer.Line($"case {state}.{s.Name}:");
        writer.Indent();
        if (s.IsFinal)
        {
          EmitEnterPath(writer, hierarchy, composite.Name, s.Parent!);
        }
        else
        {
          EmitEnterPath(writer, hierarchy, composite.Name, s.Name);
        }

        writer.Line("return;");
        writer.Outdent();
      }

      writer.Line("default:");
      writer.Indent();
      if (history.Default is string @default)
      {
        EmitEnterPath(writer, hierarchy, composite.Name, @default);
      }
      else
      {
        writer.Line($"EnterInitial_{composite.Name}();");
      }

      writer.Line("return;");
      writer.Outdent();
      writer.Close();
      writer.Close();
      writer.Blank();
    }
  }

  private static void EmitEnterPath(Writer writer, MachineHierarchy hierarchy, string? from, string target)
  {
    foreach (string level in hierarchy.EntryPath(from, target))
    {
      writer.Line($"Enter_{level}();");
    }

    if (hierarchy[target].IsComposite)
    {
      writer.Line($"EnterInitial_{target}();");
    }
  }
}
