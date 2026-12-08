#region Purpose
// Emits the dispatch of a machine with an orthogonal state: the per-region plan, the
// conflict check, the firing order, deferral and release.
#endregion
#region Design
// Dispatch (14.2.3.9.4 "Firing priorities", "Transition selection algorithm"; 14.2.3.9.1). One signal is
// one step. Plan walks the active leaves in configuration order (one per active region chain); from each
// leaf it climbs the ancestors and takes the first state with an enabled transition (guards only, no
// behavior), so each region contributes at most one transition and a substate's transition shadows its
// containers' on that walk. Shared ancestors reached from several leaves count once. Then:
// - Conflicts. Two selected transitions conflict when the sets of states they exit intersect (14.2.3.9.4).
//   An internal transition exits nothing; it conflicts with a transition that exits its source (the
//   spec's wording). Of two conflicting transitions, the one whose source is inside the other's source
//   fires (the spec's priority rule). Two conflicting transitions with unrelated sources have no
//   priority in UML; Ramani throws before any behavior runs, the same fail-fast rule 060-004 applies to
//   overlapping guards of one state (StateMachineBuilder Design). Rejected: firing the first in region
//   order (a hidden priority the diagram does not show), and firing both (the configuration would not
//   be well formed, the reason 14.2.3.9.4 gives for the rule).
// - Firing order. The remaining transitions fire one after the other, in configuration order (the
//   order of their regions). UML leaves the order open; a fixed order makes a step reproducible from
//   the journal. Non-conflicting transitions exit and enter disjoint parts of the configuration, so
//   one cannot deactivate another's source (checked anyway, IsActive, before each).
// - Deferral (14.2.3.4.4). A walk that reaches a state deferring the signal before an enabled
//   transition holds the signal there and stops. A selected transition whose source contains a
//   holding state is dropped: a container's transition never fires while an inner state defers the
//   signal (060-007's rule). If any transition is left it fires and the signal is consumed: a deferral
//   in one region does not stop another region from taking the signal (decision). Rejected: deferring
//   the whole signal (a region could hold every other region's events back; 14.2.3.9.4 lets one
//   transition per region fire) and consuming it in one region while keeping a copy deferred for
//   another (one occurrence would be dispatched twice). With nothing left, the signal is deferred when
//   a region holds it, else discarded (OnUnhandled with the active leaves).
// - Refusals (task 008, machine-emitter.refusals.cs). A walk that reaches a state refusing the signal
//   explicitly stops there and blocks the containers' transitions, like a holding state. With nothing
//   left to fire and no deferral, the first explicit refusal answers, then the innermost RefuseOthers of
//   each active leaf in configuration order, then (task 012) the machine-wide RefuseOthers with the first
//   active leaf as its state; only then is the signal ignored (OnUnhandled, SignalIgnored).
// - Release. The step compares the whole configuration (every region slot) before and after; any change
//   in any region releases the deferred queue, as 060-007 does for a single region.
//
// EmitOrthogonalDispatch:
// Plan selects one transition per region walk, applies deferral and the conflict rule; Dispatch fires
// what is left, in configuration order.
// The machine-wide RefuseOthers answers last; its state is the first active leaf.
// An explicit refusal stops the walk, like a deferral, and blocks the containers.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static void EmitOrthogonalDispatch
  (
    Writer writer,
    MachineModel machineModel,
    OrthogonalLayout orthogonalLayout,
    TransitionModel[] transitions,
    TriggerModel[] triggers,
    string state,
    string nameText
  )
  {
    EmitSignalsHandledIn(writer, machineModel.StatesEquatableArray.ToArray(), transitions, state);
    EmitSignalsEffectiveIn(writer, machineModel.StatesEquatableArray.ToArray(), transitions, triggers, state);
    EmitRefusalSurface(writer, machineModel, state, isHierarchical: true);
    bool hasExplicitRefusals = HasExplicitRefusals(machineModel);
    string refusalOut = hasExplicitRefusals ? ", out string? refusal" : string.Empty;

    writer.Line("/// <summary>");
    writer.Line("/// Called when a dispatched signal enables no transition in any active region. The signal is");
    writer.Line("/// discarded (UML 2.5.1 14.2.3.9.1). Implement it to log the signal, or throw to refuse it.");
    writer.Line("/// </summary>");
    writer.Line("/// <param name=\"signal\">The discarded signal.</param>");
    writer.Line("/// <param name=\"leaves\">The innermost active states, one per active region chain.</param>");
    writer.Line($"partial void OnUnhandled({SignalType} signal, global::System.Collections.Generic.IReadOnlyList<{state}> leaves);");
    writer.Blank();

    writer.Line($"private {OutcomeType} Dispatch({SignalType} signal)");
    writer.Open();
    writer.Line($"{state}[] leaves = ActiveLeaves();");
    writer.Line($"{state}[] sources = new {state}[leaves.Length];");
    writer.Line("int[] rows = new int[leaves.Length];");
    writer.Line(machineModel.HasDeferrals
      ? $"int count = Plan(signal, leaves, sources, rows, out {state}? holder{refusalOut});"
      : $"int count = Plan(signal, leaves, sources, rows, out _{refusalOut});");
    writer.Line("if (count == 0)");
    writer.Open();
    if (machineModel.HasDeferrals)
    {
      writer.Line($"if (holder is {state} deferring)");
      writer.Open();
      writer.Line("Defer(signal, deferring);");
      writer.Line($"return {OutcomeType}.Deferred;");
      writer.Close();
      writer.Blank();
    }

    if (hasExplicitRefusals)
    {
      writer.Line("if (refusal is string refused)");
      writer.Open();
      writer.Line("return Refuse(signal, refused);");
      writer.Close();
      writer.Blank();
    }

    if (machineModel.HasRefuseOthers)
    {
      writer.Line($"foreach ({state} leaf in leaves)");
      writer.Open();
      writer.Line("if (DefaultRefusalOf(leaf, signal) is string otherwise)");
      writer.Open();
      writer.Line("return Refuse(signal, otherwise);");
      writer.Close();
      writer.Close();
      writer.Blank();
    }

    if (machineModel.MachineRefuseOthersActivityModel is ActivityModel machineWideActivityModel)
    {
      writer.Line(MachineRefusal(machineWideActivityModel, "leaves[0]"));
    }
    else
    {
      if (machineModel.HasDeferrals)
      {
        writer.Line("ReleasedInFlight = null;");
      }

      writer.Line("OnUnhandled(signal, leaves);");
      writer.Line(IgnoredEvent(machineModel));
      writer.Line($"return {OutcomeType}.Ignored;");
    }

    writer.Close();
    writer.Blank();
    if (machineModel.HasDeferrals)
    {
      writer.Line("ReleasedInFlight = null;");
    }

    writer.Line("for (int i = 0; i < count; i++)");
    writer.Open();
    writer.Line("if (i == 0 || IsActive(sources[i]))");
    writer.Open();
    writer.Line("FireRow(rows[i], signal);");
    writer.Close();
    writer.Close();
    writer.Blank();
    writer.Line($"return {OutcomeType}.Taken;");
    writer.Close();
    writer.Blank();

    writer.Line("// From each active leaf, the innermost state with an enabled transition (guards only, no behavior), or the");
    writer.Line("// state that defers the signal; then the transitions a holding state blocks and the conflicts are removed");
    writer.Line("// (UML 2.5.1 14.2.3.9.4). Returns how many transitions fire; sources and rows hold them, in order.");
    writer.Line($"private int Plan({SignalType} signal, {state}[] leaves, {state}[] sources, int[] rows, out {state}? holder{refusalOut})");
    writer.Open();
    writer.Line("int count = 0;");
    writer.Line("holder = null;");
    if (machineModel.HasDeferrals)
    {
      writer.Line($"global::System.Collections.Generic.List<{state}>? holding = null;");
    }

    if (hasExplicitRefusals)
    {
      writer.Line("refusal = null;");
      writer.Line($"global::System.Collections.Generic.List<{state}>? refusing = null;");
    }

    writer.Line($"foreach ({state} leaf in leaves)");
    writer.Open();
    writer.Line($"for ({state}? level = leaf; level is {state} source; level = ParentOf(source))");
    writer.Open();
    writer.Line("int row = -1;");
    writer.Line("for (int signalId = SignalIdOf(signal); signalId >= 0 && row < 0; signalId = NextSignalIdOf(signal, signalId))");
    writer.Open();
    writer.Line("row = Select(source, signalId, signal);");
    writer.Close();
    writer.Blank();
    writer.Line("if (row >= 0)");
    writer.Open();
    writer.Line($"if (global::System.Array.IndexOf(sources, source, 0, count) < 0)");
    writer.Open();
    writer.Line("sources[count] = source;");
    writer.Line("rows[count] = row;");
    writer.Line("count++;");
    writer.Close();
    writer.Blank();
    writer.Line("break;");
    writer.Close();
    if (hasExplicitRefusals)
    {
      writer.Blank();
      writer.Line("if (ExplicitRefusalOf(source, signal) is string reason)");
      writer.Open();
      writer.Line("(refusing ??= new()).Add(source);");
      writer.Line("refusal ??= reason;");
      writer.Line("break;");
      writer.Close();
    }

    if (machineModel.HasDeferrals)
    {
      writer.Blank();
      writer.Line("if (Defers(source, signal))");
      writer.Open();
      writer.Line("(holding ??= new()).Add(source);");
      writer.Line("break;");
      writer.Close();
    }

    writer.Close();
    writer.Close();
    writer.Blank();
    if (machineModel.HasDeferrals)
    {
      writer.Line("if (holding is not null)");
      writer.Open();
      writer.Line("// A container's transition never fires while a state inside it defers the signal.");
      writer.Line("holder = holding[0];");
      writer.Line("int kept = 0;");
      writer.Line("for (int i = 0; i < count; i++)");
      writer.Open();
      writer.Line("bool isBlocked = false;");
      writer.Line($"foreach ({state} held in holding)");
      writer.Open();
      writer.Line("isBlocked |= IsInside(held, sources[i]);");
      writer.Close();
      writer.Blank();
      writer.Line("if (!isBlocked)");
      writer.Open();
      writer.Line("sources[kept] = sources[i];");
      writer.Line("rows[kept] = rows[i];");
      writer.Line("kept++;");
      writer.Close();
      writer.Close();
      writer.Blank();
      writer.Line("count = kept;");
      writer.Close();
      writer.Blank();
    }

    if (hasExplicitRefusals)
    {
      writer.Line("if (refusing is not null)");
      writer.Open();
      writer.Line("// A container's transition never fires while a state inside it refuses the signal.");
      writer.Line("int kept = 0;");
      writer.Line("for (int i = 0; i < count; i++)");
      writer.Open();
      writer.Line("bool isBlocked = false;");
      writer.Line($"foreach ({state} refuser in refusing)");
      writer.Open();
      writer.Line("isBlocked |= IsInside(refuser, sources[i]);");
      writer.Close();
      writer.Blank();
      writer.Line("if (!isBlocked)");
      writer.Open();
      writer.Line("sources[kept] = sources[i];");
      writer.Line("rows[kept] = rows[i];");
      writer.Line("kept++;");
      writer.Close();
      writer.Close();
      writer.Blank();
      writer.Line("count = kept;");
      writer.Close();
      writer.Blank();
    }

    writer.Line("if (count < 2)");
    writer.Open();
    writer.Line("return count;");
    writer.Close();
    writer.Blank();
    writer.Line("// Conflicting transitions: the one whose source is inside the other's fires; unrelated sources throw.");
    writer.Line($"{state}?[] roots = new {state}?[count];");
    writer.Line("bool[] dropped = new bool[count];");
    writer.Line("for (int i = 0; i < count; i++)");
    writer.Open();
    writer.Line("roots[i] = ExitRootOf(rows[i]);");
    writer.Close();
    writer.Blank();
    writer.Line("for (int i = 0; i < count; i++)");
    writer.Open();
    writer.Line("for (int j = i + 1; j < count && !dropped[i]; j++)");
    writer.Open();
    writer.Line("if (dropped[j] || !Conflicts(sources[i], roots[i], sources[j], roots[j]))");
    writer.Open();
    writer.Line("continue;");
    writer.Close();
    writer.Blank();
    writer.Line("if (IsInside(sources[i], sources[j]))");
    writer.Open();
    writer.Line("dropped[j] = true;");
    writer.Close();
    writer.Line("else if (IsInside(sources[j], sources[i]))");
    writer.Open();
    writer.Line("dropped[i] = true;");
    writer.Close();
    writer.Line("else");
    writer.Open();
    writer.Line("throw new global::System.InvalidOperationException");
    writer.Line("(");
    writer.Indent();
    writer.Line($"\"Machine '{nameText}': the transitions from '\" + StateNameOf(sources[i]) + \"' and '\" + StateNameOf(sources[j]) + \"' on \" + SignalNameOf(signal) + \" are both enabled and exit a common state. \" +");
    writer.Line("\"Neither source is inside the other, so UML gives them no priority; Ramani fails fast instead of choosing arbitrarily (UML 2.5.1 14.2.3.9.4).\"");
    writer.Outdent();
    writer.Line(");");
    writer.Close();
    writer.Close();
    writer.Close();
    writer.Blank();
    writer.Line("int fired = 0;");
    writer.Line("for (int i = 0; i < count; i++)");
    writer.Open();
    writer.Line("if (!dropped[i])");
    writer.Open();
    writer.Line("sources[fired] = sources[i];");
    writer.Line("rows[fired] = rows[i];");
    writer.Line("fired++;");
    writer.Close();
    writer.Close();
    writer.Blank();
    writer.Line("return fired;");
    writer.Close();
    writer.Blank();

    writer.Line("// Two transitions conflict when the states they exit intersect; an internal transition (root null) exits");
    writer.Line("// nothing and conflicts only with a transition that exits its source (UML 2.5.1 14.2.3.9.4).");
    writer.Line($"private static bool Conflicts({state} first, {state}? firstRoot, {state} second, {state}? secondRoot) =>");
    writer.Indent();
    writer.Line($"firstRoot is {state} a");
    writer.Indent();
    writer.Line($"? secondRoot is {state} b ? IsSelfOrInside(a, b) || IsSelfOrInside(b, a) : IsSelfOrInside(second, a)");
    writer.Line($": secondRoot is {state} c && IsSelfOrInside(first, c);");
    writer.Outdent();
    writer.Outdent();
    writer.Blank();
    writer.Line($"private static bool IsSelfOrInside({state} state, {state} ancestor) => state == ancestor || IsInside(state, ancestor);");
    writer.Blank();

    writer.Line("// The listed signal type a signal matches first, by name, for messages (no reflection).");
    writer.Line($"private static string SignalNameOf({SignalType} signal) => SignalIdOf(signal) switch");
    writer.Open();
    foreach (TriggerModel triggerModel in triggers)
    {
      writer.Line($"{triggerModel.ConstName} => \"{triggerModel.SimpleName}\",");
    }

    writer.Line("_ => \"an unlisted signal\",");
    writer.Close(";");
    writer.Blank();

    writer.Line("// The outermost state a signal row exits: its source's ancestor in the least common ancestor region, the");
    writer.Line("// active state of the target's region for a local transition, null for an internal one.");
    writer.Line($"private {state}? ExitRootOf(int row) => row switch");
    writer.Open();
    for (int i = 0; i < transitions.Length; i++)
    {
      TransitionModel rowTransitionModel = transitions[i];
      if (!rowTransitionModel.IsSignalRow || rowTransitionModel.IsInternal)
      {
        continue;
      }

      string root = rowTransitionModel.IsLocal ? $"ActiveIn[{orthogonalLayout.LocalRegionId(rowTransitionModel).ToString(System.Globalization.CultureInfo.InvariantCulture)}]" : $"{state}.{orthogonalLayout.ExitRoot(rowTransitionModel)}";
      writer.Line($"{i.ToString(System.Globalization.CultureInfo.InvariantCulture)} => {root},");
    }

    writer.Line("_ => null,");
    writer.Close(";");
    writer.Blank();
  }
}
